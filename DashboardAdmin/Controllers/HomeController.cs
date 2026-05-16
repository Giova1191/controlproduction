using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;

namespace DashboardAdmin.Controllers
{
    public class HomeController : BaseController
    {
        private readonly IConfiguration _config;

        public HomeController(IConfiguration config)
        {
            _config = config;
        }

        public IActionResult Index()
        {
            var model = new DashboardViewModel();
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();

                    // 1. Carica TUTTE le postazioni reali configurate
                    string queryStations = "SELECT Id, Name, Department FROM Stations WHERE IsActive = 1 ORDER BY Name";
                    using (SqlCommand cmd = new SqlCommand(queryStations, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Stations.Add(new StationStatusViewModel {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Department = reader.IsDBNull(2) ? "" : reader.GetString(2)
                            });
                        }
                    }

                    // 2. Carica le sessioni attive e quelle chiuse nell'ultima ora
                    string querySessions = @"
                        SELECT OperatorName, Station, LoginTime, LastSignal, Status, IsFinished, Reason, PcName 
                        FROM Sessions 
                        WHERE IsFinished = 0 
                        OR (IsFinished = 1 AND LastSignal >= DATEADD(HOUR, -1, GETDATE()))";
                    
                    using (SqlCommand cmd = new SqlCommand(querySessions, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var s = new SessionViewModel
                            {
                                OperatorName = reader.GetString(0),
                                Station = reader.GetString(1),
                                LoginTime = reader.GetDateTime(2).ToString("HH:mm"),
                                LastSignal = reader.GetDateTime(3).ToString("HH:mm"),
                                Status = reader.GetString(4),
                                IsFinished = reader.GetBoolean(5),
                                Reason = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                PcName = reader.IsDBNull(7) ? "" : reader.GetString(7)
                            };

                            if (s.IsFinished) {
                                model.FinishedSessions.Add(s);
                            } else {
                                // Collega la sessione alla postazione corrispondente
                                var station = model.Stations.Find(x => x.Name == s.Station);
                                if (station != null) {
                                    station.ActiveSession = s;
                                } else {
                                    // Se la postazione non è in tabella (es. vecchia o non censita), la aggiungiamo al volo
                                    model.Stations.Add(new StationStatusViewModel { Name = s.Station, ActiveSession = s });
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return View(model);
        }
    }

    public class DashboardViewModel {
        public List<StationStatusViewModel> Stations { get; set; } = new List<StationStatusViewModel>();
        public List<SessionViewModel> FinishedSessions { get; set; } = new List<SessionViewModel>();
    }

    public class StationStatusViewModel {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Department { get; set; }
        public SessionViewModel ActiveSession { get; set; }
    }

    public class SessionViewModel
    {
        public string OperatorName { get; set; }
        public string Station { get; set; }
        public string LoginTime { get; set; }
        public string LastSignal { get; set; }
        public string Status { get; set; }
        public bool IsFinished { get; set; }
        public string Reason { get; set; }
        public string PcName { get; set; }
    }
}
