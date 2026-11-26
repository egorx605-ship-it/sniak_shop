using Microsoft.AspNetCore.Authorization;
using SneakersShopWeb.Models;

namespace SneakersShopWeb.Controllers
{
    /// <summary>
    /// Панель менеджера: заказы и остатки.
    /// Наследует действия из <see cref="PanelController"/>.
    /// </summary>
    [Authorize(Roles = "Менеджер")]
    public class ManagerController : PanelController
    {
        public ManagerController(ApplicationDbContext db) : base(db)
        {
        }
    }
}
