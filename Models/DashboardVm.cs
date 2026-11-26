namespace SneakersShopWeb.Models
{
    public class DashboardVm
    {
        public int OrdersCount { get; set; }
        public int MonthOrders { get; set; }
        public decimal Revenue { get; set; }
        public decimal MonthRevenue { get; set; }
        public int Positions { get; set; }
        public int Units { get; set; }
        public int LowStockCount { get; set; }
        public int UsersCount { get; set; }
        public int ProductsCount { get; set; }
        public List<Order> RecentOrders { get; set; } = new();
        public List<ProductItem> LowStock { get; set; } = new();
    }
}
