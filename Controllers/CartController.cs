using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SneakersShopWeb.Models;
using Microsoft.AspNetCore.Http;
using System.Text.Json;

namespace SneakersShopWeb.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        public CartController(ApplicationDbContext context) { _context = context; }

        public IActionResult Index()
        {
            var cart = HttpContext.Session.GetString("Cart");
            var cartIds = string.IsNullOrEmpty(cart)
                ? new List<int>()
                : (JsonSerializer.Deserialize<List<int>>(cart) ?? new List<int>());

            var loaded = _context.ProductItems
                .Include(pi => pi.Product)
                .Include(pi => pi.Size)
                .Where(pi => cartIds.Contains(pi.Id))
                .ToList();

            // Порядок — как добавляли в корзину; битые позиции отбрасываем.
            var items = new List<ProductItem>();
            foreach (var id in cartIds)
            {
                var item = loaded.FirstOrDefault(pi => pi.Id == id);
                if (item?.Product != null)
                {
                    items.Add(item);
                }
            }

            return View(items);
        }

        [HttpPost]
        public IActionResult Add(int itemId)
        {
            var cart = HttpContext.Session.GetString("Cart");
            List<int> cartIds = string.IsNullOrEmpty(cart) 
                ? new List<int>() 
                : (JsonSerializer.Deserialize<List<int>>(cart) ?? new List<int>());

            if (!cartIds.Contains(itemId)) 
            {
                cartIds.Add(itemId);
                HttpContext.Session.SetString("Cart", JsonSerializer.Serialize(cartIds));
                TempData["Message"] = "Товар добавлен в корзину!";
            }
            return RedirectToAction("Index"); 
        }

        [Microsoft.AspNetCore.Authorization.Authorize]
        public IActionResult Checkout()
        {
            HttpContext.Session.Remove("Cart");
            TempData["Success"] = "Заказ успешно оформлен! Спасибо за покупку.";
            return RedirectToAction("Index"); 
        }
    }
}
