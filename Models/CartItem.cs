namespace WebMyPham.Models
{
    public class CartItem
    {
        public int Id { get; set; }

        public string UserEmail { get; set; } = "";

        public int ProductId { get; set; }

        public string ProductName { get; set; } = "";

        public string ImageUrl { get; set; } = "";

        public decimal Price { get; set; }

        public int Quantity { get; set; }

        public bool IsSelected { get; set; } = true;

        public string? Brand { get; set; }
        public string Volume { get; set; } = "";
    }
}