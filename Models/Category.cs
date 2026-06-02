using System.ComponentModel.DataAnnotations;

namespace WebMyPham.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        public string? Slug { get; set; }

        public string? ParentCategory { get; set; }

        public string? Description { get; set; }

        public string? ImageUrl { get; set; }

        public bool ShowOnMenu { get; set; } = true;

        public bool IsActive { get; set; } = true;

        public string? MetaTitle { get; set; }

        public string? Keywords { get; set; }
    }
}