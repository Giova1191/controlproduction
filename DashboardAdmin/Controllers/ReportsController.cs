using Microsoft.AspNetCore.Mvc;

namespace DashboardAdmin.Controllers
{
    public class ReportsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
