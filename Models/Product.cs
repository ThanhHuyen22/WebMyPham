namespace WebMyPham.Models
{
    public class Product
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public decimal Price { get; set; }

        public int Stock { get; set; } = 0;

        public string ImageUrl { get; set; } = "";

        public string Category { get; set; } = "";

        public string? SkinType { get; set; }

        public string? Brand { get; set; }

        public string Volume { get; set; } = "30ML";

        public bool IsActive { get; set; } = true;

        public int? BrandId { get; set; }
        public string? Tags { get; set; }
    }
}