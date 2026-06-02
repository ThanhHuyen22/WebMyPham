using System.ComponentModel.DataAnnotations;

namespace WebMyPham.Models
{
    public class Brand
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = "";

        public string? Website { get; set; }

        public string? Description { get; set; }

        public string? AdminNote { get; set; }
    }
}