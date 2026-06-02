using Microsoft.AspNetCore.Mvc; 
using WebMyPham.Models;
using Microsoft.AspNetCore.Http;
using System.IO;
using ClosedXML.Excel;

namespace WebMyPham.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        // DASHBOARD
        public IActionResult Dashboard()
        {
            ViewData["Active"] = "Dashboard";

            ViewBag.TotalProducts = _context.Products.Count();
            ViewBag.TotalOrders = _context.Orders.Count();
            ViewBag.TotalUsers = _context.Users.Count();

            ViewBag.TotalRevenue = _context.Orders
                .Where(x => x.Status != "Đã hủy")
                .Sum(x => (decimal?)x.TotalAmount) ?? 0;

            ViewBag.TodayRevenue = _context.Orders
                .Where(x => x.Status != "Đã hủy" && x.OrderDate.Date == DateTime.Today)
                .Sum(x => (decimal?)x.TotalAmount) ?? 0;

            ViewBag.TodayOrders = _context.Orders
                .Count(x => x.Status != "Đã hủy" && x.OrderDate.Date == DateTime.Today);

            var revenueByDay = new List<decimal>();
            var dayLabels = new List<string>();

            for (int i = 6; i >= 0; i--)
            {
                var day = DateTime.Today.AddDays(-i);

                var revenue = _context.Orders
                    .Where(x => x.Status != "Đã hủy" && x.OrderDate.Date == day.Date)
                    .Sum(x => (decimal?)x.TotalAmount) ?? 0;

                revenueByDay.Add(revenue);
                dayLabels.Add(day.ToString("dd/MM"));
            }

            ViewBag.RevenueByDay = revenueByDay;
            ViewBag.DayLabels = dayLabels;
            ViewBag.MaxDayRevenue = revenueByDay.Max() == 0 ? 1 : revenueByDay.Max();

            var revenueByMonth = new List<decimal>();

            for (int i = 6; i >= 0; i--)
            {
                var month = DateTime.Now.AddMonths(-i).Month;
                var year = DateTime.Now.AddMonths(-i).Year;

                var revenue = _context.Orders
                    .Where(x =>
                        x.Status != "Đã hủy" &&
                        x.OrderDate.Month == month &&
                        x.OrderDate.Year == year)
                    .Sum(x => (decimal?)x.TotalAmount) ?? 0;

                revenueByMonth.Add(revenue);
            }

            ViewBag.RevenueByMonth = revenueByMonth;
            ViewBag.MaxRevenue = revenueByMonth.Max() == 0 ? 1 : revenueByMonth.Max();

            var revenueByYear = new List<decimal>();
            var yearLabels = new List<int>();

            for (int i = 4; i >= 0; i--)
            {
                int year = DateTime.Now.Year - i;

                var revenue = _context.Orders
                    .Where(x => x.Status != "Đã hủy" && x.OrderDate.Year == year)
                    .Sum(x => (decimal?)x.TotalAmount) ?? 0;

                revenueByYear.Add(revenue);
                yearLabels.Add(year);
            }

            ViewBag.RevenueByYear = revenueByYear;
            ViewBag.YearLabels = yearLabels;
            ViewBag.MaxYearRevenue = revenueByYear.Max() == 0 ? 1 : revenueByYear.Max();

            ViewBag.LatestOrders = _context.Orders
                .OrderByDescending(x => x.Id)
                .Take(5)
                .ToList();

            ViewBag.NewOrders = _context.Orders
                .OrderByDescending(x => x.Id)
                .Take(3)
                .ToList();

            ViewBag.NewUsersList = _context.Users
                .OrderByDescending(x => x.Id)
                .Take(3)
                .ToList();

            ViewBag.LowStockProducts = _context.Products
                .Where(x => x.Stock <= 10)
                .OrderBy(x => x.Stock)
                .Take(3)
                .ToList();

            return View();
        }

        // TÌM KIẾM HỆ THỐNG
        public IActionResult Search(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
                return RedirectToAction("Dashboard");

            var products = _context.Products
                .Where(x => x.Name.Contains(keyword))
                .ToList();

            return View(products);
        }

        // XUẤT BÁO CÁO EXCEL
        public IActionResult ExportReport()
        {
            var orders = _context.Orders
                .OrderByDescending(x => x.Id)
                .ToList();

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("BaoCaoDonHang");

                ws.Cell(1, 1).Value = "Mã đơn";
                ws.Cell(1, 2).Value = "Khách hàng";
                ws.Cell(1, 3).Value = "Email";
                ws.Cell(1, 4).Value = "Số điện thoại";
                ws.Cell(1, 5).Value = "Địa chỉ";
                ws.Cell(1, 6).Value = "Thanh toán";
                ws.Cell(1, 7).Value = "Tổng tiền";
                ws.Cell(1, 8).Value = "Trạng thái";
                ws.Cell(1, 9).Value = "Ngày đặt";

                var header = ws.Range("A1:I1");
                header.Style.Font.Bold = true;
                header.Style.Fill.BackgroundColor = XLColor.LightBlue;
                header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                header.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                header.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                int row = 2;

                foreach (var item in orders)
                {
                    ws.Cell(row, 1).Value = "#SK-" + item.Id.ToString("00000");
                    ws.Cell(row, 2).Value = item.FullName;
                    ws.Cell(row, 3).Value = item.UserEmail;
                    ws.Cell(row, 4).Value = item.Phone;
                    ws.Cell(row, 5).Value = $"{item.Address}, {item.Ward}, {item.City}";
                    ws.Cell(row, 6).Value = item.PaymentMethod;
                    ws.Cell(row, 7).Value = item.TotalAmount;
                    ws.Cell(row, 8).Value = item.Status;
                    ws.Cell(row, 9).Value = item.OrderDate;

                    row++;
                }

                var table = ws.Range($"A1:I{row - 1}");
                table.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                table.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                table.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                ws.Column(7).Style.NumberFormat.Format = "#,##0 đ";
                ws.Column(9).Style.DateFormat.Format = "dd/MM/yyyy";

                ws.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);

                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"BaoCaoDonHang_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
                    );
                }
            }
        }
        // QUẢN LÝ ĐƠN HÀNG
        public IActionResult Orders(
      string? keyword,
      string? status,
      DateTime? orderDate,
      string? paymentMethod,
      string? priceRange,
      int page = 1)
        {
            ViewData["Active"] = "Orders";
            ViewBag.Keyword = keyword;
            ViewBag.Status = status;
            ViewBag.OrderDate = orderDate?.ToString("yyyy-MM-dd");
            ViewBag.PaymentMethod = paymentMethod;
            ViewBag.PriceRange = priceRange;

            const int pageSize = 5;

            if (page < 1) page = 1;

            var orders = _context.Orders.AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                orders = orders.Where(x =>
                    x.Id.ToString().Contains(keyword) ||
                    x.FullName.Contains(keyword) ||
                    x.UserEmail.Contains(keyword) ||
                    x.Phone.Contains(keyword));
            }

            if (!string.IsNullOrEmpty(status))
                orders = orders.Where(x => x.Status == status);

            if (orderDate.HasValue)
                orders = orders.Where(x => x.OrderDate.Date == orderDate.Value.Date);

            if (!string.IsNullOrEmpty(paymentMethod))
                orders = orders.Where(x => x.PaymentMethod == paymentMethod);

            if (priceRange == "under500")
                orders = orders.Where(x => x.TotalAmount < 500000);
            else if (priceRange == "500to1000")
                orders = orders.Where(x => x.TotalAmount >= 500000 && x.TotalAmount <= 1000000);
            else if (priceRange == "over1000")
                orders = orders.Where(x => x.TotalAmount > 1000000);

            var totalItems = orders.Count();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            if (totalPages == 0) totalPages = 1;
            if (page > totalPages) page = totalPages;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            var result = orders
                .OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return View(result);
        }

        // CHI TIẾT ĐƠN HÀNG
        public IActionResult OrderDetail(int id)
        {
            var order = _context.Orders.FirstOrDefault(x => x.Id == id);

            if (order == null)
                return NotFound();

            ViewBag.Details = _context.OrderDetails
                .Where(x => x.OrderId == id)
                .ToList();

            return View(order);
        }

        // QUẢN LÝ SẢN PHẨM
        public IActionResult Products(string? keyword, string? category, string? sort, int page = 1)
        {
            ViewData["Active"] = "Products";
            const int pageSize = 8;
            if (page < 1) page = 1;

            var products = _context.Products.AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                products = products.Where(x => x.Name.Contains(keyword));
            }

            if (!string.IsNullOrEmpty(category))
            {
                products = products.Where(x => x.Category.Contains(category));
            }

            if (sort == "price_asc")
                products = products.OrderBy(x => x.Price);
            else if (sort == "price_desc")
                products = products.OrderByDescending(x => x.Price);
            else if (sort == "stock_asc")
                products = products.OrderBy(x => x.Stock);
            else
                products = products.OrderByDescending(x => x.Id);

            var totalItems = products.Count();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages == 0) totalPages = 1;
            if (page > totalPages) page = totalPages;

            ViewBag.Keyword = keyword;
            ViewBag.Category = category;
            ViewBag.Sort = sort;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.PageSize = pageSize;

            return View(products.Skip((page - 1) * pageSize).Take(pageSize).ToList());
        }

        // THÊM SẢN PHẨM
        [HttpGet]
        public IActionResult CreateProduct()
        {
            ViewData["Active"] = "Products";
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Brands = _context.Brands.ToList();

            return View(new Product());
        }
        [HttpPost]
        public IActionResult CreateProduct(Product product, IFormFile? ImageFile)
        {
            ViewData["Active"] = "Products";

            product.Name = product.Name?.Trim() ?? "";
            product.Category = product.Category?.Trim() ?? "";
            product.Brand = product.Brand?.Trim();
            product.Description = product.Description?.Trim() ?? "";
            product.Volume = string.IsNullOrWhiteSpace(product.Volume) ? "30ML" : product.Volume.Trim();
            product.Tags = product.Tags?.Trim();

            if (ImageFile != null && ImageFile.Length > 0)
            {
                product.ImageUrl = SaveUpload(ImageFile);
            }

            if (string.IsNullOrWhiteSpace(product.ImageUrl))
                product.ImageUrl = "/images/products/serum1.webp";

            if (string.IsNullOrWhiteSpace(product.Name))
                ModelState.AddModelError("Name", "Vui lòng nhập tên sản phẩm.");

            if (string.IsNullOrWhiteSpace(product.Category))
                ModelState.AddModelError("Category", "Vui lòng chọn danh mục.");

            if (product.Price <= 0)
                ModelState.AddModelError("Price", "Giá bán phải lớn hơn 0.");

            if (product.Stock < 0)
                ModelState.AddModelError("Stock", "Số lượng tồn kho không được âm.");

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.Categories.ToList();
                ViewBag.Brands = _context.Brands.ToList();
                return View(product);
            }

            _context.Products.Add(product);
            _context.SaveChanges();
            TempData["Success"] = "Đã thêm sản phẩm thành công!";

            return RedirectToAction("Products");
        }
        // SỬA SẢN PHẨM
        public IActionResult EditProduct(int id)
        {
            ViewData["Active"] = "Products";
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.Brands = _context.Brands.ToList();
            var product = _context.Products.Find(id);

            if (product == null)
                return NotFound();

            return View(product);
        }

        [HttpPost]
        public IActionResult EditProduct(Product product, IFormFile? ImageFile)
        {
            ViewData["Active"] = "Products";

            product.Name = product.Name?.Trim() ?? "";
            product.Category = product.Category?.Trim() ?? "";
            product.Brand = product.Brand?.Trim();
            product.SkinType = product.SkinType?.Trim();
            product.Description = product.Description?.Trim() ?? "";
            product.Volume = string.IsNullOrWhiteSpace(product.Volume) ? "30ML" : product.Volume.Trim();
            product.Tags = product.Tags?.Trim();

            if (ImageFile != null && ImageFile.Length > 0)
            {
                product.ImageUrl = SaveUpload(ImageFile);
            }

            if (string.IsNullOrWhiteSpace(product.ImageUrl))
                product.ImageUrl = "/images/products/serum1.webp";

            if (string.IsNullOrWhiteSpace(product.Name))
                ModelState.AddModelError("Name", "Vui lòng nhập tên sản phẩm.");

            if (string.IsNullOrWhiteSpace(product.Category))
                ModelState.AddModelError("Category", "Vui lòng chọn danh mục.");

            if (product.Price <= 0)
                ModelState.AddModelError("Price", "Giá bán phải lớn hơn 0.");

            if (product.Stock < 0)
                ModelState.AddModelError("Stock", "Số lượng tồn kho không được âm.");

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.Categories.ToList();
                ViewBag.Brands = _context.Brands.ToList();
                return View(product);
            }

            _context.Products.Update(product);
            _context.SaveChanges();
            TempData["Success"] = "Đã cập nhật sản phẩm thành công!";

            return RedirectToAction("Products");
        }

        // XÓA SẢN PHẨM
        public IActionResult DeleteProduct(int id)
        {
            var product = _context.Products.Find(id);

            if (product == null)
                return NotFound();

            _context.Products.Remove(product);
            _context.SaveChanges();

            return RedirectToAction("Products");
        }

        // QUẢN LÝ KHÁCH HÀNG
        public IActionResult Users(string? keyword, string? type)
        {
            ViewData["Active"] = "Users";
            var users = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                users = users.Where(x =>
                    x.FullName.Contains(keyword) ||
                    x.Email.Contains(keyword) ||
                    (x.Phone != null && x.Phone.Contains(keyword)));
            }

            if (type == "locked")
                users = users.Where(x => x.Role == "Locked");

            if (type == "vip")
                users = users.Where(x => x.Points >= 1000);

            if (type == "new")
                users = users.OrderByDescending(x => x.Id).Take(30);

            ViewBag.TotalUsers = _context.Users.Count();
            ViewBag.ActiveUsers = _context.Users.Count(x => x.Role != "Locked");
            ViewBag.NewUsers = _context.Users.OrderByDescending(x => x.Id).Take(30).Count();

            return View(users.ToList());
        }
        public IActionResult CreateUser()
        {
            ViewData["Active"] = "Users";
            return View();
        }

        [HttpPost]
        public IActionResult CreateUser(User user)
        {
            if (string.IsNullOrEmpty(user.FullName))
            {
                ModelState.AddModelError("", "Vui lòng nhập họ tên.");
            }

            if (string.IsNullOrEmpty(user.Email))
            {
                ModelState.AddModelError("", "Vui lòng nhập email.");
            }

            if (!ModelState.IsValid)
            {
                return View(user);
            }

            user.Role = "User";

            if (string.IsNullOrEmpty(user.Password))
            {
                user.Password = "123456";
            }

            _context.Users.Add(user);
            _context.SaveChanges();

            TempData["Success"] = "Thêm khách hàng thành công!";

            return RedirectToAction("Users");
        }

        // KHÓA / MỞ KHÓA / XÓA KHÁCH HÀNG
        public IActionResult LockUser(int id)
        {
            var user = _context.Users.Find(id);

            if (user == null)
                return NotFound();

            user.Role = "Locked";
            _context.SaveChanges();

            return RedirectToAction("Users");
        }

        public IActionResult UnlockUser(int id)
        {
            var user = _context.Users.Find(id);

            if (user == null)
                return NotFound();

            user.Role = "User";
            _context.SaveChanges();

            return RedirectToAction("Users");
        }

        public IActionResult DeleteUser(int id)
        {
            var user = _context.Users.Find(id);

            if (user == null)
                return NotFound();

            _context.Users.Remove(user);
            _context.SaveChanges();

            return RedirectToAction("Users");
        }

        public IActionResult Customers()
        {
            return RedirectToAction("Users");
        }
        public IActionResult Settings()
        {
            ViewData["Active"] = "Settings";
            var setting = _context.SiteSettings.FirstOrDefault();

            if (setting == null)
            {
                setting = new SiteSetting
                {
                    StoreName = "Skince Official",
                    Email = "contact@skince.com",
                    Description = "Skince - Giải pháp chăm sóc da khoa học.",
                    LogoUrl = ""
                };

                _context.SiteSettings.Add(setting);
                _context.SaveChanges();
            }

            return View(setting);
        }

        [HttpPost]
        public IActionResult SaveSettings(SiteSetting model, IFormFile? LogoFile)
        {
            var setting = _context.SiteSettings.FirstOrDefault();

            if (setting == null)
            {
                setting = new SiteSetting();
                _context.SiteSettings.Add(setting);
            }

            setting.StoreName = model.StoreName ?? "";
            setting.Email = model.Email ?? "";
            setting.Description = model.Description ?? "";

            if (LogoFile != null && LogoFile.Length > 0)
            {
                var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                var fileName = Guid.NewGuid() + Path.GetExtension(LogoFile.FileName);
                var filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    LogoFile.CopyTo(stream);
                }

                setting.LogoUrl = "/uploads/" + fileName;
            }

            _context.SaveChanges();

            TempData["Success"] = "Lưu cài đặt thành công!";
            return RedirectToAction("Settings");
        }
        [HttpPost]
        public IActionResult UpdateOrderStatus(int id, string status)
        {
            var order = _context.Orders.FirstOrDefault(x => x.Id == id);

            if (order == null)
                return NotFound();

            // Nếu chuyển sang Đã hủy lần đầu
            if (status == "Đã hủy" && order.Status != "Đã hủy")
            {
                var details = _context.OrderDetails
                    .Where(x => x.OrderId == order.Id)
                    .ToList();

                foreach (var item in details)
                {
                    var product = _context.Products
                        .FirstOrDefault(x => x.Id == item.ProductId);

                    if (product != null)
                    {
                        product.Stock += item.Quantity;
                    }
                }
            }

            order.Status = status;
            _context.SaveChanges();

            return RedirectToAction("Orders");
        }
        public IActionResult CreateOrder()
        {
            ViewBag.Products = _context.Products
                .Where(x => x.IsActive)
                .ToList();

            ViewBag.Users = _context.Users.ToList();

            return View();
        }

        [HttpPost]
        public IActionResult CreateOrder(
            string fullName,
            string userEmail,
            string phone,
            string address,
            string city,
            string ward,
            string paymentMethod,
            int[] productIds,
            int[] quantities)
        {
            if (productIds == null || productIds.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn ít nhất 1 sản phẩm.";
                return RedirectToAction("CreateOrder");
            }

            decimal total = 0;

            var order = new Order
            {
                FullName = fullName,
                UserEmail = userEmail,
                Phone = phone,
                Address = address,
                City = city,
                Ward = ward,
                PaymentMethod = paymentMethod,
                Status = "Đang xử lý",
                OrderDate = DateTime.Now,
                TotalAmount = 0
            };

            _context.Orders.Add(order);
            _context.SaveChanges();
            for (int i = 0; i < productIds.Length; i++)
            {
                var product = _context.Products.Find(productIds[i]);

                if (product == null) continue;

                int quantity = quantities[i] <= 0 ? 1 : quantities[i];

                if (product.Stock < quantity)
                {
                    TempData["Error"] = $"Sản phẩm {product.Name} chỉ còn {product.Stock} sản phẩm.";
                    return RedirectToAction("CreateOrder");
                }

                decimal lineTotal = product.Price * quantity;

                total += lineTotal;

                product.Stock -= quantity;

                _context.OrderDetails.Add(new OrderDetail
                {
                    OrderId = order.Id,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = quantity,
                    Price = product.Price
                });
            }

            order.TotalAmount = total;

            _context.SaveChanges();

            TempData["Success"] = "Tạo đơn hàng thành công!";
            return RedirectToAction("Orders");
        }
        public IActionResult CreateCategory()
        {
            return View();
        }

        [HttpPost]
        public IActionResult CreateCategory(Category category)
        {
            if (!ModelState.IsValid)
            {
                return View(category);
            }

            if (string.IsNullOrWhiteSpace(category.Slug))
            {
                category.Slug = category.Name
                    .ToLower()
                    .Replace(" ", "-");
            }

            _context.Categories.Add(category);
            _context.SaveChanges();

            return RedirectToAction("Products");
        }


        private string AdminSettingPath(string fileName)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "admin-settings");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            return Path.Combine(folder, fileName);
        }

        private string ReadAdminSettingFile(string fileName, string defaultValue = "")
        {
            var path = AdminSettingPath(fileName);
            return System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : defaultValue;
        }

        private void WriteAdminSettingFile(string fileName, string value)
        {
            var path = AdminSettingPath(fileName);
            System.IO.File.WriteAllText(path, value ?? "");
        }

        public IActionResult SettingsSeo()
        {
            ViewData["Active"] = "Settings";
            ViewBag.MetaTitle = ReadAdminSettingFile("seo-title.txt", "Skince | Mỹ phẩm thuần chay cao cấp & Khoa học");
            ViewBag.MetaDescription = ReadAdminSettingFile("seo-description.txt", "Skince mang đến các giải pháp chăm sóc da tinh khiết, kết hợp giữa tri thức khoa học hiện đại và thành phần thảo mộc quý hiếm.");
            ViewBag.Keywords = ReadAdminSettingFile("seo-keywords.txt", "Mỹ phẩm thuần chay, Skincare cao cấp");
            return View();
        }

        [HttpPost]
        public IActionResult SaveSeoSettings(string metaTitle, string metaDescription, string keywords)
        {
            WriteAdminSettingFile("seo-title.txt", metaTitle);
            WriteAdminSettingFile("seo-description.txt", metaDescription);
            WriteAdminSettingFile("seo-keywords.txt", keywords);
            TempData["Success"] = "Đã lưu cấu hình SEO.";
            return RedirectToAction("SettingsSeo");
        }

        public IActionResult SettingsPolicy()
        {
            ViewData["Active"] = "Settings";
            ViewBag.PolicyContent = ReadAdminSettingFile("policy-content.txt", "Điều khoản Dịch vụ Skince\n\n1. Định nghĩa\nSkince là hệ thống quản lý chăm sóc da và thương mại điện tử.\n\n2. Sử dụng tài khoản\nBạn phải cung cấp thông tin chính xác khi đăng ký tài khoản.\n\n3. Chính sách quyền riêng tư\nDữ liệu cá nhân của bạn được bảo mật theo tiêu chuẩn nội bộ.\n\n4. Giới hạn trách nhiệm\nChúng tôi không chịu trách nhiệm cho các thiệt hại gián tiếp phát sinh từ việc sử dụng sản phẩm không đúng hướng dẫn.");
            return View();
        }

        [HttpPost]
        public IActionResult SavePolicySettings(string policyContent)
        {
            WriteAdminSettingFile("policy-content.txt", policyContent);
            TempData["Success"] = "Đã lưu chính sách pháp lý.";
            return RedirectToAction("SettingsPolicy");
        }

        public IActionResult SettingsShipping()
        {
            ViewData["Active"] = "Settings";
            ViewBag.FreeShippingEnabled = ReadAdminSettingFile("shipping-free-enabled.txt", "true");
            ViewBag.MinOrder = ReadAdminSettingFile("shipping-min-order.txt", "500000");
            ViewBag.CityFee = ReadAdminSettingFile("shipping-city-fee.txt", "25000");
            ViewBag.ProvinceFee = ReadAdminSettingFile("shipping-province-fee.txt", "45000");
            return View();
        }

        [HttpPost]
        public IActionResult SaveShippingSettings(string freeShippingEnabled, string minOrder, string cityFee, string provinceFee)
        {
            WriteAdminSettingFile("shipping-free-enabled.txt", freeShippingEnabled == "on" ? "true" : "false");
            WriteAdminSettingFile("shipping-min-order.txt", minOrder);
            WriteAdminSettingFile("shipping-city-fee.txt", cityFee);
            WriteAdminSettingFile("shipping-province-fee.txt", provinceFee);
            TempData["Success"] = "Đã lưu cấu hình vận chuyển.";
            return RedirectToAction("SettingsShipping");
        }

        public IActionResult SettingsPayment()
        {
            ViewData["Active"] = "Settings";
            ViewBag.MomoEnabled = ReadAdminSettingFile("payment-momo-enabled.txt", "true");
            ViewBag.PartnerCode = ReadAdminSettingFile("payment-momo-partner.txt", "MOMO_SKINCE_001");
            ViewBag.AccessKey = ReadAdminSettingFile("payment-momo-access.txt", "");
            ViewBag.SecretKey = ReadAdminSettingFile("payment-momo-secret.txt", "");
            ViewBag.BankName = ReadAdminSettingFile("payment-bank-name.txt", "TECHCOMBANK");
            ViewBag.BankNumber = ReadAdminSettingFile("payment-bank-number.txt", "1903 4567 8901 22");
            ViewBag.BankOwner = ReadAdminSettingFile("payment-bank-owner.txt", "CONG TY TNHH SKINCE VIET NAM");
            return View();
        }

        [HttpPost]
        public IActionResult SavePaymentSettings(string momoEnabled, string partnerCode, string accessKey, string secretKey, string bankName, string bankNumber, string bankOwner)
        {
            WriteAdminSettingFile("payment-momo-enabled.txt", momoEnabled == "on" ? "true" : "false");
            WriteAdminSettingFile("payment-momo-partner.txt", partnerCode);
            WriteAdminSettingFile("payment-momo-access.txt", accessKey);
            WriteAdminSettingFile("payment-momo-secret.txt", secretKey);
            WriteAdminSettingFile("payment-bank-name.txt", bankName);
            WriteAdminSettingFile("payment-bank-number.txt", bankNumber);
            WriteAdminSettingFile("payment-bank-owner.txt", bankOwner);
            TempData["Success"] = "Đã lưu cấu hình thanh toán.";
            return RedirectToAction("SettingsPayment");
        }

        public IActionResult SettingsPermissions()
        {
            ViewData["Active"] = "Settings";
            var staff = _context.Users
                .Where(x => x.Role == "Admin" || x.Role == "Staff" || x.Role == "Editor" || x.Role == "Viewer")
                .OrderByDescending(x => x.Id)
                .ToList();
            return View(staff);
        }

        [HttpPost]
        public IActionResult AddStaff(string fullName, string email, string password, string role)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            {
                TempData["Error"] = "Vui lòng nhập tên và email nhân viên.";
                return RedirectToAction("SettingsPermissions");
            }
            if (_context.Users.Any(x => x.Email == email))
            {
                TempData["Error"] = "Email nhân viên đã tồn tại.";
                return RedirectToAction("SettingsPermissions");
            }
            _context.Users.Add(new User
            {
                FullName = fullName,
                Email = email,
                Password = string.IsNullOrWhiteSpace(password) ? "123456" : password,
                Role = string.IsNullOrWhiteSpace(role) ? "Staff" : role
            });
            _context.SaveChanges();
            TempData["Success"] = "Đã thêm nhân viên mới.";
            return RedirectToAction("SettingsPermissions");
        }

        [HttpPost]
        public IActionResult UpdateStaffRole(int id, string role)
        {
            var user = _context.Users.Find(id);
            if (user == null) return NotFound();
            user.Role = role;
            _context.SaveChanges();
            TempData["Success"] = "Đã cập nhật vai trò nhân viên.";
            return RedirectToAction("SettingsPermissions");
        }

        [HttpPost]
        public IActionResult DeleteStaff(int id)
        {
            var user = _context.Users.Find(id);
            if (user == null) return NotFound();
            if (user.Email == "admin@gmail.com")
            {
                TempData["Error"] = "Không thể xóa tài khoản admin mặc định.";
                return RedirectToAction("SettingsPermissions");
            }
            _context.Users.Remove(user);
            _context.SaveChanges();
            TempData["Success"] = "Đã xóa nhân viên.";
            return RedirectToAction("SettingsPermissions");
        }

        [HttpGet]
        public IActionResult CreateBrand()
        {
            ViewData["Active"] = "Products";
            return View(new Brand());
        }

        [HttpPost]
        public IActionResult CreateBrand(Brand brand)
        {
            if (!ModelState.IsValid)
            {
                return View(brand);
            }

            _context.Brands.Add(brand);
            _context.SaveChanges();

            return RedirectToAction("Products");
        }
        private string SaveUpload(IFormFile file)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowed.Contains(extension)) return "";

            var fileName = Guid.NewGuid() + extension;
            var filePath = Path.Combine(folder, fileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                file.CopyTo(stream);
            }
            return "/uploads/" + fileName;
        }

    }
}