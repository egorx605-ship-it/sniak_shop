using System.ComponentModel.DataAnnotations.Schema;

namespace SneakersShopWeb.Models
{
    [Table("users")]
    public class User
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("login")]
        public string Login { get; set; } = string.Empty;

        [Column("last_name")]
        public string LastName { get; set; } = string.Empty;

        [Column("first_name")]
        public string FirstName { get; set; } = string.Empty;

        [Column("middle_name")]
        public string? MiddleName { get; set; }

        [Column("role_id")]
        public int RoleId { get; set; }

        [ForeignKey("RoleId")]
        public virtual Role? Role { get; set; }

        public string FullName =>
            string.Join(" ", new[] { LastName, FirstName, MiddleName }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
    }
}
