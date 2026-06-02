using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using WebMyPham.Models;
using WebMyPham.Services;
namespace WebMyPham.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly EmailService _emailService;

        public AccountController(AppDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // LOGIN
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string email, string password)
        {
            var user = _context.Users
                .FirstOrDefault(x =>
                    x.Email == email &&
                    x.Password == password);

            if (user != null)
            {
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("UserRole", user.Role);

                // NẰM Ở ĐÂY
                if (user.Role == "Admin")
                {
                    return RedirectToAction("Dashboard", "Admin");
                }

                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Sai tài khoản hoặc mật khẩu";

            return View();
        }


        // LOGOUT
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");

        }
        // REGISTER
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(User user)
        {
            if (ModelState.IsValid)
            {
                _context.Users.Add(user);

                _context.SaveChanges();

                return RedirectToAction("Login");
            }

            return View(user);
        }
        public IActionResult Profile()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login");
            }

            var user = _context.Users
                .FirstOrDefault(x => x.Email == userEmail);

            var recentOrders = _context.Orders
                .Where(o => o.UserEmail == userEmail)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToList();

            ViewBag.RecentOrders = recentOrders;

            return View(user);
        }

        public IActionResult OrderHistory(string? status, string? keyword, DateTime? fromDate, DateTime? toDate)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var orders = _context.Orders
                .Where(x => x.UserEmail == userEmail)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                orders = orders.Where(x => x.Status == status);
            }

            if (!string.IsNullOrEmpty(keyword))
            {
                orders = orders.Where(x =>
                    x.Id.ToString().Contains(keyword) ||
                    x.FullName.Contains(keyword));
            }

            if (fromDate != null)
            {
                orders = orders.Where(x => x.OrderDate.Date >= fromDate.Value.Date);
            }

            if (toDate != null)
            {
                orders = orders.Where(x => x.OrderDate.Date <= toDate.Value.Date);
            }

            ViewBag.Status = status;
            ViewBag.Keyword = keyword;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            return View(orders.OrderByDescending(x => x.Id).ToList());
        }

        public IActionResult OrderDetail(int id)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var order = _context.Orders
                .FirstOrDefault(x => x.Id == id && x.UserEmail == userEmail);

            if (order == null)
            {
                return NotFound();
            }

            ViewBag.OrderDetails = _context.OrderDetails
                .Where(x => x.OrderId == id)
                .ToList();

            return View(order);
        }

        public IActionResult CancelOrder(int id)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            var order = _context.Orders.FirstOrDefault(x => x.Id == id && x.UserEmail == userEmail);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == "Đang xử lý" || order.Status == "Chờ thanh toán")
            {
                order.Status = "Đã hủy";
                _context.SaveChanges();
            }

            return RedirectToAction("OrderHistory");
        }

        public IActionResult Address()
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (email == null) return RedirectToAction("Login");

            var user = _context.Users.FirstOrDefault(x => x.Email == email);
            return View(user);
        }

        [HttpPost]
        public IActionResult Address(User model)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (email == null) return RedirectToAction("Login");

            var user = _context.Users.FirstOrDefault(x => x.Email == email);

            if (user != null)
            {
                user.FullName = model.FullName;
                user.Phone = model.Phone;
                user.Address = model.Address;
                user.City = model.City;
                user.District = model.District;
                user.Ward = model.Ward;

                _context.SaveChanges();

                HttpContext.Session.SetString("UserPhone", user.Phone ?? "");
                HttpContext.Session.SetString("UserAddress", user.Address ?? "");
                HttpContext.Session.SetString("UserCity", user.City ?? "");
                HttpContext.Session.SetString("UserDistrict", user.District ?? "");
                HttpContext.Session.SetString("UserWard", user.Ward ?? "");

                TempData["Success"] = "Cập nhật địa chỉ thành công!";
            }

            return RedirectToAction("Address");
        }                                                                                                                                           

        public IActionResult PersonalInfo()
        {
            var email = HttpContext.Session.GetString("UserEmail");

            var user = _context.Users
                .FirstOrDefault(x => x.Email == email);

            return View(user);
        }

        [HttpPost]
        public IActionResult PersonalInfo(User model)
        {
            var email = HttpContext.Session.GetString("UserEmail");
            if (email == null) return RedirectToAction("Login");

            var user = _context.Users.FirstOrDefault(x => x.Email == email);

            if (user != null)
            {
                user.FullName = model.FullName;
                user.Phone = model.Phone;
                user.BirthDate = model.BirthDate;
                user.Gender = model.Gender;

                if (!string.IsNullOrWhiteSpace(model.Password))
                {
                    user.Password = model.Password;
                }

                _context.SaveChanges();

                HttpContext.Session.SetString("UserName", user.FullName);
                TempData["Success"] = "Cập nhật thông tin thành công!";
            }

            return RedirectToAction("PersonalInfo");
        }
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string Email)
        {
            var user = _context.Users
                               .FirstOrDefault(x => x.Email == Email);

            if (user == null)
            {
                ViewBag.Error = "Email không tồn tại";
                return View();
            }

            Random random = new Random();

            string otp = random.Next(100000, 999999).ToString();

            HttpContext.Session.SetString("ResetOTP", otp);
            HttpContext.Session.SetString("ResetEmail", Email);

            await _emailService.SendEmailAsync(
                Email,
                "Mã xác thực khôi phục mật khẩu",
                $"<h2>Mã OTP của bạn là: {otp}</h2>"
            );

            return RedirectToAction("VerifyOtp");
        }
        [HttpGet]
        public IActionResult VerifyOtp()
        {
            return View();
        }

        public async Task<IActionResult> ResendOtp()
        {
            string? email = HttpContext.Session.GetString("ResetEmail");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("ForgotPassword");
            }

            Random random = new Random();
            string otp = random.Next(100000, 999999).ToString();

            HttpContext.Session.SetString("ResetOTP", otp);

            await _emailService.SendEmailAsync(
                email,
                "Mã xác thực khôi phục mật khẩu",
                $"<h2>Mã OTP mới của bạn là: {otp}</h2>"
            );

            TempData["Success"] = "Mã xác thực mới đã được gửi.";
            return RedirectToAction("VerifyOtp");
        }
        [HttpPost]
        public IActionResult VerifyOtp(
    string d1,
    string d2,
    string d3,
    string d4,
    string d5,
    string d6)
        {
            string inputOtp = d1 + d2 + d3 + d4 + d5 + d6;

            string? savedOtp =
                HttpContext.Session.GetString("ResetOTP");

            if (inputOtp != savedOtp)
            {
                ViewBag.Error = "OTP không đúng";
                return View();
            }

            return RedirectToAction("ResetPassword");
        }

        [HttpGet]
        public IActionResult ResetPassword()
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("ForgotPassword");
            }
            return View();
        }

        [HttpPost]
        public IActionResult ResetPassword(string password, string confirmPassword)
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("ForgotPassword");
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                ViewBag.Error = "Mật khẩu phải có ít nhất 6 ký tự.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            var user = _context.Users.FirstOrDefault(x => x.Email == email);
            if (user == null)
            {
                ViewBag.Error = "Không tìm thấy tài khoản.";
                return View();
            }

            user.Password = password;
            _context.SaveChanges();

            HttpContext.Session.Remove("ResetOTP");
            HttpContext.Session.Remove("ResetEmail");

            TempData["Success"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.";
            return RedirectToAction("Login");
        }

    }
}