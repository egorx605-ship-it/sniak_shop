using System.ComponentModel.DataAnnotations.Schema;

namespace SneakersShopWeb.Models
{
    [Table("orders")]
    public class Order
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("order_date")]
        public DateOnly OrderDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [Column("client_last_name")]
        public string ClientLastName { get; set; } = string.Empty;

        [Column("client_first_name")]
        public string ClientFirstName { get; set; } = string.Empty;

        [Column("client_middle_name")]
        public string? ClientMiddleName { get; set; }

        [Column("total_sum")]
        public decimal TotalSum { get; set; }

        public virtual ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

        public string ClientFullName =>
            string.Join(" ", new[] { ClientLastName, ClientFirstName, ClientMiddleName }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    [Table("order_items")]
    public class OrderItem
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("order_id")]
        public int OrderId { get; set; }

        [Column("product_item_id")]
        public int ProductItemId { get; set; }

        [Column("quantity")]
        public int Quantity { get; set; }

        [Column("unit_price")]
        public decimal UnitPrice { get; set; }

        public virtual Order? Order { get; set; }

        public virtual ProductItem? ProductItem { get; set; }
    }
}
