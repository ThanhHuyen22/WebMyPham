namespace WebMyPham.Models
{
    public class CustomerViewModel
    {
        public string FullName { get; set; } = "";

        public string Email { get; set; } = "";

        public string? Phone { get; set; }

        public decimal TotalSpent { get; set; }

        public int TotalOrders { get; set; }

        public Order? LastOrder { get; set; }
    }
}