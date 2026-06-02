using Microsoft.AspNetCore.Mvc;

namespace WebMyPham.Controllers
{
    public class BlogController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}