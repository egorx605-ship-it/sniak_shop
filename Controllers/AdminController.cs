using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SneakersShopWeb.Models;

namespace SneakersShopWeb.Controllers
{
    /// <summary>
    /// Панель администратора: всё, что у менеджера, плюс товары и пользователи.
    /// </summary>
    [Authorize(Roles = "Администратор")]
    public class AdminController : PanelController
    {
        public AdminController(ApplicationDbContext db) : base(db)
        {
        }

        public async Task<IActionResult> Products(string? q)
        {
            Prepare("Товары", "products");

            var list = await Db.Products
                .Include(p => p.ProductItems)
                .OrderBy(p => p.Name)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLowerInvariant();
                list = list.Where(p => p.Name.ToLowerInvariant().Contains(term)).ToList();
            }

            ViewBag.Query = q;
            return View("~/Views/Panel/Products.cshtml", list);
        }

        public async Task<IActionResult> Users(string? q)
        {
            Prepare("Пользователи", "users");

            var list = await Db.Users
                .Include(u => u.Role)
                .OrderBy(u => u.Id)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToLowerInvariant();
                list = list.Where(u =>
                        u.Login.ToLowerInvariant().Contains(term) ||
                        u.FullName.ToLowerInvariant().Contains(term))
                    .ToList();
            }

            ViewBag.Query = q;
            return View("~/Views/Panel/Users.cshtml", list);
        }
    }
}
