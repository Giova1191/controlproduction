using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace DashboardAdmin.Controllers
{
    public class AccountController : Controller
    {
        private readonly IConfiguration _config;

        public AccountController(IConfiguration config)
        {
            _config = config;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            // Login Super-Admin statico richiesto (per il primo accesso)
            if (username == "admin" && password == "admin")
            {
                HttpContext.Session.SetString("UserRole", "Supervisor");
                HttpContext.Session.SetString("UserName", "Administrator");
                return RedirectToAction("Index", "Home");
            }

            // Altrimenti controlliamo sul DB per altri Supervisori
            try
            {
                string connString = _config.GetConnectionString("DefaultConnection");
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = "SELECT Name, Role FROM Operators WHERE (Name = @u OR BadgeCode = @u) AND PasswordHash = @p AND Role = 'Supervisor' AND Active = 1";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@u", username);
                        cmd.Parameters.AddWithValue("@p", password);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                HttpContext.Session.SetString("UserName", reader.GetString(0));
                                HttpContext.Session.SetString("UserRole", reader.GetString(1));
                                return RedirectToAction("Index", "Home");
                            }
                        }
                    }
                }
            }
            catch { }

            ViewBag.Error = "Credenziali non valide o permessi insufficienti.";
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
