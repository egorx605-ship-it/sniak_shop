using Microsoft.EntityFrameworkCore;
using SneakersShopWeb.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// PaaS-площадки (Render, Heroku и т. п.) передают порт через PORT
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Строка подключения: DATABASE_URL (postgres://...) или ConnectionStrings:DefaultConnection
var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL");
if (string.IsNullOrWhiteSpace(connectionString))
    connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
connectionString = NormalizeConnectionString(connectionString);

// В контейнере приложение работает по HTTP за обратным прокси (Caddy/nginx):
// доверяем заголовкам X-Forwarded-Proto/For, чтобы схема запроса оставалась https
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Добавляем поддержку сессий (нужно для корзины)
builder.Services.AddSession();

// Добавляем поддержку контроллеров и представлений
builder.Services.AddControllersWithViews();

// Настраиваем аутентификацию по кукам (для входа по логину)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";

        // Если роли не хватает — возвращаем сотрудника в его панель, а не на форму входа
        options.Events.OnRedirectToAccessDenied = context =>
        {
            var roleId = context.HttpContext.User.FindFirst("RoleId")?.Value;
            context.Response.Redirect(roleId switch
            {
                "1" => "/Admin",
                "2" => "/Manager",
                _ => "/"
            });
            return Task.CompletedTask;
        };
    });

// Подключаем базу данных PostgreSQL
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

// В облаке база создаётся пустой — при первом запуске накатываем схему и демо-данные
await EnsureDatabaseAsync(app);

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Нужно для картинок и стилей

app.UseRouting();

app.UseAuthentication(); // Проверяем, вошел ли пользователь
app.UseSession();        // Подключаем сессии
app.UseAuthorization();  // Проверяем права доступа

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Проверка живости для хостинга/контейнера
app.MapGet("/healthz", () => Results.Text("ok"));

app.Run();

// DATABASE_URL в формате postgres://user:pass@host:port/db → обычная строка Npgsql
static string? NormalizeConnectionString(string? value)
{
    if (string.IsNullOrWhiteSpace(value) ||
        (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
         !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)))
        return value;

    var uri = new Uri(value);
    var credentials = uri.UserInfo.Split(':', 2);
    var csb = new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.IsDefaultPort ? 5432 : uri.Port,
        Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
        Username = Uri.UnescapeDataString(credentials[0]),
        Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : null,
        SslMode = SslMode.Prefer
    };

    foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
    {
        var pair = part.Split('=', 2);
        if (pair.Length == 2 && pair[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase))
        {
            csb.SslMode = pair[1] switch
            {
                "disable" => SslMode.Disable,
                "require" => SslMode.Require,
                "verify-ca" => SslMode.VerifyCA,
                "verify-full" => SslMode.VerifyFull,
                _ => SslMode.Prefer
            };
        }
    }

    return csb.ConnectionString;
}

// Если в базе нет таблиц — применяем Data/seed.sql (схема + демо-данные)
static async Task EnsureDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    for (var attempt = 1; ; attempt++)
    {
        try
        {
            await using var connection = db.Database.GetDbConnection();
            await connection.OpenAsync();

            await using (var check = connection.CreateCommand())
            {
                check.CommandText = "SELECT to_regclass('public.products') IS NOT NULL";
                if (await check.ExecuteScalarAsync() is true)
                    return;
            }

            logger.LogInformation("База пустая: применяю схему из Data/seed.sql");
            var sql = await File.ReadAllTextAsync(
                Path.Combine(app.Environment.ContentRootPath, "Data", "seed.sql"));

            await using var seed = connection.CreateCommand();
            seed.CommandText = sql;
            seed.CommandTimeout = 120;
            await seed.ExecuteNonQueryAsync();

            logger.LogInformation("Схема и демо-данные загружены");
            return;
        }
        catch (Exception ex) when (attempt < 30)
        {
            logger.LogWarning("База не готова (попытка {Attempt}/30): {Message}", attempt, ex.Message);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }
}