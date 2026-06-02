namespace WebMyPham.Models
{
    public class Order
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public string UserEmail { get; set; } = "";

        public string FullName { get; set; } = "";

        public string Phone { get; set; } = "";

        public string Address { get; set; } = "";

        public string City { get; set; } = "";

        public string Ward { get; set; } = "";

        public string PaymentMethod { get; set; } = "";

        public decimal TotalAmount { get; set; }

        public string Status { get; set; } = "Đang xử lý";

        public DateTime OrderDate { get; set; } = DateTime.Now;

        public List<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}