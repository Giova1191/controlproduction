using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;

namespace DashboardAdmin.Controllers
{
    public class OperatorsController : BaseController
    {
        private readonly IConfiguration _config;

        public OperatorsController(IConfiguration config)
        {
            _config = config;
            // Assicuriamoci che le colonne esistano al primo avvio
            EnsureDatabaseSchema();
        }

        private void EnsureDatabaseSchema()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string checkSql = @"
                        IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Operators') AND name = 'FirstName')
                        ALTER TABLE Operators ADD FirstName NVARCHAR(100), LastName NVARCHAR(100), Username NVARCHAR(50);";
                    using (SqlCommand cmd = new SqlCommand(checkSql, conn)) cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        public IActionResult Index()
        {
            var operators = new List<OperatorModel>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "SELECT Id, Name, BadgeCode, Role, Active, Username FROM Operators ORDER BY BadgeCode";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            operators.Add(new OperatorModel
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                BadgeCode = reader.GetString(2),
                                Role = reader.GetString(3),
                                Active = reader.GetBoolean(4),
                                Username = reader.IsDBNull(5) ? "" : reader.GetString(5)
                            });
                        }
                    }
                }
            }
            catch { }
            return View(operators);
        }

        [HttpGet]
        public IActionResult Create()
        {
            string nextBadge = "001";
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "SELECT MAX(TRY_CAST(BadgeCode AS INT)) FROM Operators";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                        {
                            int max = Convert.ToInt32(result);
                            nextBadge = (max + 1).ToString("D3");
                        }
                    }
                }
            }
            catch { }
            ViewBag.NextBadge = nextBadge;
            return View();
        }

        [HttpPost]
        public IActionResult Create(string FirstName, string LastName, string Username, string Role, string Password, bool Active)
        {
            try
            {
                string fullName = (FirstName + " " + LastName).Trim();
                
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    
                    string nextBadge = "001";
                    string getBadgeQuery = "SELECT MAX(TRY_CAST(BadgeCode AS INT)) FROM Operators";
                    using (SqlCommand bCmd = new SqlCommand(getBadgeQuery, conn))
                    {
                        var res = bCmd.ExecuteScalar();
                        if (res != DBNull.Value && res != null) nextBadge = (Convert.ToInt32(res) + 1).ToString("D3");
                    }

                    string query = @"INSERT INTO Operators (Name, FirstName, LastName, Username, BadgeCode, Role, Active, PasswordHash) 
                                   VALUES (@n, @fn, @ln, @u, @b, @r, @a, @p)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@n", fullName);
                        cmd.Parameters.AddWithValue("@fn", FirstName ?? "");
                        cmd.Parameters.AddWithValue("@ln", LastName ?? "");
                        cmd.Parameters.AddWithValue("@u", Username ?? "");
                        cmd.Parameters.AddWithValue("@b", nextBadge);
                        cmd.Parameters.AddWithValue("@r", Role ?? "Operator");
                        cmd.Parameters.AddWithValue("@a", Active);
                        cmd.Parameters.AddWithValue("@p", string.IsNullOrEmpty(Password) ? "0101" : Password);
                        cmd.ExecuteNonQuery();
                    }
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; return View(); }
        }

        public IActionResult Delete(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "DELETE FROM Operators WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
            return RedirectToAction("Index");
        }

        public IActionResult ResetPassword(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "UPDATE Operators SET PasswordHash = '0101' WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
            return RedirectToAction("Index");
        }
    }

    public class OperatorModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Username { get; set; }
        public string BadgeCode { get; set; }
        public string Role { get; set; }
        public bool Active { get; set; }
        public string Password { get; set; }
    }
}
