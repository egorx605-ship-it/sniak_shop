using Microsoft.EntityFrameworkCore;
using SneakersShopWeb.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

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
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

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