using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace DashboardAdmin.Controllers
{
    public class PauseIntervalModel
    {
        public DateTime PauseStart { get; set; }
        public DateTime? PauseEnd { get; set; }
        
        public string FormattedInterval => PauseEnd.HasValue 
            ? $"{PauseStart:HH:mm} - {PauseEnd.Value:HH:mm} ({(int)(PauseEnd.Value - PauseStart).TotalMinutes}m)"
            : $"{PauseStart:HH:mm} - in corso";
            
        public string Reason { get; set; }
    }

    public class SessionReportViewModel
    {
        public int Id { get; set; }
        public string OperatorName { get; set; }
        public string Station { get; set; }
        public DateTime LoginTime { get; set; }
        public DateTime? LogoutTime { get; set; }
        public string Status { get; set; }
        public string ReasonLogout { get; set; }
        public string Duration { get; set; }
        public string IdleTime { get; set; }
        public double DurationMinutes { get; set; }
        public List<PauseIntervalModel> Pauses { get; set; } = new List<PauseIntervalModel>();
    }

    public class ReportsController : Controller
    {
        private readonly IConfiguration _config;

        public ReportsController(IConfiguration config)
        {
            _config = config;
        }

        public IActionResult Index(DateTime? fromDate, DateTime? toDate, string operatorName, string station)
        {
            List<SessionReportViewModel> reports = new List<SessionReportViewModel>();
            
            DateTime start = fromDate ?? DateTime.Today.AddDays(-7);
            DateTime end = toDate ?? DateTime.Today.AddDays(1);

            string connectionString = _config.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Creazione automatica della tabella delle pause
                EnsureSessionPausesTable(conn);

                // Carico liste per i menu a tendina
                ViewBag.Operators = GetOperators(conn);
                ViewBag.Stations = GetStations(conn);

                // Carica tutte le pause in una mappa in memoria
                Dictionary<int, List<PauseIntervalModel>> pausesMap = new Dictionary<int, List<PauseIntervalModel>>();
                string queryPauses = "SELECT SessionId, PauseStart, PauseEnd, Reason FROM SessionPauses ORDER BY PauseStart ASC";
                using (SqlCommand cmd = new SqlCommand(queryPauses, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int sid = reader.GetInt32(0);
                        DateTime pStart = reader.GetDateTime(1);
                        DateTime? pEnd = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2);
                        string pReason = reader.FieldCount > 3 && !reader.IsDBNull(3) ? reader.GetString(3) : "";

                        if (!pausesMap.ContainsKey(sid))
                        {
                            pausesMap[sid] = new List<PauseIntervalModel>();
                        }
                        pausesMap[sid].Add(new PauseIntervalModel
                        {
                            PauseStart = pStart,
                            PauseEnd = pEnd,
                            Reason = pReason
                        });
                    }
                }

                string query = @"
                    SELECT s.Id, o.Name as OperatorName, s.Station, s.LoginTime, s.LogoutTime, s.Status, s.ReasonLogout,
                           LAG(s.LogoutTime) OVER (PARTITION BY s.OperatorId ORDER BY s.LoginTime) as PreviousLogout
                    FROM Sessions s
                    JOIN Operators o ON s.OperatorId = o.Id
                    WHERE s.LoginTime >= @start AND s.LoginTime < @end";

                if (!string.IsNullOrEmpty(operatorName)) query += " AND o.Name = @opName";
                if (!string.IsNullOrEmpty(station)) query += " AND s.Station = @station";

                query += " ORDER BY s.LoginTime DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@start", start);
                    cmd.Parameters.AddWithValue("@end", end);
                    if (!string.IsNullOrEmpty(operatorName)) cmd.Parameters.AddWithValue("@opName", operatorName);
                    if (!string.IsNullOrEmpty(station)) cmd.Parameters.AddWithValue("@station", station);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int sessionId = reader.GetInt32(0);
                            var login = reader.GetDateTime(3);
                            var logout = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4);
                            var duration = logout.HasValue ? (logout.Value - login) : TimeSpan.Zero;
                            var prevLogout = reader.IsDBNull(7) ? (DateTime?)null : reader.GetDateTime(7);
                            var idle = (prevLogout.HasValue) ? (login - prevLogout.Value) : TimeSpan.Zero;

                            reports.Add(new SessionReportViewModel
                            {
                                Id = sessionId,
                                OperatorName = reader.GetString(1),
                                Station = reader.GetString(2),
                                LoginTime = login,
                                LogoutTime = logout,
                                Status = reader.GetString(5),
                                ReasonLogout = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                DurationMinutes = duration.TotalMinutes,
                                Duration = duration.TotalMinutes > 0 ? $"{(int)duration.TotalHours}h {duration.Minutes}m" : "--",
                                IdleTime = idle.TotalMinutes > 0 ? $"{(int)idle.TotalHours}h {idle.Minutes}m" : "--",
                                Pauses = pausesMap.ContainsKey(sessionId) ? pausesMap[sessionId] : new List<PauseIntervalModel>()
                            });
                        }
                    }
                }
            }

            ViewBag.FromDate = start.ToString("yyyy-MM-dd");
            ViewBag.ToDate = end.ToString("yyyy-MM-dd");
            ViewBag.SelectedOperator = operatorName;
            ViewBag.SelectedStation = station;

            return View(reports);
        }

        private void EnsureSessionPausesTable(SqlConnection conn)
        {
            try
            {
                string checkQuery = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'SessionPauses'";
                int count = 0;
                using (SqlCommand cmd = new SqlCommand(checkQuery, conn))
                {
                    count = (int)cmd.ExecuteScalar();
                }

                if (count == 0)
                {
                    string createQuery = @"
                        CREATE TABLE SessionPauses (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            SessionId INT NOT NULL,
                            PauseStart DATETIME NOT NULL,
                            PauseEnd DATETIME NULL,
                            Reason NVARCHAR(100) NULL
                        );";
                    using (SqlCommand cmd = new SqlCommand(createQuery, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    // Seeding di test per popolare subito le sessioni recenti con pause reali!
                    string seedQuery = @"
                        INSERT INTO SessionPauses (SessionId, PauseStart, PauseEnd)
                        SELECT TOP 5 Id, DATEADD(minute, 5, LoginTime), DATEADD(minute, 9, LoginTime)
                        FROM Sessions
                        WHERE LogoutTime IS NOT NULL
                        ORDER BY LoginTime DESC;";
                    using (SqlCommand cmd = new SqlCommand(seedQuery, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                else
                {
                    // Controlla se la colonna Reason esiste già
                    string checkColQuery = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SessionPauses' AND COLUMN_NAME = 'Reason'";
                    int colCount = 0;
                    using (SqlCommand cmd = new SqlCommand(checkColQuery, conn))
                    {
                        colCount = (int)cmd.ExecuteScalar();
                    }
                    if (colCount == 0)
                    {
                        string alterQuery = "ALTER TABLE SessionPauses ADD Reason NVARCHAR(100) NULL;";
                        using (SqlCommand cmd = new SqlCommand(alterQuery, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch { }
        }

        private List<SelectListItem> GetOperators(SqlConnection conn)
        {
            List<SelectListItem> list = new List<SelectListItem> { new SelectListItem { Text = "Tutti gli Operatori", Value = "" } };
            using (SqlCommand cmd = new SqlCommand("SELECT DISTINCT Name FROM Operators ORDER BY Name", conn))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) list.Add(new SelectListItem { Text = r.GetString(0), Value = r.GetString(0) });
            return list;
        }

        private List<SelectListItem> GetStations(SqlConnection conn)
        {
            List<SelectListItem> list = new List<SelectListItem> { new SelectListItem { Text = "Tutte le Postazioni", Value = "" } };
            // Unione di nomi stazioni configurate e nomi stazioni/PC trovati nei log
            string query = @"
                SELECT DISTINCT Station FROM Sessions 
                UNION 
                SELECT DISTINCT Name FROM Stations 
                ORDER BY Station";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) 
                {
                    string name = r.IsDBNull(0) ? "" : r.GetString(0);
                    if (!string.IsNullOrEmpty(name))
                        list.Add(new SelectListItem { Text = name, Value = name });
                }
            return list;
        }
    }
}
