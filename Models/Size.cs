using System.ComponentModel.DataAnnotations.Schema;

namespace SneakersShopWeb.Models
{
    [Table("sizes")]
    public class Size
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("value")]
        public string Value { get; set; } = string.Empty;
    }
}