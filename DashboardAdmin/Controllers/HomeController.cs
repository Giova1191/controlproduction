using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Linq;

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

                    // 1. Carica TUTTE le postazioni reali
                    string queryStations = "SELECT Id, Name, Department, PcName FROM Stations WHERE IsActive = 1 ORDER BY Name";
                    using (SqlCommand cmd = new SqlCommand(queryStations, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Stations.Add(new StationStatusViewModel {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Department = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                PcName = reader.IsDBNull(3) ? "" : reader.GetString(3)
                            });
                        }
                    }

                    // 2. Carica le sessioni di OGGI con JOIN su Operatori
                    string queryToday = @"
                        SELECT s.Id, o.Name, s.Station, s.LoginTime, s.Status, s.LogoutTime, s.PcName, 
                               (SELECT TOP 1 Reason FROM SessionPauses sp WHERE sp.SessionId = s.Id AND sp.PauseEnd IS NULL ORDER BY sp.PauseStart DESC) as ActiveReason
                        FROM Sessions s
                        JOIN Operators o ON s.OperatorId = o.Id
                        WHERE CAST(s.LoginTime AS DATE) = CAST(GETDATE() AS DATE)";
                    
                    using (SqlCommand cmd = new SqlCommand(queryToday, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var loginDate = reader.GetDateTime(3);
                            var logoutDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5);
                            
                            var s = new SessionViewModel
                            {
                                Id = reader.GetInt32(0),
                                OperatorName = reader.GetString(1),
                                Station = reader.GetString(2),
                                LoginTime = loginDate.ToString("HH:mm"),
                                Status = reader.GetString(4),
                                IsFinished = logoutDate.HasValue,
                                PcName = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                ActiveReason = reader.FieldCount > 7 && !reader.IsDBNull(7) ? reader.GetString(7) : "",
                                LoginTimeDate = loginDate,
                                LogoutTimeDate = logoutDate
                            };

                            if (!s.IsFinished) {
                                var station = model.Stations.Find(x => x.Name == s.Station);
                                if (station != null) station.ActiveSession = s;
                            }
                            model.AllTodaySessions.Add(s);
                        }
                    }

                    PrepareAnalytics(model);
                }
            }
            catch { }
            return View(model);
        }

        private void PrepareAnalytics(DashboardViewModel model)
        {
            model.HourlyLabels.Clear();
            model.HourlyData.Clear();
            for (int i = 7; i >= 0; i--)
            {
                var hourDate = DateTime.Now.AddHours(-i);
                model.HourlyLabels.Add($"{hourDate.Hour}:00");
                model.HourlyData.Add(model.AllTodaySessions.Count(x => x.LoginTimeDate.Hour == hourDate.Hour));
            }

            model.StatusDistribution = new List<int> {
                model.Stations.Count(x => x.ActiveSession != null && (x.ActiveSession.Status.Contains("Prod") || x.ActiveSession.Status.Contains("Lavorazione"))),
                model.Stations.Count(x => x.ActiveSession != null && (x.ActiveSession.Status.Contains("Pausa"))),
                model.Stations.Count(x => x.ActiveSession == null)
            };

            var opStats = model.AllTodaySessions
                .GroupBy(x => x.OperatorName)
                .Select(g => new { 
                    Name = g.Key, 
                    Minutes = g.Sum(s => {
                        var end = s.LogoutTimeDate ?? DateTime.Now;
                        return (end - s.LoginTimeDate).TotalMinutes;
                    })
                })
                .OrderByDescending(x => x.Minutes)
                .Take(5)
                .ToList();

            model.TopOperatorNames = opStats.Select(x => x.Name).ToList();
            model.TopOperatorValues = opStats.Select(x => (int)(x.Minutes / 60)).ToList();

            if (opStats.Any())
                model.AvgHoursPerOperator = Math.Round(opStats.Average(x => x.Minutes / 60.0), 1);
            else
                model.AvgHoursPerOperator = 0;
        }

        [HttpPost]
        public IActionResult ForceCloseSession(int id)
        {
            try {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"))) {
                    conn.Open();
                    string query = "UPDATE Sessions SET LogoutTime = GETDATE(), Status = 'Chiusura Forzata', ReasonLogout = 'Chiusura Forzata' WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn)) {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            } catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpPost]
        public IActionResult ForceCloseAll()
        {
            try {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"))) {
                    conn.Open();
                    string query = "UPDATE Sessions SET LogoutTime = GETDATE(), Status = 'Chiusura Forzata', ReasonLogout = 'Chiusura Forzata' WHERE LogoutTime IS NULL";
                    using (SqlCommand cmd = new SqlCommand(query, conn)) {
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true });
            } catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpGet]
        public IActionResult GetRealtimeData()
        {
            var model = new DashboardViewModel();
            try
            {
                using (SqlConnection conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
                {
                    conn.Open();

                    // 1. Carica TUTTE le postazioni reali
                    string queryStations = "SELECT Id, Name, Department, PcName FROM Stations WHERE IsActive = 1 ORDER BY Name";
                    using (SqlCommand cmd = new SqlCommand(queryStations, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.Stations.Add(new StationStatusViewModel {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Department = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                PcName = reader.IsDBNull(3) ? "" : reader.GetString(3)
                            });
                        }
                    }

                    // 2. Carica le sessioni di OGGI con JOIN su Operatori
                    string queryToday = @"
                        SELECT s.Id, o.Name, s.Station, s.LoginTime, s.Status, s.LogoutTime, s.PcName,
                               (SELECT TOP 1 Reason FROM SessionPauses sp WHERE sp.SessionId = s.Id AND sp.PauseEnd IS NULL ORDER BY sp.PauseStart DESC) as ActiveReason 
                        FROM Sessions s
                        JOIN Operators o ON s.OperatorId = o.Id
                        WHERE CAST(s.LoginTime AS DATE) = CAST(GETDATE() AS DATE)";
                    
                    using (SqlCommand cmd = new SqlCommand(queryToday, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var loginDate = reader.GetDateTime(3);
                            var logoutDate = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5);
                            
                            var s = new SessionViewModel
                            {
                                Id = reader.GetInt32(0),
                                OperatorName = reader.GetString(1),
                                Station = reader.GetString(2),
                                LoginTime = loginDate.ToString("HH:mm"),
                                Status = reader.GetString(4),
                                IsFinished = logoutDate.HasValue,
                                PcName = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                ActiveReason = reader.FieldCount > 7 && !reader.IsDBNull(7) ? reader.GetString(7) : "",
                                LoginTimeDate = loginDate,
                                LogoutTimeDate = logoutDate
                            };

                            if (!s.IsFinished) {
                                var station = model.Stations.Find(x => x.Name == s.Station);
                                if (station != null) station.ActiveSession = s;
                            }
                            model.AllTodaySessions.Add(s);
                        }
                    }

                    PrepareAnalytics(model);
                }
            }
            catch { }

            return Json(new {
                avgHoursPerOperator = model.AvgHoursPerOperator,
                statusDistribution = model.StatusDistribution,
                allTodaySessionsCount = model.AllTodaySessions.Count,
                stations = model.Stations.Select(st => new {
                    id = st.Id,
                    name = st.Name,
                    activeSession = st.ActiveSession != null ? new {
                        id = st.ActiveSession.Id,
                        operatorName = st.ActiveSession.OperatorName,
                        station = st.ActiveSession.Station,
                        loginTime = st.ActiveSession.LoginTime,
                        status = st.ActiveSession.Status,
                        activeReason = st.ActiveSession.ActiveReason,
                        pcName = st.ActiveSession.PcName
                    } : null
                }).ToList(),
                hourlyLabels = model.HourlyLabels,
                hourlyData = model.HourlyData,
                topOperatorNames = model.TopOperatorNames,
                topOperatorValues = model.TopOperatorValues
            });
        }
    }

    public class DashboardViewModel {
        public List<StationStatusViewModel> Stations { get; set; } = new List<StationStatusViewModel>();
        public List<SessionViewModel> FinishedSessions { get; set; } = new List<SessionViewModel>();
        public List<SessionViewModel> AllTodaySessions { get; set; } = new List<SessionViewModel>();
        public List<string> HourlyLabels { get; set; } = new List<string>();
        public List<int> HourlyData { get; set; } = new List<int>();
        public List<int> StatusDistribution { get; set; } = new List<int> { 0, 0, 0 };
        public List<string> TopOperatorNames { get; set; } = new List<string>();
        public List<int> TopOperatorValues { get; set; } = new List<int>();
        public double AvgHoursPerOperator { get; set; }
    }

    public class StationStatusViewModel {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Department { get; set; }
        public string PcName { get; set; }
        public SessionViewModel ActiveSession { get; set; }
    }

    public class SessionViewModel {
        public int Id { get; set; }
        public string OperatorName { get; set; }
        public string Station { get; set; }
        public string LoginTime { get; set; }
        public string Status { get; set; }
        public bool IsFinished { get; set; }
        public string PcName { get; set; }
        public string ActiveReason { get; set; }
        public DateTime LoginTimeDate { get; set; }
        public DateTime? LogoutTimeDate { get; set; }
    }
}
