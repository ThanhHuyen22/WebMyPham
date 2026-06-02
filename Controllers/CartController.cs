using Microsoft.AspNetCore.Mvc;
using WebMyPham.Models;

namespace WebMyPham.Controllers
{
    public class CartController : Controller
    {
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
            {
                ViewBag.RelatedProducts = _context.Products
                    .Where(x => x.IsActive)
                    .OrderByDescending(x => x.Id)
                    .Take(4)
                    .ToList();

                return View(new List<CartItem>());
            }

            var cart = _context.CartItems
                .Where(c => c.UserEmail == userEmail)
                .ToList();

            ViewBag.RelatedProducts = _context.Products
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.Id)
                .Take(4)
                .ToList();

            return View(cart);
        }

        public IActionResult Add(int id)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
            {
                TempData["LoginMessage"] = "Vui lòng đăng nhập trước.";
                return RedirectToAction("Login", "Account");
            }

            var product = _context.Products.Find(id);

            if (product == null)
            {
                return NotFound();
            }

            var item = _context.CartItems
                .FirstOrDefault(x => x.ProductId == id && x.UserEmail == userEmail);

            if (item != null)
            {
                item.Quantity++;
                item.ProductName = product.Name;
                item.ImageUrl = product.ImageUrl;
                item.Price = product.Price;
                item.Brand = product.Brand;
                item.IsSelected = true;
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl,
                    Price = product.Price,
                    Brand = product.Brand,
                    Quantity = 1,
                    UserEmail = userEmail,
                    IsSelected = true
                });
            }

            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        public IActionResult AddQuantity(int id, int quantity)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
            {
                TempData["LoginMessage"] = "Vui lòng đăng nhập trước.";
                return RedirectToAction("Login", "Account");
            }

            if (quantity <= 0)
            {
                quantity = 1;
            }

            var product = _context.Products.Find(id);

            if (product == null)
            {
                return NotFound();
            }

            var item = _context.CartItems
                .FirstOrDefault(x => x.ProductId == id && x.UserEmail == userEmail);

            if (item != null)
            {
                item.Quantity += quantity;
                item.ProductName = product.Name;
                item.ImageUrl = product.ImageUrl;
                item.Price = product.Price;
                item.Brand = product.Brand;
                item.IsSelected = true;
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl,
                    Price = product.Price,
                    Brand = product.Brand,
                    Quantity = quantity,
                    UserEmail = userEmail,
                    IsSelected = true
                });
            }

            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        public IActionResult Increase(int id)
        {
            var item = _context.CartItems.Find(id);

            if (item != null)
            {
                item.Quantity++;
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        public IActionResult Decrease(int id)
        {
            var item = _context.CartItems.Find(id);

            if (item != null)
            {
                item.Quantity--;

                if (item.Quantity <= 0)
                {
                    _context.CartItems.Remove(item);
                }

                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        public IActionResult Remove(int id)
        {
            var item = _context.CartItems.Find(id);

            if (item != null)
            {
                _context.CartItems.Remove(item);
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ToggleSelect(int id)
        {
            var item = _context.CartItems.Find(id);

            if (item != null)
            {
                item.IsSelected = !item.IsSelected;
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult SelectAll()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var items = _context.CartItems
                .Where(x => x.UserEmail == userEmail)
                .ToList();

            bool allSelected = items.All(x => x.IsSelected);

            foreach (var item in items)
            {
                item.IsSelected = !allSelected;
            }

            _context.SaveChanges();

            return RedirectToAction("Index");
        }
    }
}