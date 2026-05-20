using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;

namespace DashboardAdmin.Controllers
{
    public class StationsController : BaseController
    {
        private readonly IConfiguration _config;

        public StationsController(IConfiguration config)
        {
            _config = config;
        }

        public IActionResult Index()
        {
            var stations = new List<StationModel>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "SELECT Id, Name, Department, IsActive, AutoLogoutMinutes, LastActivity, PcName, Version FROM Stations ORDER BY Name";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            stations.Add(new StationModel
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Department = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                IsActive = reader.GetBoolean(3),
                                AutoLogoutMinutes = reader.GetInt32(4),
                                LastActivity = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5),
                                PcName = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                Version = reader.IsDBNull(7) ? "---" : reader.GetString(7)
                            });
                        }
                    }
                }
            }
            catch { }

            ViewData["LatestVersion"] = GetLatestClientVersion();
            return View(stations);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(StationModel model)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = @"INSERT INTO Stations (Name, Department, IsActive, AutoLogoutMinutes, PcName) 
                                   VALUES (@n, @d, @a, @t, @p)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@n", model.Name ?? "");
                        cmd.Parameters.AddWithValue("@d", model.Department ?? "");
                        cmd.Parameters.AddWithValue("@a", model.IsActive);
                        cmd.Parameters.AddWithValue("@t", model.AutoLogoutMinutes == 0 ? 480 : model.AutoLogoutMinutes);
                        cmd.Parameters.AddWithValue("@p", model.PcName ?? "");
                        cmd.ExecuteNonQuery();
                    }
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; return View(model); }
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            StationModel station = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "SELECT Id, Name, Department, IsActive, AutoLogoutMinutes, PcName FROM Stations WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                station = new StationModel
                                {
                                    Id = reader.GetInt32(0),
                                    Name = reader.GetString(1),
                                    Department = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    IsActive = reader.GetBoolean(3),
                                    AutoLogoutMinutes = reader.GetInt32(4),
                                    PcName = reader.IsDBNull(5) ? "" : reader.GetString(5)
                                };
                            }
                        }
                    }
                }
            }
            catch { }
            return View(station);
        }

        [HttpPost]
        public IActionResult Edit(StationModel model)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = @"UPDATE Stations SET Name=@n, Department=@d, IsActive=@a, AutoLogoutMinutes=@t, PcName=@p 
                                   WHERE Id=@id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@n", model.Name ?? "");
                        cmd.Parameters.AddWithValue("@d", model.Department ?? "");
                        cmd.Parameters.AddWithValue("@a", model.IsActive);
                        cmd.Parameters.AddWithValue("@t", model.AutoLogoutMinutes);
                        cmd.Parameters.AddWithValue("@p", model.PcName ?? "");
                        cmd.Parameters.AddWithValue("@id", model.Id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return RedirectToAction("Index");
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; return View(model); }
        }

        public IActionResult Delete(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "DELETE FROM Stations WHERE Id = @id";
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

        [HttpPost]
        public IActionResult ForceUpdate(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "UPDATE Stations SET UpdatePending = 1 WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpPost]
        public IActionResult ForceUpdateAll()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "UPDATE Stations SET UpdatePending = 1 WHERE IsActive = 1";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        private string GetLatestClientVersion()
        {
            try
            {
                string path = @"C:\MES_Update\ProductionClient.exe";
                if (System.IO.File.Exists(path))
                {
                    var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
                    string prodVer = info.ProductVersion;
                    if (!string.IsNullOrEmpty(prodVer))
                    {
                        if (prodVer.Contains("+"))
                        {
                            prodVer = prodVer.Split('+')[0];
                        }
                        prodVer = prodVer.Trim();
                        if (!prodVer.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                        {
                            prodVer = "v" + prodVer;
                        }
                        return prodVer;
                    }
                }
            }
            catch { }
            return "v2.0.0";
        }
    }

    public class StationModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Department { get; set; }
        public string PcName { get; set; }
        public bool IsActive { get; set; } = true;
        public int AutoLogoutMinutes { get; set; } = 480;
        public DateTime? LastActivity { get; set; }
        public string Version { get; set; }
    }
}
