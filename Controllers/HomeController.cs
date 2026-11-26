using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SneakersShopWeb.Models;

namespace SneakersShopWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            // Загружаем товары вместе с их размерами
            var products = _context.Products
                .Include(p => p.ProductItems)
                .ThenInclude(pi => pi.Size)
                .ToList();
                
            return View(products);
        }
    }
}