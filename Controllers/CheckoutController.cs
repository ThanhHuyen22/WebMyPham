using Microsoft.AspNetCore.Mvc;
using WebMyPham.Models;

namespace WebMyPham.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly AppDbContext _context;

        public CheckoutController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var email = HttpContext.Session.GetString("UserEmail");

            if (email == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _context.Users.FirstOrDefault(x => x.Email == email);

            ViewBag.FullName = user?.FullName ?? "";
            ViewBag.Phone = user?.Phone ?? "";
            ViewBag.Address = user?.Address ?? "";
            ViewBag.City = user?.City ?? "";
            ViewBag.District = user?.District ?? "";
            ViewBag.Ward = user?.Ward ?? "";

            var cartItems = _context.CartItems
                .Where(x => x.UserEmail == email && x.IsSelected)
                .ToList();

            return View(cartItems);
        }

        [HttpPost]
        public IActionResult PlaceOrder(
            string fullName,
            string phone,
            string address,
            string city,
            string district,
            string ward,
            string paymentMethod)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var cartItems = _context.CartItems
                .Where(x => x.UserEmail == userEmail && x.IsSelected)
                .ToList();

            if (cartItems.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            decimal total = cartItems.Sum(x => x.Price * x.Quantity);

            var fullAddress = $"{address}, {ward}, {district}, {city}";

            var order = new Order
            {
                UserEmail = userEmail,
                FullName = fullName,
                Phone = phone,
                Address = fullAddress,
                City = city,
                Ward = ward,
                PaymentMethod = paymentMethod,
                TotalAmount = total,
                Status = "Đang xử lý",
                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);
            _context.SaveChanges();

            foreach (var item in cartItems)
            {
                _context.OrderDetails.Add(new OrderDetail
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    Price = item.Price
                });
            }

            _context.CartItems.RemoveRange(cartItems);

            _context.SaveChanges();

            TempData["Success"] = "Đặt hàng thành công!";
            return RedirectToAction("OrderHistory", "Account");
        }
    }
}