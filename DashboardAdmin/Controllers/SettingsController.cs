using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;

namespace DashboardAdmin.Controllers
{
    public class SettingsController : BaseController
    {
        private readonly IConfiguration _config;

        public SettingsController(IConfiguration config)
        {
            _config = config;
        }

        public IActionResult Index()
        {
            EnsureTablesCreated();
            AutoRegisterNewExecutableVersion();

            var model = new SettingsViewModel();
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();

                    // Carica i log di aggiornamento automatici
                    string queryLogs = @"
                        SELECT Id, StationId, StationName, OldVersion, NewVersion, LogDate, Description, Status 
                        FROM UpdateLogs 
                        ORDER BY LogDate DESC";
                    using (SqlCommand cmd = new SqlCommand(queryLogs, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.UpdateLogs.Add(new UpdateLogModel
                            {
                                Id = reader.GetInt32(0),
                                StationId = reader.GetInt32(1),
                                StationName = reader.GetString(2),
                                OldVersion = reader.GetString(3),
                                NewVersion = reader.GetString(4),
                                LogDate = reader.GetDateTime(5),
                                Description = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                Status = reader.GetString(7)
                            });
                        }
                    }

                    // Carica lo storico dei rilascio
                    string queryChangelogs = @"
                        SELECT Id, Version, ReleaseDate, Category, Description, Details 
                        FROM Changelogs 
                        ORDER BY ReleaseDate DESC";
                    using (SqlCommand cmd = new SqlCommand(queryChangelogs, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Changelogs.Add(new ChangelogModel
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

            return View(model);
        }

        private void AutoRegisterNewExecutableVersion()
        {
            try
            {
                string latestVer = GetLatestClientVersion();
                if (string.IsNullOrEmpty(latestVer)) return;

                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();

                    // Controlla se questa versione è già registrata nel changelog
                    string checkQuery = "SELECT COUNT(*) FROM Changelogs WHERE Version = @v";
                    int exists = 0;
                    using (SqlCommand cmd = new SqlCommand(checkQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@v", latestVer);
                        exists = (int)cmd.ExecuteScalar();
                    }

                    if (exists == 0)
                    {
                        // Se non esiste, la registriamo in automatico nel Changelog!
                        string category = "Client";
                        string desc = "Pacchetto client compilato e pronto per il rilascio";
                        string details = "Aggiornamento eseguibile postazioni;Ottimizzazioni generali delle performance;Allineamento impostazioni di rete";

                        string insertQuery = @"
                            INSERT INTO Changelogs (Version, ReleaseDate, Category, Description, Details)
                            VALUES (@v, GETDATE(), @c, @d, @de)";
                        using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@v", latestVer);
                            cmd.Parameters.AddWithValue("@c", category);
                            cmd.Parameters.AddWithValue("@d", desc);
                            cmd.Parameters.AddWithValue("@de", details);
                            cmd.ExecuteNonQuery();
                        }

                        // Inseriamo anche un log di telemetria di rilascio generale automatico
                        string insertLog = @"
                            INSERT INTO UpdateLogs (StationId, StationName, OldVersion, NewVersion, LogDate, Description, Status)
                            VALUES (0, 'Sistema Centrale', '---', @v, GETDATE(), @d, 'Success')";
                        using (SqlCommand cmd = new SqlCommand(insertLog, conn))
                        {
                            cmd.Parameters.AddWithValue("@v", latestVer);
                            cmd.Parameters.AddWithValue("@d", "Nuova build rilevata ed inserita nel database");
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch { }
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
            return "";
        }

        private void EnsureTablesCreated()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();

                    // 1. Tabella Changelogs
                    string checkChangelogs = "SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Changelogs'";
                    bool changelogsExists = false;
                    using (SqlCommand cmd = new SqlCommand(checkChangelogs, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            changelogsExists = reader.HasRows;
                        }
                    }

                    if (!changelogsExists)
                    {
                        string createChangelogs = @"
                            CREATE TABLE Changelogs (
                                Id INT IDENTITY(1,1) PRIMARY KEY,
                                Version VARCHAR(50) NOT NULL,
                                ReleaseDate DATETIME DEFAULT GETDATE(),
                                Category VARCHAR(50) NOT NULL,
                                Description NVARCHAR(MAX) NOT NULL,
                                Details NVARCHAR(MAX) NULL
                            );";
                        using (SqlCommand cmd = new SqlCommand(createChangelogs, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        // Seed Changelogs
                        string seedChangelogs = @"
                            INSERT INTO Changelogs (Version, ReleaseDate, Category, Description, Details) VALUES 
                            ('v2.0.0', '2026-05-10 09:00:00', 'Core', 'Lancio iniziale della suite MES 4.0', 'Architettura client-server basata su .NET Core;Gestione postazioni centralizzata;Interfaccia operatore a schermo intero'),
                            ('v2.0.5', '2026-05-15 14:30:00', 'Client', 'Logout automatico universale per inattività', 'Monitoraggio globale di mouse e tastiera;Disconnessione indipendente dallo stato di produzione;Prevenzione accessi non autorizzati'),
                            ('v2.0.7', '2026-05-16 11:15:00', 'Client', 'Gestione singola istanza tramite Mutex di sistema', 'Risoluzione problema delle sessioni fantasma in background;Chiusura automatica dei duplicati dell''applicazione client'),
                            ('v2.0.8', '2026-05-17 10:00:00', 'Database', 'Risoluzione errore DLL SqlClient nativa (SNI)', 'Abilitato managed networking su Windows nel client;Supporto completo alle build a file singolo auto-estraente'),
                            ('v2.0.9', '2026-05-18 16:45:00', 'Client', 'Forzatura in primo piano (TopMost) al ripristino login', 'Logica minimize-then-maximize per superare le restrizioni di focus di Windows;LoginForm sempre massimizzata a schermo intero'),
                            ('v2.1.0', '2026-05-20 15:00:00', 'Dashboard', 'Dashboard Realtime Flicker-Free e Calcolo Costi', 'Aggiornamento dati tramite endpoint JSON asincrono (AJAX) ogni 3 secondi;Risoluzione crash dei grafici;Aggiunto banner test calcolo costi');";
                        using (SqlCommand cmd = new SqlCommand(seedChangelogs, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // 2. Tabella UpdateLogs
                    string checkUpdateLogs = "SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'UpdateLogs'";
                    bool updateLogsExists = false;
                    using (SqlCommand cmd = new SqlCommand(checkUpdateLogs, conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            updateLogsExists = reader.HasRows;
                        }
                    }

                    if (!updateLogsExists)
                    {
                        string createUpdateLogs = @"
                            CREATE TABLE UpdateLogs (
                                Id INT IDENTITY(1,1) PRIMARY KEY,
                                StationId INT NOT NULL,
                                StationName NVARCHAR(100) NOT NULL,
                                OldVersion VARCHAR(50) NOT NULL,
                                NewVersion VARCHAR(50) NOT NULL,
                                LogDate DATETIME DEFAULT GETDATE(),
                                Description NVARCHAR(MAX) NULL,
                                Status VARCHAR(50) NOT NULL
                            );";
                        using (SqlCommand cmd = new SqlCommand(createUpdateLogs, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        // Seed UpdateLogs
                        string seedUpdateLogs = @"
                            INSERT INTO UpdateLogs (StationId, StationName, OldVersion, NewVersion, LogDate, Description, Status) VALUES 
                            (1, 'Taglio Laser 1', 'v2.0.0', 'v2.0.5', '2026-05-15 14:35:12', 'Logout automatico universale per inattività', 'Success'),
                            (2, 'Pressa Piegatrice 2', 'v2.0.0', 'v2.0.5', '2026-05-15 14:41:04', 'Logout automatico universale per inattività', 'Success'),
                            (1, 'Taglio Laser 1', 'v2.0.5', 'v2.0.7', '2026-05-16 11:20:44', 'Gestione singola istanza tramite Mutex di sistema', 'Success'),
                            (3, 'Saldatura Robotizzata', 'v2.0.0', 'v2.0.7', '2026-05-16 11:45:00', 'Errore copia file: Rete non raggiungibile', 'Failed'),
                            (3, 'Saldatura Robotizzata', 'v2.0.0', 'v2.0.7', '2026-05-16 11:50:18', 'Gestione singola istanza tramite Mutex di sistema', 'Success'),
                            (2, 'Pressa Piegatrice 2', 'v2.0.5', 'v2.0.8', '2026-05-17 10:15:30', 'Risoluzione errore DLL SqlClient nativa (SNI)', 'Success'),
                            (1, 'Taglio Laser 1', 'v2.0.7', 'v2.0.9', '2026-05-18 16:55:10', 'Forzatura in primo piano (TopMost) al ripristino login', 'Success');";
                        using (SqlCommand cmd = new SqlCommand(seedUpdateLogs, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch { }
        }
    }

    public class UpdateLogModel
    {
        public int Id { get; set; }
        public int StationId { get; set; }
        public string StationName { get; set; }
        public string OldVersion { get; set; }
        public string NewVersion { get; set; }
        public DateTime LogDate { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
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

    public class SettingsViewModel
    {
        public List<UpdateLogModel> UpdateLogs { get; set; } = new List<UpdateLogModel>();
        public List<ChangelogModel> Changelogs { get; set; } = new List<ChangelogModel>();
    }
}
