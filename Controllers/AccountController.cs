using Microsoft.AspNetCore.Mvc;
using SneakersShopWeb.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace SneakersShopWeb.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string login, string? returnUrl)
        {
            var user = _context.Users.FirstOrDefault(u => u.Login == login);

            if (user != null)
            {
                var roleName = _context.Roles.FirstOrDefault(r => r.Id == user.RoleId)?.Name
                               ?? "Авторизованный пользователь";

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Login),
                    new Claim(ClaimTypes.Role, roleName),
                    new Claim("FullName", user.FullName),
                    new Claim("UserId", user.Id.ToString()),
                    new Claim("RoleId", user.RoleId.ToString()),
                    new Claim("RoleName", roleName)
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                if (user.RoleId == 1)
                {
                    return RedirectToAction("Index", "Admin");
                }

                if (user.RoleId == 2)
                {
                    return RedirectToAction("Index", "Manager");
                }

                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Пользователь с таким логином не найден";
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }
    }
}