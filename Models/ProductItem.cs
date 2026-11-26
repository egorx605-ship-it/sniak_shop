using System.ComponentModel.DataAnnotations.Schema;

namespace SneakersShopWeb.Models
{
    [Table("product_items")]
    public class ProductItem
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("product_id")]
        public int ProductId { get; set; }

        [Column("size_id")]
        public int SizeId { get; set; }

        [Column("quantity")]
        public int Quantity { get; set; }

        [ForeignKey("SizeId")]
        public virtual Size? Size { get; set; }

        [ForeignKey("ProductId")]
        public virtual Product? Product { get; set; }
    }
}
