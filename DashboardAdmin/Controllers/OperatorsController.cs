using Microsoft.AspNetCore.Mvc;

namespace DashboardAdmin.Controllers
{
    public class OperatorsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
