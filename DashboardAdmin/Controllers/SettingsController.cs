using Microsoft.AspNetCore.Mvc;

namespace DashboardAdmin.Controllers
{
    public class SettingsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
