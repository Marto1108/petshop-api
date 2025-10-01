using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Petshop_api.Entity
{
    [Table("Category")]
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(400)] 
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;


    }
}
