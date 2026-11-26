using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SneakersShopWeb.Models;

namespace SneakersShopWeb.Controllers
{
    /// <summary>
    /// Общая часть панелей «Администратор» и «Менеджер»:
    /// заказы (просмотр, добавление, редактирование, удаление) и складские остатки.
    /// </summary>
    [Authorize(Roles = "Администратор,Менеджер")]
    public abstract class PanelController : Controller
    {
        protected readonly ApplicationDbContext Db;

        protected PanelController(ApplicationDbContext db)
        {
            Db = db;
        }

        protected bool IsAdmin => User.IsInRole("Администратор");
        protected string FullName => User.FindFirst("FullName")?.Value ?? User.Identity?.Name ?? "Сотрудник";
        protected string RoleName => IsAdmin ? "Администратор" : "Менеджер";

        protected void Prepare(string title, string active)
        {
            ViewData["Title"] = title;
            ViewData["Active"] = active;
            ViewData["FullName"] = FullName;
            ViewData["RoleName"] = RoleName;
            ViewData["IsAdmin"] = IsAdmin;
        }

        private IQueryable<ProductItem> ProductItemQuery() =>
            Db.ProductItems
                .Include(i => i.Product)
                .Include(i => i.Size);

        /* ----------------------------- обзор ----------------------------- */

        public async Task<IActionResult> Index()
        {
            Prepare("Обзор", "index");

            var monthStart = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

            var vm = new DashboardVm
            {
                OrdersCount = await Db.Orders.CountAsync(),
                MonthOrders = await Db.Orders.CountAsync(o => o.OrderDate >= monthStart),
                Revenue = await Db.Orders.SumAsync(o => (decimal?)o.TotalSum) ?? 0m,
                MonthRevenue = await Db.Orders
                    .Where(o => o.OrderDate >= monthStart)
                    .SumAsync(o => (decimal?)o.TotalSum) ?? 0m,
                Positions = await Db.ProductItems.CountAsync(),
                Units = await Db.ProductItems.SumAsync(i => (int?)i.Quantity) ?? 0,
                LowStockCount = await Db.ProductItems.CountAsync(i => i.Quantity <= 3),
                RecentOrders = await Db.Orders
                    .Include(o => o.Items)
                    .OrderByDescending(o => o.OrderDate)
                    .ThenByDescending(o => o.Id)
                    .Take(6)
                    .ToListAsync(),
                LowStock = await ProductItemQuery()
                    .Where(i => i.Quantity <= 3)
                    .OrderBy(i => i.Quantity)
                    .ThenBy(i => i.Product!.Name)
                    .Take(6)
                    .ToListAsync(),
                UsersCount = IsAdmin ? await Db.Users.CountAsync() : 0,
                ProductsCount = await Db.Products.CountAsync()
            };

            return View("~/Views/Panel/Index.cshtml", vm);
        }

        /* ----------------------------- заказы ----------------------------- */

        public async Task<IActionResult> Orders(string? q)
        {
            Prepare("Заказы", "orders");

            var list = await Db.Orders
                .Include(o => o.Items)
                .ThenInclude(i => i.ProductItem!)
                .ThenInclude(pi => pi.Product)
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.Id)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLowerInvariant();
                list = list.Where(o =>
                        o.ClientFullName.ToLowerInvariant().Contains(term) ||
                        o.Id.ToString() == term)
                    .ToList();
            }

