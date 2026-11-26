using System.ComponentModel.DataAnnotations.Schema;

namespace SneakersShopWeb.Models
{
    [Table("products")]
    public class Product
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [Column("description")]
        public string? Description { get; set; }

        [Column("price")]
        public decimal Price { get; set; }

        [Column("image_path")]
        public string? ImagePath { get; set; }

        [Column("category_id")]
        public int CategoryId { get; set; }

        // Связь с размерами
        public virtual ICollection<ProductItem> ProductItems { get; set; } = new List<ProductItem>();
    }
}