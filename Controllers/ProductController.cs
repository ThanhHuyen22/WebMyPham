using Microsoft.AspNetCore.Mvc;
using WebMyPham.Models;

namespace WebMyPham.Controllers
{
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;

        public ProductController(AppDbContext context)
        {
            _context = context;
        }

        // Danh sách sản phẩm
        public IActionResult Index(string? skinType, string? priceRange, string? brand, string? sort, int page = 1)
        {
            int pageSize = 6;

            var products = _context.Products.AsQueryable();

            if (!string.IsNullOrEmpty(skinType))
            {
                if (skinType == "Da dầu & Hỗn hợp")
                {
                    products = products.Where(p => p.SkinType == "Da dầu" || p.SkinType == "Da hỗn hợp");
                }
                else
                {
                    products = products.Where(p => p.SkinType == skinType);
                }
            }

            if (!string.IsNullOrEmpty(brand))
            {
                products = products.Where(p => p.Brand == brand);
            }

            if (priceRange == "under500")
            {
                products = products.Where(p => p.Price < 500000);
            }
            else if (priceRange == "500to1500")
            {
                products = products.Where(p => p.Price >= 500000 && p.Price <= 1500000);
            }
            else if (priceRange == "over1500")
            {
                products = products.Where(p => p.Price > 1500000);
            }

            products = sort switch
            {
                "price_asc" => products.OrderBy(p => p.Price),
                "price_desc" => products.OrderByDescending(p => p.Price),
                _ => products.OrderByDescending(p => p.Id)
            };

            int totalItems = products.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var result = products
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.SkinType = skinType;
            ViewBag.PriceRange = priceRange;
            ViewBag.Brand = brand;
            ViewBag.Sort = sort;
            ViewBag.TotalItems = totalItems;

            return View(result);
        }

        public IActionResult Detail(int id)
        {
            var product = _context.Products.Find(id);

            if (product == null)
            {
                return NotFound();
            }

            ViewBag.RelatedProducts = _context.Products
                .Where(p => p.Id != id)
                .Take(4)
                .ToList();

            return View(product);
        }

        [HttpPost]
        public IActionResult AddToCart(int id, string volume)
        {
            if (string.IsNullOrEmpty(volume))
            {
                TempData["Error"] = "Vui lòng chọn dung tích.";
                return RedirectToAction("Detail", new { id });
            }

            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
                return RedirectToAction("Login", "Account");

            var product = _context.Products.Find(id);

            if (product == null)
                return NotFound();

            var item = _context.CartItems.FirstOrDefault(x =>
                x.ProductId == id &&
                x.UserEmail == userEmail &&
                x.Volume == volume);

            if (item != null)
            {
                item.Quantity++;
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
                    Volume = volume,
                    IsSelected = true
                });
            }

            _context.SaveChanges();

            return RedirectToAction("Detail", new { id });
        }

        [HttpPost]
        public IActionResult BuyNow(int id, string volume)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            if (userEmail == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(volume))
            {
                return RedirectToAction("Detail", new { id = id });
            }

            var product = _context.Products.Find(id);

            if (product == null)
            {
                return NotFound();
            }

            var selectedItems = _context.CartItems.Where(x => x.UserEmail == userEmail).ToList();
            foreach (var selected in selectedItems)
            {
                selected.IsSelected = false;
            }

            _context.CartItems.Add(new CartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ImageUrl = product.ImageUrl,
                Price = product.Price,
                Brand = product.Brand,
                Quantity = 1,
                UserEmail = userEmail,
                Volume = volume,
                IsSelected = true
            });

            _context.SaveChanges();

            return RedirectToAction("Index", "Checkout");
        }
    }
}