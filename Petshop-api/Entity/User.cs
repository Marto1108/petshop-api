using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Petshop_api.Entity
{
    public enum Role
    {
        Cliente = 0,
        Vendedor = 1,
    }

    [Table("User")]

    public class User
    {

        [Key]
        public int Id { get; set; }

        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public Role Role { get; set; } = Role.Cliente;


        //estado del usuario
        public bool IsActive { get; set; } = true;
    }
}
