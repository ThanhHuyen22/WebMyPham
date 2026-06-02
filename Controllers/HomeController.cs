using Microsoft.AspNetCore.Mvc;
using WebMyPham.Models;
using System.Linq;

namespace WebMyPham.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var products = _context.Products
                .Where(p => p.IsActive == true)
                .OrderByDescending(p => p.Id)
                .Take(20)
                .ToList();

            return View(products);
        }
    }
}