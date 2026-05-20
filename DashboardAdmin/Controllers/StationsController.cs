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
            EnsureChangelogsTableCreated();

            var viewModel = new StationsViewModel();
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
                            viewModel.Stations.Add(new StationModel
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

                    // Carica tutti i log di aggiornamento dal database
                    string queryLogs = "SELECT Id, Version, ReleaseDate, Category, Description, Details FROM Changelogs ORDER BY ReleaseDate DESC";
                    using (SqlCommand cmd = new SqlCommand(queryLogs, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            viewModel.Changelogs.Add(new ChangelogModel
                            {
                                Id = reader.GetInt32(0),
                                Version = reader.GetString(1),
                                ReleaseDate = reader.GetDateTime(2),
                                Category = reader.GetString(3),
                                Description = reader.GetString(4),
                                Details = reader.IsDBNull(5) ? "" : reader.GetString(5)
                            });
                        }
                    }
                }
            }
            catch { }

            ViewData["LatestVersion"] = GetLatestClientVersion();
            return View(viewModel);
        }

        private void EnsureChangelogsTableCreated()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string checkQuery = "SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Changelogs'";
                    bool exists = false;
                    using (SqlCommand cmd = new SqlCommand(checkQuery, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            exists = reader.HasRows;
                        }
                    }

                    if (!exists)
                    {
                        string createQuery = @"
                            CREATE TABLE Changelogs (
                                Id INT IDENTITY(1,1) PRIMARY KEY,
                                Version VARCHAR(50) NOT NULL,
                                ReleaseDate DATETIME DEFAULT GETDATE(),
                                Category VARCHAR(50) NOT NULL,
                                Description NVARCHAR(MAX) NOT NULL,
                                Details NVARCHAR(MAX) NULL
                            );";
                        using (SqlCommand cmd = new SqlCommand(createQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        // Inseriamo dei log iniziali storici di prova per far vedere subito un andamento bellissimo!
                        string insertSeeds = @"
                            INSERT INTO Changelogs (Version, ReleaseDate, Category, Description, Details) VALUES 
                            ('v2.0.0', '2026-05-10 09:00:00', 'Core', 'Lancio iniziale della suite MES 4.0', 'Architettura client-server basata su .NET Core;Gestione postazioni centralizzata;Interfaccia operatore a schermo intero'),
                            ('v2.0.5', '2026-05-15 14:30:00', 'Client', 'Logout automatico universale per inattività', 'Monitoraggio globale di mouse e tastiera;Disconnessione indipendente dallo stato di produzione;Prevenzione accessi non autorizzati'),
                            ('v2.0.7', '2026-05-16 11:15:00', 'Client', 'Gestione singola istanza tramite Mutex di sistema', 'Risoluzione problema delle sessioni fantasma in background;Chiusura automatica dei duplicati dell''applicazione client'),
                            ('v2.0.8', '2026-05-17 10:00:00', 'Database', 'Risoluzione errore DLL SqlClient nativa (SNI)', 'Abilitato managed networking su Windows nel client;Supporto completo alle build a file singolo auto-estraente'),
                            ('v2.0.9', '2026-05-18 16:45:00', 'Client', 'Forzatura in primo piano (TopMost) al ripristino login', 'Logica minimize-then-maximize per superare le restrizioni di focus di Windows;LoginForm sempre massimizzata a schermo intero'),
                            ('v2.1.0', '2026-05-20 15:00:00', 'Dashboard', 'Dashboard Realtime Flicker-Free e Calcolo Costi', 'Aggiornamento dati tramite endpoint JSON asincrono (AJAX) ogni 3 secondi;Risoluzione crash dei grafici;Aggiunto banner test calcolo costi');";
                        using (SqlCommand cmd = new SqlCommand(insertSeeds, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch { }
        }

        [HttpPost]
        public IActionResult AddChangelog(string version, string category, string description, string details)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "INSERT INTO Changelogs (Version, Category, Description, Details) VALUES (@v, @c, @d, @de)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@v", version ?? "");
                        cmd.Parameters.AddWithValue("@c", category ?? "Client");
                        cmd.Parameters.AddWithValue("@d", description ?? "");
                        cmd.Parameters.AddWithValue("@de", details ?? "");
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult DeleteChangelog(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();
                    string query = "DELETE FROM Changelogs WHERE Id = @id";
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

    public class ChangelogModel
    {
        public int Id { get; set; }
        public string Version { get; set; }
        public DateTime ReleaseDate { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string Details { get; set; }
    }

    public class StationsViewModel
    {
        public List<StationModel> Stations { get; set; } = new List<StationModel>();
        public List<ChangelogModel> Changelogs { get; set; } = new List<ChangelogModel>();
    }
}
