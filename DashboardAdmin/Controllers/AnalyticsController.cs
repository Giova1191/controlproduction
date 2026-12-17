using Microsoft.AspNetCore.Mvc;

namespace DashboardAdmin.Controllers
{
    public class AnalyticsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
