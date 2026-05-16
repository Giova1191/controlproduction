using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace DashboardAdmin.Controllers
{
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
    }

    public class ReportsController : Controller
    {
        private string connectionString = "Server=LUIGISCUPOLA-VE;Database=operations;User Id=g.diluca;Password=Giovanni_25;TrustServerCertificate=True;";

        public IActionResult Index(DateTime? fromDate, DateTime? toDate, string operatorName, string station)
        {
            List<SessionReportViewModel> reports = new List<SessionReportViewModel>();
            
            DateTime start = fromDate ?? DateTime.Today.AddDays(-7);
            DateTime end = toDate ?? DateTime.Today.AddDays(1);

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Carico liste per i menu a tendina
                ViewBag.Operators = GetOperators(conn);
                ViewBag.Stations = GetStations(conn);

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
                            var login = reader.GetDateTime(3);
                            var logout = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4);
                            var duration = logout.HasValue ? (logout.Value - login) : TimeSpan.Zero;
                            var prevLogout = reader.IsDBNull(7) ? (DateTime?)null : reader.GetDateTime(7);
                            var idle = (prevLogout.HasValue) ? (login - prevLogout.Value) : TimeSpan.Zero;

                            reports.Add(new SessionReportViewModel
                            {
                                Id = reader.GetInt32(0),
                                OperatorName = reader.GetString(1),
                                Station = reader.GetString(2),
                                LoginTime = login,
                                LogoutTime = logout,
                                Status = reader.GetString(5),
                                ReasonLogout = reader.IsDBNull(6) ? "" : reader.GetString(6),
                                DurationMinutes = duration.TotalMinutes,
                                Duration = duration.TotalMinutes > 0 ? $"{(int)duration.TotalHours}h {duration.Minutes}m" : "--",
                                IdleTime = idle.TotalMinutes > 0 ? $"{(int)idle.TotalHours}h {idle.Minutes}m" : "--"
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