            ViewBag.Query = q;
            return View("~/Views/Panel/Orders.cshtml", list);
        }

        [HttpGet]
        public async Task<IActionResult> Order(int? id)
        {
            Order order;

            if (id.HasValue)
            {
                var found = await Db.Orders
                    .Include(o => o.Items)
                    .ThenInclude(i => i.ProductItem!)
                    .ThenInclude(pi => pi.Product)
                    .Include(o => o.Items)
                    .ThenInclude(i => i.ProductItem!)
                    .ThenInclude(pi => pi.Size)
                    .FirstOrDefaultAsync(o => o.Id == id.Value);

                if (found == null)
                {
                    return NotFound();
                }

                order = found;
            }
            else
            {
                order = new Order { OrderDate = DateOnly.FromDateTime(DateTime.Today) };
            }

            Prepare(id.HasValue ? $"Заказ №{id}" : "Новый заказ", "orders");
            ViewBag.ProductItems = await ProductItemQuery()
                .OrderBy(i => i.Product!.Name)
                .ThenBy(i => i.Size!.Value)
                .ToListAsync();

            return View("~/Views/Panel/Order.cshtml", order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveOrder(
            int? id,
            DateOnly orderDate,
            string? clientLastName,
            string? clientFirstName,
            string? clientMiddleName,
            int[]? productItemId,
            int[]? quantity)
        {
            Prepare(id.HasValue ? $"Заказ №{id}" : "Новый заказ", "orders");

            var errors = new List<string>();
            var last = (clientLastName ?? string.Empty).Trim();
            var first = (clientFirstName ?? string.Empty).Trim();
            var middle = string.IsNullOrWhiteSpace(clientMiddleName) ? null : clientMiddleName.Trim();

            if (last.Length == 0) errors.Add("Укажите фамилию клиента.");
            if (first.Length == 0) errors.Add("Укажите имя клиента.");

            var pairs = MergePairs(productItemId, quantity);
            if (pairs.Count == 0) errors.Add("Добавьте хотя бы одну позицию заказа.");

            var items = await ProductItemQuery()
                .Where(i => pairs.Keys.Contains(i.Id))
                .ToListAsync();

            Order? existing = null;
            if (id.HasValue)
            {
                existing = await Db.Orders
                    .Include(o => o.Items)
                    .FirstOrDefaultAsync(o => o.Id == id.Value);

                if (existing == null)
                {
                    return NotFound();
                }
            }

            var oldQty = existing?.Items
                .GroupBy(i => i.ProductItemId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity))
                ?? new Dictionary<int, int>();

            if (items.Count != pairs.Count)
            {
                errors.Add("Часть позиций не найдена в каталоге — обновите страницу.");
            }

            foreach (var item in items)
            {
                var delta = pairs[item.Id] - oldQty.GetValueOrDefault(item.Id);
                if (item.Quantity - delta < 0)
                {
                    errors.Add($"«{item.Product?.Name}» (размер {item.Size?.Value}): в наличии {item.Quantity} шт., " +
                               $"а требуется {delta} шт.");
                }
            }

            if (errors.Count > 0)
            {
                ViewBag.Errors = errors;
                ViewBag.ProductItems = await ProductItemQuery()
                    .OrderBy(i => i.Product!.Name)
                    .ThenBy(i => i.Size!.Value)
                    .ToListAsync();
                return View("~/Views/Panel/Order.cshtml", BuildPostedOrder(id, orderDate, last, first, middle, pairs, items));
            }

            using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var item in items)
                {
                    var delta = pairs[item.Id] - oldQty.GetValueOrDefault(item.Id);
                    item.Quantity -= delta;
                }

                if (existing == null)
                {
                    existing = new Order();
                    Db.Orders.Add(existing);
                }

                existing.OrderDate = orderDate;
                existing.ClientLastName = last;
                existing.ClientFirstName = first;
                existing.ClientMiddleName = middle;

                Db.OrderItems.RemoveRange(existing.Items);
                existing.Items.Clear();

                decimal total = 0m;
                foreach (var (itemId, qty) in pairs)
                {
                    var item = items.First(i => i.Id == itemId);
                    var unitPrice = item.Product?.Price ?? 0m;

                    existing.Items.Add(new OrderItem
                    {
                        ProductItemId = itemId,
                        Quantity = qty,
                        UnitPrice = unitPrice
                    });

                    total += unitPrice * qty;
                }

                existing.TotalSum = total;

                await Db.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["Ok"] = id.HasValue
                    ? "Заказ обновлён, остатки пересчитаны."
                    : "Заказ добавлен, остатки пересчитаны.";

                return RedirectToAction(nameof(Orders));
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();

                ViewBag.Errors = new List<string> { "Не удалось сохранить заказ: " + ex.Message };
                ViewBag.ProductItems = await ProductItemQuery()
                    .OrderBy(i => i.Product!.Name)
                    .ThenBy(i => i.Size!.Value)
                    .ToListAsync();
                return View("~/Views/Panel/Order.cshtml", BuildPostedOrder(id, orderDate, last, first, middle, pairs, items));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await Db.Orders
                .Include(o => o.Items)
                .ThenInclude(i => i.ProductItem)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            try
            {
                // возвращаем пары на склад
                foreach (var line in order.Items)
                {
                    if (line.ProductItem != null)
                    {
                        line.ProductItem.Quantity += line.Quantity;
                    }
                }

                Db.Orders.Remove(order);
                await Db.SaveChangesAsync();

                TempData["Ok"] = $"Заказ №{id} удалён, остатки пересчитаны.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Не удалось удалить заказ: " + ex.Message;
            }

            return RedirectToAction(nameof(Orders));
        }

        /* ----------------------------- остатки ----------------------------- */

        public async Task<IActionResult> Stock(string? q)
        {
            Prepare("Остатки", "stock");

            var list = await ProductItemQuery()
                .OrderBy(i => i.Product!.Name)
                .ThenBy(i => i.Size!.Value)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLowerInvariant();
                list = list.Where(i => (i.Product?.Name ?? string.Empty).ToLowerInvariant().Contains(term)).ToList();
            }

            ViewBag.Query = q;
            return View("~/Views/Panel/Stock.cshtml", list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveStock(int[]? itemId, int[]? qty)
        {
            var errors = new List<string>();

            if (itemId == null || qty == null || itemId.Length != qty.Length)
            {
                TempData["Error"] = "Не удалось прочитать данные формы.";
                return RedirectToAction(nameof(Stock));
            }

            var map = new Dictionary<int, int>();
            for (var i = 0; i < itemId.Length; i++)
            {
                if (itemId[i] <= 0) continue;
                if (qty[i] < 0) errors.Add("Количество не может быть отрицательным.");
                map[itemId[i]] = qty[i];
            }

            if (errors.Count > 0)
            {
                TempData["Error"] = string.Join(" ", errors);
                return RedirectToAction(nameof(Stock));
            }

            var items = await Db.ProductItems.Where(i => map.Keys.Contains(i.Id)).ToListAsync();

            try
            {
                foreach (var item in items)
                {
                    item.Quantity = map[item.Id];
                }

                await Db.SaveChangesAsync();
                TempData["Ok"] = $"Остатки обновлены: {items.Count} поз.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Не удалось сохранить остатки: " + ex.Message;
            }

            return RedirectToAction(nameof(Stock));
        }

        /* ----------------------------- помощники ----------------------------- */

        private static Dictionary<int, int> MergePairs(int[]? ids, int[]? quantities)
        {
            var result = new Dictionary<int, int>();

            if (ids == null || quantities == null) return result;

            for (var i = 0; i < ids.Length && i < quantities.Length; i++)
            {
                if (ids[i] <= 0 || quantities[i] <= 0) continue;

                result[ids[i]] = result.GetValueOrDefault(ids[i]) + quantities[i];
            }

            return result;
        }

        private static Order BuildPostedOrder(
            int? id,
            DateOnly date,
            string last,
            string first,
            string? middle,
            Dictionary<int, int> pairs,
            List<ProductItem> items)
        {
            var order = new Order
            {
                Id = id ?? 0,
                OrderDate = date,
                ClientLastName = last,
                ClientFirstName = first,
                ClientMiddleName = middle
            };

            foreach (var (itemId, qty) in pairs)
            {
                var item = items.FirstOrDefault(i => i.Id == itemId);
                order.Items.Add(new OrderItem
                {
                    ProductItemId = itemId,
                    Quantity = qty,
                    UnitPrice = item?.Product?.Price ?? 0m,
                    ProductItem = item
                });
            }

            return order;
        }
    }
}
