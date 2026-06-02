using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebMyPham.Models;

namespace WebMyPham.Controllers
{
    public class OrderController : Controller
    {
        private readonly AppDbContext _context;

        public OrderController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult History(string status, string keyword, DateTime? fromDate, DateTime? toDate)
        {
            string? userEmail = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login", "Account");
            }

            var orders = _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .Where(o => o.UserEmail == userEmail)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                orders = orders.Where(o => o.Status == status);

            if (!string.IsNullOrEmpty(keyword))
                orders = orders.Where(o => o.Id.ToString().Contains(keyword));

            if (fromDate != null)
                orders = orders.Where(o => o.OrderDate >= fromDate);

            if (toDate != null)
                orders = orders.Where(o => o.OrderDate <= toDate);

            return View(orders.OrderByDescending(o => o.OrderDate).ToList());
        }

        public IActionResult Cancel(int id)
        {
            string? userEmail = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login", "Account");
            }

            var order = _context.Orders
                .FirstOrDefault(o => o.Id == id && o.UserEmail == userEmail);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == "Chờ thanh toán" || order.Status == "Đang xử lý" || order.Status == "Đang giao")
            {
                order.Status = "Đã hủy";
                _context.SaveChanges();
            }

            return RedirectToAction("History");
        }

        public IActionResult Detail(int id)
        {
            string? userEmail = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login", "Account");
            }

            var order = _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefault(o => o.Id == id && o.UserEmail == userEmail);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
    }
}