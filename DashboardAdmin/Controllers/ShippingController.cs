using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace DashboardAdmin.Controllers
{
    public class ShippingController : Controller
    {
        private readonly IConfiguration _config;
        private string ConnectionString => _config.GetConnectionString("DefaultConnection") 
            ?? "Server=localhost;Database=operations_test;Integrated Security=True;TrustServerCertificate=True;";

        public ShippingController(IConfiguration config)
        {
            _config = config;
            EnsureDatabaseSchema();
        }

        private void EnsureDatabaseSchema()
        {
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'OrderLoadingScans')
                    BEGIN
                        CREATE TABLE OrderLoadingScans (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            ItemBarcode VARCHAR(100) NOT NULL UNIQUE,
                            IsLoaded BIT NOT NULL DEFAULT 1,
                            LoadedAt DATETIME NOT NULL DEFAULT GETDATE(),
                            DriverName VARCHAR(100) NOT NULL,
                            TourCode VARCHAR(50) NULL,
                            Notes NVARCHAR(500) NULL
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DispatchLoadingPlans')
                    BEGIN
                        CREATE TABLE DispatchLoadingPlans (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            TourCode VARCHAR(50) NOT NULL,
                            DeliveryDate DATE NOT NULL,
                            Customer VARCHAR(100) NOT NULL,
                            SequenceOrder INT NOT NULL DEFAULT 1,
                            IsApproved BIT NOT NULL DEFAULT 1,
                            ApprovedBy VARCHAR(100) NULL DEFAULT 'Ufficio',
                            Notes NVARCHAR(500) NULL,
                            OrderCode VARCHAR(100) NULL,
                            OriginalDeliveryDate DATE NULL,
                            OriginalTourCode VARCHAR(50) NULL,
                            UpdatedAt DATETIME NOT NULL DEFAULT GETDATE(),
                            IsArchived BIT NOT NULL DEFAULT 0
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'TourPickups')
                    BEGIN
                        CREATE TABLE TourPickups (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            TourCode VARCHAR(50) NOT NULL,
                            Customer VARCHAR(100) NOT NULL,
                            OrderCode VARCHAR(50) NULL,
                            Reason NVARCHAR(100) NOT NULL DEFAULT 'Reso / Riparazione',
                            Pieces INT NOT NULL DEFAULT 1,
                            ItemDescription NVARCHAR(255) NULL,
                            Barcode VARCHAR(100) NULL,
                            OfficeNotes NVARCHAR(500) NULL,
                            DriverNotes NVARCHAR(500) NULL,
                            IsCompleted BIT NOT NULL DEFAULT 0,
                            CompletedAt DATETIME NULL,
                            CreatedBy VARCHAR(100) DEFAULT 'Ufficio',
                            CompletedBy VARCHAR(100) NULL,
                            CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
                            DeliveryDate DATE NULL,
                            IsArchived BIT NOT NULL DEFAULT 0
                        );
                    END;

                    -- Aggiornamenti colonne esistenti
                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('TourPickups') AND name = 'DeliveryDate')
                    BEGIN
                        ALTER TABLE TourPickups ADD DeliveryDate DATE NULL;
                    END;
                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('TourPickups') AND name = 'IsArchived')
                    BEGIN
                        ALTER TABLE TourPickups ADD IsArchived BIT NOT NULL DEFAULT 0;
                    END;
                    UPDATE TourPickups SET DeliveryDate = CAST(CreatedAt AS DATE) WHERE DeliveryDate IS NULL;

                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('DispatchLoadingPlans') AND name = 'IsArchived')
                    BEGIN
                        ALTER TABLE DispatchLoadingPlans ADD IsArchived BIT NOT NULL DEFAULT 0;
                    END;
                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('DispatchLoadingPlans') AND name = 'IsPartial')
                    BEGIN
                        ALTER TABLE DispatchLoadingPlans ADD IsPartial BIT NOT NULL DEFAULT 0;
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DispatchPlanItems')
                    BEGIN
                        CREATE TABLE DispatchPlanItems (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            TourCode VARCHAR(50) NOT NULL,
                            OrderCode VARCHAR(100) NOT NULL,
                            ItemBarcode VARCHAR(100) NOT NULL,
                            IsIncluded BIT NOT NULL DEFAULT 1,
                            Notes NVARCHAR(255) NULL,
                            UpdatedAt DATETIME NOT NULL DEFAULT GETDATE(),
                            UpdatedBy VARCHAR(100) NULL DEFAULT 'Ufficio'
                        );
                        CREATE UNIQUE INDEX UX_DispatchPlanItems ON DispatchPlanItems(TourCode, OrderCode, ItemBarcode);
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DispatchPlanAccessories')
                    BEGIN
                        CREATE TABLE DispatchPlanAccessories (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            TourCode VARCHAR(50) NOT NULL,
                            Customer VARCHAR(100) NOT NULL,
                            OrderCode VARCHAR(100) NULL,
                            AccessoryCode VARCHAR(100) NOT NULL,
                            Description NVARCHAR(255) NOT NULL,
                            Quantity INT NOT NULL DEFAULT 1,
                            Unit VARCHAR(20) NOT NULL DEFAULT 'PZ',
                            IsIncluded BIT NOT NULL DEFAULT 1,
                            Notes NVARCHAR(255) NULL,
                            UpdatedAt DATETIME NOT NULL DEFAULT GETDATE(),
                            UpdatedBy VARCHAR(100) NULL DEFAULT 'Ufficio'
                        );
                        CREATE UNIQUE INDEX UX_DispatchPlanAccessories ON DispatchPlanAccessories(TourCode, Customer, OrderCode, AccessoryCode);
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'TourArchives')
                    BEGIN
                        CREATE TABLE TourArchives (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            TourCode VARCHAR(50) NOT NULL,
                            DeliveryDate DATE NOT NULL,
                            Status VARCHAR(50) NOT NULL DEFAULT 'Completato',
                            TotalCustomers INT NOT NULL DEFAULT 0,
                            TotalOrders INT NOT NULL DEFAULT 0,
                            TotalColli INT NOT NULL DEFAULT 0,
                            LoadedColli INT NOT NULL DEFAULT 0,
                            TotalPickups INT NOT NULL DEFAULT 0,
                            CompletedPickups INT NOT NULL DEFAULT 0,
                            DriverName VARCHAR(100) NULL,
                            Notes NVARCHAR(1000) NULL,
                            ArchivedAt DATETIME NOT NULL DEFAULT GETDATE(),
                            ArchivedBy VARCHAR(100) NULL DEFAULT 'Ufficio'
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DeliveredOrders')
                    BEGIN
                        CREATE TABLE DeliveredOrders (
                            OrderCode NVARCHAR(50) NOT NULL PRIMARY KEY,
                            Customer NVARCHAR(200) NULL,
                            TourCode NVARCHAR(50) NULL,
                            Consegnato VARCHAR(10) NOT NULL DEFAULT 'S',
                            DeliveredAt DATETIME NOT NULL DEFAULT GETDATE(),
                            DeliveredBy NVARCHAR(100) NULL,
                            Notes NVARCHAR(500) NULL
                        );
                    END;

                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('DispatchLoadingPlans') AND name = 'IsDelivered')
                    BEGIN
                        ALTER TABLE DispatchLoadingPlans ADD IsDelivered BIT NOT NULL DEFAULT 0;
                    END;
                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('DispatchLoadingPlans') AND name = 'DeliveredAt')
                    BEGIN
                        ALTER TABLE DispatchLoadingPlans ADD DeliveredAt DATETIME NULL;
                    END;
                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('DispatchLoadingPlans') AND name = 'DeliveredBy')
                    BEGIN
                        ALTER TABLE DispatchLoadingPlans ADD DeliveredBy NVARCHAR(100) NULL;
                    END;";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    try
                    {
                        // Assicura che la vista v_ClientOrderLines includa la colonna Consegnato
                        string checkViewSql = @"
                            IF EXISTS (SELECT * FROM sys.views WHERE name = 'v_ClientOrderLines') 
                               AND NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('v_ClientOrderLines') AND name = 'Consegnato')
                            BEGIN
                                EXEC('
                                    CREATE OR ALTER VIEW dbo.v_ClientOrderLines AS
                                    SELECT 
                                        s.num_ordine COLLATE DATABASE_DEFAULT AS OrderCode,
                                        1 AS OrderLine,
                                        s.codice_sscc COLLATE DATABASE_DEFAULT AS ItemBarcode,
                                        s.cod_cliente COLLATE DATABASE_DEFAULT AS CustomerCode,
                                        COALESCE(NULLIF(s.descri_cliente, ''''), NULLIF(s.alias_cliente, ''''), s.cod_cliente) COLLATE DATABASE_DEFAULT AS Customer,
                                        ISNULL(s.rif_riferimento_riga, '''') COLLATE DATABASE_DEFAULT AS Destination,
                                        ISNULL(NULLIF(LTRIM(RTRIM(s.cod_zona_scarico)), ''''), ''ALTRO'') COLLATE DATABASE_DEFAULT AS TourCode,
                                        ISNULL(s.cod_zona_scarico, '''') COLLATE DATABASE_DEFAULT AS City,
                                        s.codice_tipologia COLLATE DATABASE_DEFAULT AS ItemCode,
                                        s.descrizione COLLATE DATABASE_DEFAULT AS ItemDescription,
                                        ISNULL(NULLIF(s.descrizione_variante, ''''), ISNULL(s.descri_colore, '''')) COLLATE DATABASE_DEFAULT AS Dimensions,
                                        CAST(ISNULL(s.qta_origine, 1) AS INT) AS Pieces,
                                        ISNULL(s.descri_colore, '''') COLLATE DATABASE_DEFAULT AS Department,
                                        ISNULL(s.data_spedizione, GETDATE()) AS DeliveryDate,
                                        s.stato COLLATE DATABASE_DEFAULT AS Status,
                                        CASE WHEN d.Consegnato IS NOT NULL THEN d.Consegnato ELSE ''N'' END COLLATE DATABASE_DEFAULT AS Consegnato
                                    FROM operations_test.dbo.Shipping_sped s
                                    LEFT JOIN operations_test.dbo.DeliveredOrders d ON d.OrderCode = s.num_ordine COLLATE DATABASE_DEFAULT
                                    WHERE s.codice_sscc IS NOT NULL AND LTRIM(RTRIM(s.codice_sscc)) <> '' AND ISNULL(s.cod_cliente, '') NOT LIKE 'MAG%';
                                ');
                            END";
                        using (var cmdV = new SqlCommand(checkViewSql, conn))
                        {
                            cmdV.ExecuteNonQuery();
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("EnsureDatabaseSchema error: " + ex.Message);
            }
        }

        // ==========================================
        // 1. VISTA DESKTOP / UFFICIO (Controllo Carico, Spedizioni e Ritiri)
        // ==========================================
        [HttpGet]
        public IActionResult Index(string tourCode = null, string deliveryDate = null, string search = null, string filter = null, string loadDraft = null, string clearScreen = null)
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(role))
            {
                return RedirectToAction("Login", "Account");
            }

            if (!string.IsNullOrEmpty(tourCode))
            {
                tourCode = tourCode.Trim();
            }

            var model = new ShippingIndexViewModel();
            DateTime filterDate = DateTime.Today;
            if (!string.IsNullOrEmpty(deliveryDate) && deliveryDate != "ALL" && DateTime.TryParse(deliveryDate, out var parsedDate))
            {
                filterDate = parsedDate.Date;
            }
            model.SelectedDate = filterDate;

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    // 1. Tutte le Zone presenti a sistema
                    using (var cmdZones = new SqlCommand("SELECT DISTINCT TourCode FROM v_ClientOrderLines WHERE TourCode IS NOT NULL AND TourCode <> '' ORDER BY TourCode", conn))
                    using (var rZones = cmdZones.ExecuteReader())
                    {
                        while (rZones.Read())
                        {
                            var tc = rZones.GetString(0).Trim();
                            if (!model.AllZones.Contains(tc)) {
                                model.AllZones.Add(tc);
                            }
                        }
                    }

                    // 2. Lista date disponibili con colli da spedire
                    using (var cmdDates = new SqlCommand("SELECT DISTINCT TOP 10 CAST(DeliveryDate AS DATE) FROM v_ClientOrderLines WHERE DeliveryDate IS NOT NULL ORDER BY 1 DESC", conn))
                    using (var rDates = cmdDates.ExecuteReader())
                    {
                        while (rDates.Read())
                        {
                            model.AvailableDates.Add(rDates.GetDateTime(0));
                        }
                    }
                    if (!model.AvailableDates.Contains(filterDate))
                    {
                        model.AvailableDates.Insert(0, filterDate);
                    }

                    // 3. Giri disponibili (dalle zone native della data + giri preparati dall'ufficio in DispatchLoadingPlans non archiviati per questa data)
                    using (var cmd = new SqlCommand(@"
                        SELECT DISTINCT TourCode FROM v_ClientOrderLines WHERE TourCode IS NOT NULL AND TourCode <> '' AND CAST(DeliveryDate AS DATE) = @FilterDate
                        UNION 
                        SELECT DISTINCT TourCode FROM DispatchLoadingPlans 
                        WHERE TourCode IS NOT NULL AND TourCode <> '' 
                          AND (DeliveryDate = @FilterDate OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) = @FilterDate))
                          AND ISNULL(IsArchived, 0) = 0
                        ORDER BY TourCode", conn))
                    {
                        cmd.Parameters.AddWithValue("@FilterDate", filterDate);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                var tc = r.GetString(0).Trim();
                                if (!model.AvailableTours.Contains(tc))
                                {
                                    model.AvailableTours.Add(tc);
                                }
                            }
                        }
                    }

                    // Popoliamo ActiveDraftTours con i giri che hanno una bozza/piano per la data selezionata
                    using (var cmdActive = new SqlCommand(@"
                        SELECT DISTINCT TourCode FROM DispatchLoadingPlans 
                        WHERE TourCode IS NOT NULL AND TourCode <> '' 
                          AND (DeliveryDate = @FilterDate OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) = @FilterDate))
                          AND ISNULL(IsArchived, 0) = 0
                        ORDER BY TourCode", conn))
                    {
                        cmdActive.Parameters.AddWithValue("@FilterDate", filterDate);
                        using (var r = cmdActive.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                var tc = r.GetString(0).Trim();
                                if (!model.ActiveDraftTours.Contains(tc))
                                {
                                    model.ActiveDraftTours.Add(tc);
                                }
                            }
                        }
                    }

                    if (model.AvailableTours.Count == 0)
                    {
                        model.AvailableTours.AddRange(model.AllZones);
                    }

                    if (string.IsNullOrEmpty(tourCode) && model.AvailableTours.Count > 0)
                    {
                        tourCode = model.AvailableTours.FirstOrDefault(t => t.StartsWith("ZONA")) ?? model.AvailableTours[0];
                    }
                    else if (!string.IsNullOrEmpty(tourCode) && !model.AvailableTours.Contains(tourCode) && model.AvailableTours.Count > 0)
                    {
                        tourCode = model.AvailableTours.FirstOrDefault(t => t.StartsWith("ZONA")) ?? model.AvailableTours[0];
                    }
                    model.SelectedTour = tourCode ?? "";

                    // 4. Pulizia automatica: archivia vecchie bozze/piani dei giorni scorsi per avere ogni giorno lo schermo pulito
                    using (var cmdCleanOld = new SqlCommand(@"
                        UPDATE DispatchLoadingPlans 
                        SET IsArchived = 1 
                        WHERE (DeliveryDate < CAST(GETDATE() AS DATE) OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) < CAST(GETDATE() AS DATE)))
                          AND ISNULL(IsArchived, 0) = 0", conn))
                    {
                        cmdCleanOld.ExecuteNonQuery();
                    }

                    // Verifica se il giro è consegnato per la data selezionata
                    if (!string.IsNullOrEmpty(model.SelectedTour))
                    {
                        using (var cmdDeliv = new SqlCommand(@"
                            SELECT TOP 1 1 FROM DispatchLoadingPlans 
                            WHERE TourCode = @TourCode 
                              AND (DeliveryDate = @FilterDate OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) = @FilterDate))
                              AND IsDelivered = 1
                              AND ISNULL(IsArchived, 0) = 0", conn))
                        {
                            cmdDeliv.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                            cmdDeliv.Parameters.AddWithValue("@FilterDate", filterDate);
                            model.IsTourDelivered = cmdDeliv.ExecuteScalar() != null;
                        }
                    }

                    // 5. Verifica se per questo giro c'è una bozza salvata non ancora archiviata o consegnata PER QUESTA DATA
                    int draftCustCount = 0;
                    int draftOrderCount = 0;
                    int draftColliCount = 0;
                    DateTime? draftUpdated = null;

                    string sqlDraftCheck = @"
                        SELECT 
                            COUNT(DISTINCT dp.Customer) AS CustCount,
                            COUNT(DISTINCT dp.OrderCode) AS OrderCount,
                            COUNT(s.ItemBarcode) AS ColliCount,
                            MAX(dp.UpdatedAt) AS LastUpdated
                        FROM DispatchLoadingPlans dp
                        LEFT JOIN v_ClientOrderLines s 
                            ON dp.Customer = s.Customer 
                           AND dp.OrderCode = s.OrderCode
                           AND ISNULL(s.Consegnato, 'N') <> 'S'
                        WHERE dp.TourCode = @TourCode 
                          AND (dp.DeliveryDate = @FilterDate OR (dp.DeliveryDate IS NULL AND CAST(dp.UpdatedAt AS DATE) = @FilterDate))
                          AND ISNULL(dp.IsArchived, 0) = 0";

                    using (var cmdDraft = new SqlCommand(sqlDraftCheck, conn))
                    {
                        cmdDraft.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                        cmdDraft.Parameters.AddWithValue("@FilterDate", filterDate);
                        using (var rDraft = cmdDraft.ExecuteReader())
                        {
                            if (rDraft.Read())
                            {
                                draftCustCount = rDraft.IsDBNull(0) ? 0 : rDraft.GetInt32(0);
                                draftOrderCount = rDraft.IsDBNull(1) ? 0 : rDraft.GetInt32(1);
                                draftColliCount = rDraft.IsDBNull(2) ? 0 : rDraft.GetInt32(2);
                                draftUpdated = rDraft.IsDBNull(3) ? (DateTime?)null : rDraft.GetDateTime(3);
                            }
                        }
                    }

                    model.HasDraft = draftOrderCount > 0;
                    model.DraftCustomerCount = draftCustCount;
                    model.DraftOrderCount = draftOrderCount;
                    model.DraftColliCount = draftColliCount;
                    model.DraftUpdatedAt = draftUpdated;

                    // 6. Gestione Schermata Pulita vs Riprendi Bozza:
                    // Di default ogni giorno la schermata è sempre PULITA / VUOTA.
                    // Si popola SOLO se l'utente clicca 'Riprendi Bozza' (loadDraft == "1") o ha aggiunto ordini nella sessione corrente.
                    string draftSessionKey = $"TourDraftLoaded_{model.SelectedTour}_{filterDate:yyyyMMdd}";
                    bool isDraftLoaded = false;
                    if (clearScreen == "1")
                    {
                        HttpContext.Session.Remove(draftSessionKey);
                        HttpContext.Session.Remove($"TourDraftLoaded_{model.SelectedTour}");
                        isDraftLoaded = false;
                    }
                    else if (loadDraft == "1")
                    {
                        HttpContext.Session.SetString(draftSessionKey, "1");
                        isDraftLoaded = true;
                    }
                    else
                    {
                        isDraftLoaded = HttpContext.Session.GetString(draftSessionKey) == "1";
                    }

                    // Se il giro è consegnato per questa data, caricare sempre i dati automaticamente
                    model.IsDraftLoaded = (isDraftLoaded && model.HasDraft) || model.IsTourDelivered;

                    Console.WriteLine($"[DEBUG-INDEX] SelectedTour={model.SelectedTour}, HasDraft={model.HasDraft}, IsDraftLoaded={model.IsDraftLoaded}, IsTourDelivered={model.IsTourDelivered}, isDraftLoaded_local={isDraftLoaded}, draftOrderCount={draftOrderCount}");

                    var allItems = new List<ShipmentItemModel>();

                    if (model.IsDraftLoaded)
                    {
                        string query = @"
                            SELECT 
                                0 AS Id, @TourCode AS TourCode, s.DeliveryDate, s.OrderCode, s.Customer, s.Destination,
                                s.ItemBarcode, s.ItemCode, s.ItemDescription, s.Dimensions, s.Pieces, NULL AS WeightKg,
                                ISNULL(dp.Notes, '') AS Notes,
                                CASE WHEN l.ItemBarcode IS NOT NULL THEN 1 ELSE 0 END AS IsLoaded,
                                l.LoadedAt, l.DriverName,
                                ISNULL(dp.SequenceOrder, 999) AS SequenceOrder,
                                ISNULL(dp.IsApproved, 1) AS IsApproved,
                                s.TourCode AS OriginalTourCode,
                                s.DeliveryDate AS OriginalDeliveryDate,
                                ISNULL(dp.IsPartial, 0) AS IsPartial,
                                CASE 
                                    WHEN ISNULL(dp.IsPartial, 0) = 1 AND dpi.ItemBarcode IS NOT NULL THEN dpi.IsIncluded 
                                    WHEN ISNULL(dp.IsPartial, 0) = 1 AND dpi.ItemBarcode IS NULL THEN 0
                                    ELSE 1 
                                END AS IsIncludedInTour
                            FROM DispatchLoadingPlans dp
                            INNER JOIN v_ClientOrderLines s 
                                ON dp.Customer = s.Customer
                               AND dp.OrderCode = s.OrderCode
                            LEFT JOIN OrderLoadingScans l ON s.ItemBarcode = l.ItemBarcode
                            LEFT JOIN DispatchPlanItems dpi 
                                ON dpi.TourCode = dp.TourCode 
                               AND dpi.OrderCode = s.OrderCode 
                               AND dpi.ItemBarcode = s.ItemBarcode
                            WHERE dp.TourCode = @TourCode
                              AND (dp.DeliveryDate = @FilterDate OR (dp.DeliveryDate IS NULL AND CAST(dp.UpdatedAt AS DATE) = @FilterDate))
                              AND (ISNULL(s.Consegnato, 'N') <> 'S' OR ISNULL(dp.IsDelivered, 0) = 1)
                            ORDER BY ISNULL(dp.SequenceOrder, 999), s.Customer, s.OrderCode, s.ItemBarcode";

                        using (var cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                            cmd.Parameters.AddWithValue("@FilterDate", filterDate);
                            try
                            {
                                using (var r = cmd.ExecuteReader())
                                {
                                    while (r.Read())
                                    {
                                        try
                                        {
                                            allItems.Add(new ShipmentItemModel
                                            {
                                                Id = r.GetInt32(0),
                                                TourCode = r.GetString(1),
                                                DeliveryDate = r.GetDateTime(2),
                                                OrderCode = r.GetString(3),
                                                Customer = r.GetString(4),
                                                Destination = r.GetString(5),
                                                ItemBarcode = r.GetString(6),
                                                ItemCode = r.GetString(7),
                                                ItemDescription = r.GetString(8),
                                                Dimensions = r.IsDBNull(9) ? "" : r.GetString(9),
                                                Pieces = r.GetInt32(10),
                                                WeightKg = r.IsDBNull(11) ? (decimal?)null : r.GetDecimal(11),
                                                Notes = r.IsDBNull(12) ? "" : r.GetString(12),
                                                IsLoaded = Convert.ToBoolean(r[13]),
                                                LoadedAt = r.IsDBNull(14) ? (DateTime?)null : r.GetDateTime(14),
                                                DriverName = r.IsDBNull(15) ? "" : r.GetString(15),
                                                SequenceOrder = Convert.ToInt32(r[16]),
                                                IsApproved = Convert.ToBoolean(r[17]),
                                                OriginalTourCode = r.IsDBNull(18) ? "" : r.GetString(18),
                                                OriginalDeliveryDate = r.IsDBNull(19) ? (DateTime?)null : r.GetDateTime(19),
                                                IsPartial = Convert.ToBoolean(r[20]),
                                                IsIncludedInTour = Convert.ToBoolean(r[21])
                                            });
                                        }
                                        catch (Exception rowEx)
                                        {
                                            Console.WriteLine($"[DEBUG-INDEX] ROW ERROR: {rowEx.Message}");
                                        }
                                    }
                                }
                                Console.WriteLine($"[DEBUG-INDEX] allItems.Count={allItems.Count} after query");
                            }
                            catch (Exception queryEx)
                            {
                                Console.WriteLine($"[DEBUG-INDEX] QUERY ERROR: {queryEx.Message}");
                            }
                        }
                    }

                    // Carica tutti i ritiri registrati per questo giro e data (non archiviati)
                    using (var cmdPickups = new SqlCommand(@"
                        SELECT Id, TourCode, Customer, OrderCode, Reason, Pieces, ItemDescription, Barcode, OfficeNotes, DriverNotes, IsCompleted, CompletedAt, CreatedBy, CompletedBy, CreatedAt, ISNULL(DeliveryDate, CAST(CreatedAt AS DATE)) AS DeliveryDate 
                        FROM TourPickups 
                        WHERE TourCode = @TourCode 
                          AND (@FilterDate IS NULL OR CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @FilterDate)
                          AND ISNULL(IsArchived, 0) = 0
                        ORDER BY IsCompleted ASC, CreatedAt DESC", conn))
                    {
                        cmdPickups.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                        cmdPickups.Parameters.AddWithValue("@FilterDate", deliveryDate == "ALL" ? (object)DBNull.Value : filterDate);
                        using (var r = cmdPickups.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                model.Pickups.Add(new TourPickupModel
                                {
                                    Id = r.GetInt32(0),
                                    TourCode = r.GetString(1),
                                    Customer = r.GetString(2),
                                    OrderCode = r.IsDBNull(3) ? "" : r.GetString(3),
                                    Reason = r.GetString(4),
                                    Pieces = r.GetInt32(5),
                                    ItemDescription = r.IsDBNull(6) ? "" : r.GetString(6),
                                    Barcode = r.IsDBNull(7) ? "" : r.GetString(7),
                                    OfficeNotes = r.IsDBNull(8) ? "" : r.GetString(8),
                                    DriverNotes = r.IsDBNull(9) ? "" : r.GetString(9),
                                    IsCompleted = Convert.ToBoolean(r[10]),
                                    CompletedAt = r.IsDBNull(11) ? (DateTime?)null : r.GetDateTime(11),
                                    CreatedBy = r.IsDBNull(12) ? "Ufficio" : r.GetString(12),
                                    CompletedBy = r.IsDBNull(13) ? "" : r.GetString(13),
                                    CreatedAt = r.GetDateTime(14),
                                    DeliveryDate = r.GetDateTime(15)
                                });
                            }
                        }
                    }

                    // Carica gli accessori pianificati per questo giro
                    var tourAccessories = new List<(string Customer, AccessoryItemDto Dto)>();
                    using (var cmdAcc = new SqlCommand(@"
                        SELECT TourCode, Customer, OrderCode, AccessoryCode, Description, Quantity, Unit, IsIncluded, ISNULL(Notes, '')
                        FROM DispatchPlanAccessories
                        WHERE TourCode = @TourCode", conn))
                    {
                        cmdAcc.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                        using (var r = cmdAcc.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                tourAccessories.Add((
                                    r.GetString(1),
                                    new AccessoryItemDto
                                    {
                                        AccessoryCode = r.GetString(3),
                                        OrderCode = r.IsDBNull(2) ? "" : r.GetString(2),
                                        Description = r.GetString(4),
                                        Quantity = r.GetInt32(5),
                                        Unit = r.GetString(6),
                                        IsIncluded = Convert.ToBoolean(r[7]),
                                        Notes = r.GetString(8)
                                    }
                                ));
                            }
                        }
                    }

                    // Raggruppa per Ordine (OPR) del Cliente, assegnando la sequenza progressiva ordinata
                    var grouped = allItems
                        .GroupBy(i => new { i.Customer, i.OrderCode })
                        .Select(g => new CustomerGroupModel
                        {
                            Customer = g.Key.Customer,
                            Destination = g.First().Destination,
                            OrderCode = g.Key.OrderCode,
                            SequenceOrder = g.First().SequenceOrder,
                            IsApproved = g.First().IsApproved,
                            Notes = g.First().Notes,
                            IsPartial = g.Any(x => x.IsPartial),
                            OriginalTourCode = g.First().OriginalTourCode,
                            OriginalDeliveryDate = g.First().OriginalDeliveryDate,
                            CustomerPickups = model.Pickups.Where(p => p.Customer == g.Key.Customer).ToList(),
                            Accessories = tourAccessories.Where(x => x.Customer == g.Key.Customer && (string.IsNullOrEmpty(x.Dto.OrderCode) || x.Dto.OrderCode == g.Key.OrderCode)).Select(x => x.Dto).ToList(),
                            Items = g.ToList()
                        })
                        .OrderBy(c => c.SequenceOrder)
                        .ThenBy(c => c.Customer)
                        .ThenBy(c => c.OrderCode)
                        .ToList();

                    int nextSeq = 1;
                    foreach (var c in grouped)
                    {
                        if (c.SequenceOrder >= 999)
                        {
                            c.SequenceOrder = nextSeq;
                        }
                        nextSeq = Math.Max(nextSeq + 1, c.SequenceOrder + 1);
                    }

                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        var s = search.ToLower();
                        grouped = grouped.Where(c => c.Customer.ToLower().Contains(s) || c.Destination.ToLower().Contains(s) || c.OrderCode.ToLower().Contains(s)).ToList();
                    }

                    if (filter == "complete")
                    {
                        grouped = grouped.Where(c => c.IsComplete).ToList();
                    }
                    else if (filter == "partial")
                    {
                        grouped = grouped.Where(c => c.LoadedItems > 0 && !c.IsComplete).ToList();
                    }
                    else if (filter == "pending")
                    {
                        grouped = grouped.Where(c => c.LoadedItems == 0).ToList();
                    }

                    model.Customers = grouped;
                    model.TotalCustomers = grouped.Count;
                    model.CompletedCustomers = grouped.Count(c => c.IsComplete);
                    model.TotalOrderColli = allItems.Count;
                    model.TotalColli = allItems.Count(i => i.IsIncludedInTour);
                    model.LoadedColli = allItems.Count(i => i.IsIncludedInTour && i.IsLoaded);
                    model.RemainingColli = model.TotalColli - model.LoadedColli;
                    model.OverallPercent = model.TotalColli > 0 ? (model.LoadedColli * 100 / model.TotalColli) : 0;
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Errore nel caricamento spedizioni: " + ex.Message;
            }

            return View(model);
        }

        // ==========================================
        // 1B. SALVA SEQUENZA, ABILITAZIONE E NOTE DI CONSEGNA DALL'UFFICIO
        // ==========================================
        [HttpPost]
        public IActionResult SaveLoadingPlan([FromBody] SaveLoadingPlanRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.TourCode))
            {
                return Json(new { success = false, message = "Dati del piano non validi." });
            }

            DateTime date = DateTime.TryParse(req.DeliveryDate, out var d) ? d.Date : DateTime.Today;

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (var itm in req.Items)
                            {
                                string sql = @"
                                    UPDATE DispatchLoadingPlans 
                                    SET SequenceOrder = @SequenceOrder, IsApproved = @IsApproved, Notes = @Notes, UpdatedAt = GETDATE()
                                    WHERE TourCode = @TourCode AND Customer = @Customer
                                      AND (@OrderCode IS NULL OR @OrderCode = '' OR OrderCode = @OrderCode)
                                      AND (DeliveryDate = @Date OR DeliveryDate IS NULL)
                                      AND ISNULL(IsArchived, 0) = 0;

                                    IF @@ROWCOUNT = 0
                                    BEGIN
                                        INSERT INTO DispatchLoadingPlans (TourCode, DeliveryDate, Customer, OrderCode, SequenceOrder, IsApproved, Notes, UpdatedAt, IsArchived)
                                        VALUES (@TourCode, @Date, @Customer, @OrderCode, @SequenceOrder, @IsApproved, @Notes, GETDATE(), 0);
                                    END";

                                using (var cmd = new SqlCommand(sql, conn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@TourCode", req.TourCode);
                                    cmd.Parameters.AddWithValue("@Date", date);
                                    cmd.Parameters.AddWithValue("@Customer", itm.Customer);
                                    cmd.Parameters.AddWithValue("@OrderCode", (object)itm.OrderCode ?? DBNull.Value);
                                    cmd.Parameters.AddWithValue("@SequenceOrder", itm.SequenceOrder);
                                    cmd.Parameters.AddWithValue("@IsApproved", itm.IsApproved ? 1 : 0);
                                    cmd.Parameters.AddWithValue("@Notes", (object)itm.Notes ?? DBNull.Value);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                            tx.Commit();
                            HttpContext.Session.SetString($"TourDraftLoaded_{req.TourCode}_{date:yyyyMMdd}", "1");
                            HttpContext.Session.SetString($"TourDraftLoaded_{req.TourCode}", "1");
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
                return Json(new { success = true, message = "Piano di carico, sequenza e note salvati! L'autista riceverà le istruzioni aggiornate." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore salvataggio: " + ex.Message });
            }
        }

        // ==========================================
        // 1C. API PREPARA GIRO: CERCA ORDINI DISPONIBILI DA QUALSIASI DATA / ZONA
        // ==========================================
        [HttpGet]
        public IActionResult SearchAvailableOrders(string deliveryDate = null, string zone = null, string search = null, string currentTour = null)
        {
            var results = new List<AvailableOrderDto>();
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            s.OrderCode,
                            s.Customer,
                            MAX(s.Destination) as Destination,
                            MAX(s.City) as City,
                            MAX(s.TourCode) as OriginalTourCode,
                            CAST(MAX(s.DeliveryDate) AS DATE) as OriginalDeliveryDate,
                            COUNT(*) as ColliCount,
                            CASE WHEN EXISTS (
                                SELECT 1 FROM DispatchLoadingPlans dp 
                                WHERE dp.TourCode = @CurrentTour 
                                  AND dp.Customer = s.Customer 
                                  AND (dp.OrderCode IS NULL OR dp.OrderCode = '' OR dp.OrderCode = s.OrderCode)
                                  AND ISNULL(dp.IsArchived, 0) = 0
                            ) THEN 1 ELSE 0 END as IsAlreadyInTour
                        FROM v_ClientOrderLines s
                        WHERE (@Zone IS NULL OR @Zone = '' OR @Zone = 'ALL' OR s.TourCode = @Zone)
                          AND (@Date IS NULL OR CAST(s.DeliveryDate AS DATE) = @Date)
                          AND (@Search IS NULL OR @Search = '' OR s.Customer LIKE '%' + @Search + '%' OR s.OrderCode LIKE '%' + @Search + '%' OR s.Destination LIKE '%' + @Search + '%')
                          AND ISNULL(s.Consegnato, 'N') <> 'S'
                        GROUP BY s.OrderCode, s.Customer
                        ORDER BY IsAlreadyInTour DESC, OriginalDeliveryDate DESC, s.Customer";

                    DateTime? pDate = null;
                    if (!string.IsNullOrEmpty(deliveryDate) && deliveryDate != "ALL" && DateTime.TryParse(deliveryDate, out var d))
                    {
                        pDate = d.Date;
                    }

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CurrentTour", (object)currentTour ?? "");
                        cmd.Parameters.AddWithValue("@Zone", (object)zone ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Date", (object)pDate ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Search", (object)search ?? DBNull.Value);

                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                results.Add(new AvailableOrderDto
                                {
                                    OrderCode = r.GetString(0),
                                    Customer = r.GetString(1),
                                    Destination = r.IsDBNull(2) ? "" : r.GetString(2),
                                    City = r.IsDBNull(3) ? "" : r.GetString(3),
                                    OriginalTourCode = r.IsDBNull(4) ? "" : r.GetString(4),
                                    OriginalDeliveryDate = r.IsDBNull(5) ? DateTime.Today : r.GetDateTime(5),
                                    ColliCount = r.GetInt32(6),
                                    IsAlreadyInTour = r.GetInt32(7) == 1
                                });
                            }
                        }
                    }
                }
                return Json(new { success = true, orders = results });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==========================================
        // 1D. API PREPARA GIRO: ASSEGNA ORDINI CON NOTE AL GIRO
        // ==========================================
        [HttpPost]
        public IActionResult AssignOrdersToTour([FromBody] AssignOrdersRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TargetTourCode))
            {
                return Json(new { success = false, message = "Devi prima selezionare (o creare) un giro a sinistra!" });
            }
            if (req.Items == null || req.Items.Count == 0)
            {
                return Json(new { success = false, message = "Nessun ordine selezionato da aggiungere al giro." });
            }

            DateTime date = DateTime.TryParse(req.ExecutionDate, out var d) ? d.Date : DateTime.Today;

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            int currentMaxSeq = 0;
                            using (var cmdMax = new SqlCommand(@"
                                SELECT ISNULL(MAX(SequenceOrder), 0) 
                                FROM DispatchLoadingPlans 
                                WHERE TourCode = @TourCode 
                                  AND (DeliveryDate = @Date OR DeliveryDate IS NULL) 
                                  AND ISNULL(IsArchived, 0) = 0", conn, tx))
                            {
                                cmdMax.Parameters.AddWithValue("@TourCode", req.TargetTourCode);
                                cmdMax.Parameters.AddWithValue("@Date", date);
                                currentMaxSeq = Convert.ToInt32(cmdMax.ExecuteScalar());
                            }

                            foreach (var itm in req.Items)
                            {
                                int seq = itm.SequenceOrder;
                                if (seq <= 0)
                                {
                                    using (SqlCommand cmdCustSeq = new SqlCommand(@"
                                        SELECT TOP 1 SequenceOrder 
                                        FROM DispatchLoadingPlans 
                                        WHERE TourCode = @TourCode AND Customer = @Customer 
                                          AND (DeliveryDate = @Date OR DeliveryDate IS NULL) 
                                          AND ISNULL(IsArchived, 0) = 0", conn, tx))
                                    {
                                        cmdCustSeq.Parameters.AddWithValue("@TourCode", req.TargetTourCode);
                                        cmdCustSeq.Parameters.AddWithValue("@Customer", itm.Customer);
                                        cmdCustSeq.Parameters.AddWithValue("@Date", date);
                                        object custSeq = cmdCustSeq.ExecuteScalar();
                                        if (custSeq != null && custSeq != DBNull.Value)
                                        {
                                            seq = Convert.ToInt32(custSeq);
                                        }
                                        else
                                        {
                                            seq = ++currentMaxSeq;
                                        }
                                    }
                                }

                                string sql = @"
                                    MERGE INTO DispatchLoadingPlans AS target
                                    USING (SELECT @TourCode AS TourCode, @Customer AS Customer, @OrderCode AS OrderCode) AS source
                                    ON (target.TourCode = source.TourCode AND target.Customer = source.Customer AND ISNULL(target.OrderCode, '') = ISNULL(source.OrderCode, '')
                                        AND (target.DeliveryDate = @Date OR target.DeliveryDate IS NULL) AND ISNULL(target.IsArchived, 0) = 0)
                                    WHEN MATCHED THEN
                                        UPDATE SET SequenceOrder = @SequenceOrder, IsApproved = @IsApproved, Notes = COALESCE(NULLIF(@Notes, ''), target.Notes), UpdatedAt = GETDATE(), IsArchived = 0, DeliveryDate = @Date
                                    WHEN NOT MATCHED THEN
                                        INSERT (TourCode, Customer, OrderCode, DeliveryDate, OriginalDeliveryDate, OriginalTourCode, SequenceOrder, IsApproved, Notes, UpdatedAt, IsArchived)
                                        VALUES (@TourCode, @Customer, @OrderCode, @Date, @OrigDate, @OrigZone, @SequenceOrder, @IsApproved, @Notes, GETDATE(), 0);";

                                using (var cmd = new SqlCommand(sql, conn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@TourCode", req.TargetTourCode);
                                    cmd.Parameters.AddWithValue("@Customer", itm.Customer);
                                    cmd.Parameters.AddWithValue("@OrderCode", (object)itm.OrderCode ?? DBNull.Value);
                                    cmd.Parameters.AddWithValue("@Date", date);
                                    cmd.Parameters.AddWithValue("@OrigDate", DateTime.TryParse(itm.OriginalDeliveryDate, out var od) ? od.Date : (object)DBNull.Value);
                                    cmd.Parameters.AddWithValue("@OrigZone", (object)itm.OriginalTourCode ?? DBNull.Value);
                                    cmd.Parameters.AddWithValue("@SequenceOrder", seq);
                                    cmd.Parameters.AddWithValue("@IsApproved", itm.IsApproved ? 1 : 1);
                                    cmd.Parameters.AddWithValue("@Notes", (object)itm.Notes ?? DBNull.Value);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            // Crea / Aggiorna anche la Card in TourArchives con Stato 'In Corso'
                            int totalCust = req.Items.Select(x => x.Customer).Distinct().Count();
                            int totalOrders = req.Items.Select(x => x.OrderCode).Distinct().Count();
                            string sqlCard = @"
                                MERGE INTO TourArchives AS target
                                USING (SELECT @TourCode AS TourCode, @DeliveryDate AS DeliveryDate) AS source
                                ON (target.TourCode = source.TourCode AND target.DeliveryDate = source.DeliveryDate)
                                WHEN MATCHED THEN
                                    UPDATE SET Status = 'In Corso', TotalCustomers = @CustCount, TotalOrders = @OrderCount, ArchivedAt = GETDATE()
                                WHEN NOT MATCHED THEN
                                    INSERT (TourCode, DeliveryDate, Status, TotalCustomers, TotalOrders, TotalColli, LoadedColli, TotalPickups, CompletedPickups, DriverName, Notes, ArchivedAt, ArchivedBy)
                                    VALUES (@TourCode, @DeliveryDate, 'In Corso', @CustCount, @OrderCount, 0, 0, 0, 0, 'Da assegnare', 'Giro creato dall''ufficio dispatcher', GETDATE(), 'Ufficio');";
                            using (var cmdCard = new SqlCommand(sqlCard, conn, tx))
                            {
                                cmdCard.Parameters.AddWithValue("@TourCode", req.TargetTourCode);
                                cmdCard.Parameters.AddWithValue("@DeliveryDate", date);
                                cmdCard.Parameters.AddWithValue("@CustCount", totalCust);
                                cmdCard.Parameters.AddWithValue("@OrderCount", totalOrders);
                                cmdCard.ExecuteNonQuery();
                            }

                            tx.Commit();
                            HttpContext.Session.SetString($"TourDraftLoaded_{req.TargetTourCode}_{date:yyyyMMdd}", "1");
                            HttpContext.Session.SetString($"TourDraftLoaded_{req.TargetTourCode}", "1");
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
                return Json(new { success = true, message = $"Giro '{req.TargetTourCode}' registrato! {req.Items.Count} ordini assegnati e Card del Giro creata nell'Archivio." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore durante l'assegnazione: " + ex.Message });
            }
        }

        // ==========================================
        // 1E. API RIMUOVI ORDINE DAL GIRO
        // ==========================================
        [HttpPost]
        public IActionResult RemoveOrderFromTour(string tourCode, string customer, string orderCode = null, string deliveryDate = null)
        {
            if (string.IsNullOrWhiteSpace(tourCode) || string.IsNullOrWhiteSpace(customer))
            {
                return Json(new { success = false, message = "Parametri mancanti." });
            }
            DateTime dDate = DateTime.TryParse(deliveryDate, out var d) ? d.Date : DateTime.Today;
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = @"
                        DELETE FROM DispatchLoadingPlans 
                        WHERE TourCode = @TourCode AND Customer = @Customer
                          AND (@OrderCode IS NULL OR @OrderCode = '' OR OrderCode = @OrderCode)
                          AND (DeliveryDate = @DeliveryDate OR DeliveryDate IS NULL)
                          AND ISNULL(IsArchived, 0) = 0;

                        DELETE l FROM OrderLoadingScans l
                        INNER JOIN v_ClientOrderLines s ON l.ItemBarcode = s.ItemBarcode
                        WHERE l.TourCode = @TourCode AND s.Customer = @Customer
                          AND (@OrderCode IS NULL OR @OrderCode = '' OR s.OrderCode = @OrderCode);
                        ";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@TourCode", tourCode);
                        cmd.Parameters.AddWithValue("@Customer", customer);
                        cmd.Parameters.AddWithValue("@OrderCode", (object)orderCode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DeliveryDate", dDate);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = $"Ordine rimosso dal giro '{tourCode}'." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==========================================
        // 2. VISTA MOBILE AUTISTA (Consegne Barcode + Istruzioni Ritiri Ufficio)
        // ==========================================
        [HttpGet]
        public IActionResult Driver(string tourCode = null, string deliveryDate = null, string driverName = null)
        {
            if (string.IsNullOrEmpty(driverName))
            {
                driverName = HttpContext.Session.GetString("OperatorName") ?? User.Identity?.Name ?? "Autista 1";
            }

            DateTime filterDate = DateTime.Today;
            if (!string.IsNullOrEmpty(deliveryDate) && DateTime.TryParse(deliveryDate, out var parsedDate))
            {
                filterDate = parsedDate.Date;
            }

            ViewBag.DeliveryDate = filterDate.ToString("yyyy-MM-dd");
            ViewBag.DriverName = driverName;

            if (string.IsNullOrEmpty(tourCode))
            {
                // REDIRECT TO HOME se nessun giro è selezionato!
                return View("DriverHome");
            }

            ViewBag.TourCode = tourCode;

            var model = LoadTourProgress(tourCode, filterDate);
            ViewBag.IsTourDelivered = model.IsTourDelivered;
            return View(model);
        }



        // ==========================================
        // 2B. API VISTA MOBILE AUTISTA (Carica elenco giri attivi per oggi)
        // ==========================================
        [HttpGet]
        public IActionResult GetActiveToursForDriver(string deliveryDate)
        {
            DateTime filterDate = DateTime.Today;
            if (!string.IsNullOrEmpty(deliveryDate) && DateTime.TryParse(deliveryDate, out var parsedDate))
            {
                filterDate = parsedDate.Date;
            }

            var tours = new List<object>();
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    // Otteniamo i giri da v_ClientOrderLines (consegne normali) + DispatchLoadingPlans (piani confermati/extra)
                    var activeTours = new List<string>();
                    using (var cmdTours = new SqlCommand(@"
                        SELECT DISTINCT ISNULL(dp.TourCode, s.TourCode) AS TourCode 
                        FROM v_ClientOrderLines s
                        LEFT JOIN DispatchLoadingPlans dp 
                            ON dp.Customer = s.Customer 
                           AND dp.OrderCode = s.OrderCode 
                           AND (dp.DeliveryDate = @FilterDate OR (dp.DeliveryDate IS NULL AND CAST(s.DeliveryDate AS DATE) = @FilterDate))
                        WHERE CAST(s.DeliveryDate AS DATE) = @FilterDate
                        UNION
                        SELECT DISTINCT TourCode FROM DispatchLoadingPlans
                        WHERE (DeliveryDate = @FilterDate OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) = @FilterDate))
                        UNION
                        SELECT DISTINCT TourCode FROM TourArchives
                        WHERE DeliveryDate = @FilterDate
                        UNION
                        SELECT DISTINCT TourCode FROM TourPickups
                        WHERE TourCode IS NOT NULL AND TourCode <> ''
                          AND CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @FilterDate
                        ORDER BY TourCode", conn))
                    {
                        cmdTours.Parameters.AddWithValue("@FilterDate", filterDate);
                        using (var r = cmdTours.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                activeTours.Add(r.GetString(0));
                            }
                        }
                    }

                    foreach (var tc in activeTours)
                    {
                        var tourModel = LoadTourProgress(tc, filterDate);
                        // Filtra solo i giri che hanno effettivamente clienti da caricare (non vuoti) o ritiri assegnati
                        if (tourModel.Customers.Count > 0 || tourModel.PendingPickups > 0 || tourModel.CompletedPickups > 0)
                        {
                            tours.Add(new {
                                tourCode = tc,
                                totalCustomers = tourModel.Customers.Count,
                                totalColli = tourModel.TotalColli,
                                loadedColli = tourModel.LoadedColli,
                                percent = tourModel.OverallPercent,
                                isDelivered = tourModel.IsTourDelivered,
                                pendingPickups = tourModel.PendingPickups,
                                completedPickups = tourModel.CompletedPickups
                            });
                        }
                    }
                }
                return Json(tours);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==========================================
        // 3. API SCANSIONE BARCODE (Chiamata da Smartphone / Pistola)
        // ==========================================
        [HttpPost]
        public IActionResult ScanBarcode(string barcode, string driverName, string tourCode = null, string deliveryDate = null)
        {
            if (string.IsNullOrWhiteSpace(barcode))
            {
                return Json(new { success = false, message = "Codice a barre vuoto o non valido." });
            }

            barcode = barcode.Trim();
            if (string.IsNullOrEmpty(driverName))
            {
                driverName = HttpContext.Session.GetString("OperatorName") ?? User.Identity?.Name ?? "Autista";
            }

            DateTime filterDate = DateTime.Today;
            if (!string.IsNullOrEmpty(deliveryDate) && DateTime.TryParse(deliveryDate, out var parsedDate))
            {
                filterDate = parsedDate.Date;
            }

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    string cleanedBarcode = barcode.Trim();
                    if (cleanedBarcode.StartsWith("(00)")) cleanedBarcode = cleanedBarcode.Substring(4).Trim();
                    else if (cleanedBarcode.Length > 18 && cleanedBarcode.StartsWith("00")) cleanedBarcode = cleanedBarcode.Substring(2).Trim();

                    string findQuery = @"
                        SELECT TOP 1 
                            0 AS Id, @TourCode AS TourCode, s.OrderCode, s.Customer, s.Destination, s.ItemBarcode, s.ItemCode, s.ItemDescription, s.Dimensions, s.Pieces,
                            ISNULL(dp.SequenceOrder, 1) AS SequenceOrder,
                            ISNULL(dp.IsApproved, 1) AS IsApproved,
                            ISNULL(s.DeliveryDate, GETDATE()) AS DeliveryDate,
                            ISNULL(dp.Notes, '') AS Notes
                        FROM v_ClientOrderLines s
                        LEFT JOIN DispatchLoadingPlans dp 
                            ON dp.Customer = s.Customer 
                           AND dp.TourCode = @TourCode
                           AND dp.OrderCode = s.OrderCode
                           AND (dp.DeliveryDate = @FilterDate OR (dp.DeliveryDate IS NULL AND CAST(dp.UpdatedAt AS DATE) = @FilterDate))
                           AND ISNULL(dp.IsArchived, 0) = 0
                        WHERE (UPPER(s.ItemBarcode) = UPPER(@Barcode) OR UPPER(s.ItemBarcode) = UPPER(@CleanedBarcode))
                          AND (
                              EXISTS (SELECT 1 FROM DispatchLoadingPlans p WHERE p.TourCode = @TourCode AND (p.DeliveryDate = @FilterDate OR (p.DeliveryDate IS NULL AND CAST(p.UpdatedAt AS DATE) = @FilterDate)) AND p.Customer = s.Customer AND p.OrderCode = s.OrderCode AND ISNULL(p.IsArchived, 0) = 0)
                              OR (
                                  NOT EXISTS (SELECT 1 FROM DispatchLoadingPlans p WHERE p.TourCode = @TourCode AND (p.DeliveryDate = @FilterDate OR (p.DeliveryDate IS NULL AND CAST(p.UpdatedAt AS DATE) = @FilterDate)) AND ISNULL(p.IsArchived, 0) = 0) 
                                  AND s.TourCode = @TourCode AND CAST(s.DeliveryDate AS DATE) = @FilterDate
                              )
                          )";

                    ShipmentItemModel scannedItem = null;
                    using (var cmd = new SqlCommand(findQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Barcode", barcode);
                        cmd.Parameters.AddWithValue("@CleanedBarcode", cleanedBarcode);
                        cmd.Parameters.AddWithValue("@TourCode", tourCode ?? "ZONA 3");
                        cmd.Parameters.AddWithValue("@FilterDate", filterDate);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                scannedItem = new ShipmentItemModel
                                {
                                    Id = r.GetInt32(0),
                                    TourCode = r.IsDBNull(1) ? "" : r.GetString(1),
                                    OrderCode = r.IsDBNull(2) ? "" : r.GetString(2),
                                    Customer = r.IsDBNull(3) ? "" : r.GetString(3),
                                    Destination = r.IsDBNull(4) ? "" : r.GetString(4),
                                    ItemBarcode = r.IsDBNull(5) ? "" : r.GetString(5),
                                    ItemCode = r.IsDBNull(6) ? "" : r.GetString(6),
                                    ItemDescription = r.IsDBNull(7) ? "" : r.GetString(7),
                                    Dimensions = r.IsDBNull(8) ? "" : r.GetString(8),
                                    Pieces = r.IsDBNull(9) ? 1 : r.GetInt32(9),
                                    SequenceOrder = r.IsDBNull(10) ? 1 : Convert.ToInt32(r[10]),
                                    IsApproved = r.IsDBNull(11) || Convert.ToBoolean(r[11]),
                                    DeliveryDate = r.IsDBNull(12) ? DateTime.Today : r.GetDateTime(12),
                                    Notes = r.IsDBNull(13) ? "" : r.GetString(13)
                                };
                            }
                        }
                    }

                    if (scannedItem == null)
                    {
                        return Json(new { 
                            success = false, 
                            message = $"Codice '{barcode}' non trovato tra le consegne assegnate al giro '{tourCode}'." 
                        });
                    }

                    if (!scannedItem.IsApproved)
                    {
                        return Json(new {
                            success = false,
                            message = $"⛔ ATTENZIONE: Il collo appartiene a '{scannedItem.Customer}', ma l'Ufficio lo ha ESCLUSO dal piano di carico di questo giro!"
                        });
                    }

                    // Verifica se l'ordine ha la consegna parziale attiva e se questo collo specifico è stato escluso dall'ufficio
                    bool isExcludedByPartial = false;
                    using (var cmdExcl = new SqlCommand(@"
                        SELECT COUNT(*) 
                        FROM DispatchLoadingPlans dp
                        WHERE dp.TourCode = @TourCode 
                          AND dp.OrderCode = @OrderCode
                          AND dp.IsPartial = 1 
                          AND (
                              EXISTS (
                                  SELECT 1 FROM DispatchPlanItems dpi 
                                  WHERE dpi.TourCode = dp.TourCode 
                                    AND dpi.OrderCode = dp.OrderCode 
                                    AND dpi.ItemBarcode = @Barcode 
                                    AND dpi.IsIncluded = 0
                              )
                              OR (
                                  EXISTS (
                                      SELECT 1 FROM DispatchPlanItems dpi2 
                                      WHERE dpi2.TourCode = dp.TourCode 
                                        AND dpi2.OrderCode = dp.OrderCode
                                  )
                                  AND NOT EXISTS (
                                      SELECT 1 FROM DispatchPlanItems dpi3 
                                      WHERE dpi3.TourCode = dp.TourCode 
                                        AND dpi3.OrderCode = dp.OrderCode 
                                        AND dpi3.ItemBarcode = @Barcode
                                  )
                              )
                          )", conn))
                    {
                        cmdExcl.Parameters.AddWithValue("@TourCode", tourCode ?? "ZONA 3");
                        cmdExcl.Parameters.AddWithValue("@OrderCode", scannedItem.OrderCode);
                        cmdExcl.Parameters.AddWithValue("@Barcode", scannedItem.ItemBarcode);
                        isExcludedByPartial = Convert.ToInt32(cmdExcl.ExecuteScalar()) > 0;
                    }

                    if (isExcludedByPartial)
                    {
                        return Json(new {
                            success = false,
                            message = $"⛔ ATTENZIONE: Questo collo appartiene all'ordine '{scannedItem.OrderCode}', ma l'Ufficio ha disposto la CONSEGNA PARZIALE escludendo questo collo da questo giro!"
                        });
                    }

                    // Verifica se già caricato
                    bool alreadyLoaded = false;
                    DateTime? loadedAt = null;
                    string existingDriver = null;
                    using (var cmd = new SqlCommand("SELECT LoadedAt, DriverName FROM OrderLoadingScans WHERE ItemBarcode = @Barcode", conn))
                    {
                        cmd.Parameters.AddWithValue("@Barcode", scannedItem.ItemBarcode);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                alreadyLoaded = true;
                                loadedAt = r.IsDBNull(0) ? (DateTime?)null : r.GetDateTime(0);
                                existingDriver = r.IsDBNull(1) ? "" : r.GetString(1);
                            }
                        }
                    }

                    if (alreadyLoaded)
                    {
                        string timeStr = loadedAt?.ToString("HH:mm") ?? "sconosciuto";
                        return Json(new {
                            success = false,
                            message = $"⛔ ATTENZIONE: Questo collo è già stato sparato ed è a bordo! (Caricato da {existingDriver} alle {timeStr})"
                        });
                    }

                    string insertSql = @"
                        INSERT INTO OrderLoadingScans (ItemBarcode, IsLoaded, LoadedAt, DriverName, TourCode)
                        VALUES (@Barcode, 1, GETDATE(), @DriverName, @TourCode)";
                    using (var cmd = new SqlCommand(insertSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Barcode", scannedItem.ItemBarcode);
                        cmd.Parameters.AddWithValue("@DriverName", driverName);
                        cmd.Parameters.AddWithValue("@TourCode", tourCode);
                        cmd.ExecuteNonQuery();
                    }

                    // Recupera solo i colli del cliente appartenenti a QUESTO GIRO e agli OPR assegnati dall'ufficio
                    bool hasCustomPlan = false;
                    using (var cmdCheck = new SqlCommand("SELECT COUNT(*) FROM DispatchLoadingPlans WHERE TourCode = @TourCode", conn))
                    {
                        cmdCheck.Parameters.AddWithValue("@TourCode", tourCode ?? "ZONA 3");
                        hasCustomPlan = Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0;
                    }

                    string custQuery;
                    if (hasCustomPlan)
                    {
                        custQuery = @"
                            SELECT 
                                s.ItemBarcode, s.ItemCode, s.ItemDescription, s.Dimensions, s.Pieces,
                                CASE WHEN l.ItemBarcode IS NOT NULL THEN 1 ELSE 0 END as IsLoaded,
                                l.LoadedAt, l.DriverName
                            FROM DispatchLoadingPlans dp
                            INNER JOIN v_ClientOrderLines s 
                                ON dp.Customer = s.Customer
                               AND dp.OrderCode = s.OrderCode
                            LEFT JOIN OrderLoadingScans l ON s.ItemBarcode = l.ItemBarcode
                            LEFT JOIN DispatchPlanItems dpi 
                                ON dpi.TourCode = dp.TourCode 
                               AND dpi.OrderCode = s.OrderCode 
                               AND dpi.ItemBarcode = s.ItemBarcode
                            WHERE dp.TourCode = @TourCode
                              AND s.Customer = @Customer 
                              AND ISNULL(dp.IsApproved, 1) = 1
                              AND (ISNULL(dp.IsPartial, 0) = 0 OR ISNULL(dpi.IsIncluded, 1) = 1)
                            ORDER BY IsLoaded ASC, s.ItemBarcode ASC";
                    }
                    else
                    {
                        custQuery = @"
                            SELECT 
                                s.ItemBarcode, s.ItemCode, s.ItemDescription, s.Dimensions, s.Pieces,
                                CASE WHEN l.ItemBarcode IS NOT NULL THEN 1 ELSE 0 END as IsLoaded,
                                l.LoadedAt, l.DriverName
                            FROM v_ClientOrderLines s
                            LEFT JOIN OrderLoadingScans l ON s.ItemBarcode = l.ItemBarcode
                            LEFT JOIN DispatchLoadingPlans dp ON dp.TourCode = s.TourCode AND dp.Customer = s.Customer AND dp.OrderCode = s.OrderCode
                            LEFT JOIN DispatchPlanItems dpi 
                                ON dpi.TourCode = s.TourCode 
                               AND dpi.OrderCode = s.OrderCode 
                               AND dpi.ItemBarcode = s.ItemBarcode
                            WHERE s.TourCode = @TourCode
                              AND s.Customer = @Customer 
                              AND (@FilterDate IS NULL OR CAST(s.DeliveryDate AS DATE) = @FilterDate)
                              AND ISNULL(dp.IsApproved, 1) = 1
                              AND (ISNULL(dp.IsPartial, 0) = 0 OR ISNULL(dpi.IsIncluded, 1) = 1)
                            ORDER BY IsLoaded ASC, s.ItemBarcode ASC";
                    }

                    var customerItems = new List<ShipmentItemModel>();
                    using (var cmd = new SqlCommand(custQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TourCode", tourCode ?? "ZONA 3");
                        cmd.Parameters.AddWithValue("@Customer", scannedItem.Customer);
                        cmd.Parameters.AddWithValue("@FilterDate", filterDate);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                customerItems.Add(new ShipmentItemModel
                                {
                                    ItemBarcode = r.GetString(0),
                                    ItemCode = r.GetString(1),
                                    ItemDescription = r.GetString(2),
                                    Dimensions = r.IsDBNull(3) ? "" : r.GetString(3),
                                    Pieces = r.GetInt32(4),
                                    IsLoaded = Convert.ToBoolean(r[5]),
                                    LoadedAt = r.IsDBNull(6) ? (DateTime?)null : r.GetDateTime(6),
                                    DriverName = r.IsDBNull(7) ? "" : r.GetString(7)
                                });
                            }
                        }
                    }

                    int totalCust = customerItems.Count;
                    int loadedCust = customerItems.Count(x => x.IsLoaded);
                    int remainingCust = totalCust - loadedCust;
                    bool isCustomerComplete = (totalCust > 0 && remainingCust == 0);

                    bool isCustomerPartial = false;
                    using (var cmdPart = new SqlCommand(@"
                        SELECT TOP 1 ISNULL(IsPartial, 0) 
                        FROM DispatchLoadingPlans 
                        WHERE TourCode = @TourCode AND Customer = @Customer AND OrderCode = @OrderCode", conn))
                    {
                        cmdPart.Parameters.AddWithValue("@TourCode", tourCode ?? "ZONA 3");
                        cmdPart.Parameters.AddWithValue("@Customer", scannedItem.Customer);
                        cmdPart.Parameters.AddWithValue("@OrderCode", scannedItem.OrderCode);
                        var obj = cmdPart.ExecuteScalar();
                        if (obj != null && obj != DBNull.Value) isCustomerPartial = Convert.ToBoolean(obj);
                    }

                    int totalOrderColli = 0;
                    using (var cmdTot = new SqlCommand(@"
                        SELECT COUNT(*) FROM v_ClientOrderLines 
                        WHERE Customer = @Customer AND OrderCode = @OrderCode", conn))
                    {
                        cmdTot.Parameters.AddWithValue("@Customer", scannedItem.Customer);
                        cmdTot.Parameters.AddWithValue("@OrderCode", scannedItem.OrderCode);
                        totalOrderColli = Convert.ToInt32(cmdTot.ExecuteScalar());
                    }
                    if (totalOrderColli < totalCust) totalOrderColli = totalCust;

                    var missingItems = customerItems.Where(x => !x.IsLoaded).Select(x => new {
                        barcode = x.ItemBarcode,
                        code = x.ItemCode,
                        description = x.ItemDescription,
                        dimensions = x.Dimensions,
                        pieces = x.Pieces
                    }).ToList();

                    var loadedItems = customerItems.Where(x => x.IsLoaded).Select(x => new {
                        barcode = x.ItemBarcode,
                        code = x.ItemCode,
                        description = x.ItemDescription,
                        dimensions = x.Dimensions,
                        loadedAt = x.LoadedAt?.ToString("HH:mm:ss")
                    }).ToList();

                    var customerAccessories = new List<object>();
                    using (var cmdAcc = new SqlCommand(@"
                        SELECT AccessoryCode, OrderCode, Description, Quantity, Unit, IsIncluded, ISNULL(Notes, '')
                        FROM DispatchPlanAccessories
                        WHERE TourCode = @TourCode AND Customer = @Customer
                        ORDER BY IsIncluded DESC, AccessoryCode ASC", conn))
                    {
                        cmdAcc.Parameters.AddWithValue("@TourCode", tourCode ?? "ZONA 3");
                        cmdAcc.Parameters.AddWithValue("@Customer", scannedItem.Customer);
                        using (var r = cmdAcc.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                customerAccessories.Add(new {
                                    code = r.GetString(0),
                                    orderCode = r.IsDBNull(1) ? "" : r.GetString(1),
                                    description = r.GetString(2),
                                    quantity = r.GetInt32(3),
                                    unit = r.GetString(4),
                                    isIncluded = Convert.ToBoolean(r[5]),
                                    notes = r.GetString(6)
                                });
                            }
                        }
                    }

                    var tourModel = LoadTourProgress(tourCode, filterDate);

                    return Json(new {
                        success = true,
                        isDuplicate = alreadyLoaded,
                        sequenceOrder = scannedItem.SequenceOrder,
                        notes = scannedItem.Notes,
                        message = alreadyLoaded 
                            ? $"Collo '{barcode}' già registrato {(loadedAt.HasValue ? "alle " + loadedAt.Value.ToString("HH:mm:ss") : "")} da {existingDriver}." 
                            : $"Collo '{scannedItem.ItemDescription}' caricato (Sequenza #{scannedItem.SequenceOrder})!",
                        scannedItem = new {
                            barcode = scannedItem.ItemBarcode,
                            orderCode = scannedItem.OrderCode,
                            code = scannedItem.ItemCode,
                            description = scannedItem.ItemDescription,
                            dimensions = scannedItem.Dimensions,
                            sequenceOrder = scannedItem.SequenceOrder,
                            notes = scannedItem.Notes
                        },
                        customer = scannedItem.Customer,
                        destination = scannedItem.Destination,
                        customerProgress = new {
                            total = totalCust,
                            loaded = loadedCust,
                            remaining = remainingCust,
                            isComplete = isCustomerComplete,
                            percent = totalCust > 0 ? (loadedCust * 100 / totalCust) : 0,
                            missingItems = missingItems,
                            loadedItems = loadedItems,
                            sequenceOrder = scannedItem.SequenceOrder,
                            notes = scannedItem.Notes,
                            isPartial = isCustomerPartial,
                            totalOrderColli = totalOrderColli,
                            accessories = customerAccessories
                        },
                        tourProgress = new {
                            total = tourModel.TotalColli,
                            loaded = tourModel.LoadedColli,
                            remaining = tourModel.RemainingColli,
                            percent = tourModel.OverallPercent
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore durante la registrazione: " + ex.Message });
            }
        }

        // ==========================================
        // 4. GESTIONE RITIRI: PIANIFICAZIONE DALL'UFFICIO E CONFERMA AUTISTA
        // ==========================================
        
        // 4A. L'Ufficio pianifica un ritiro per l'autista
        [HttpPost]
        public IActionResult PlanPickup([FromBody] PlanPickupRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Customer) || string.IsNullOrWhiteSpace(req.TourCode))
            {
                return Json(new { success = false, message = "Specificare almeno il Cliente e il Giro per pianificare il ritiro." });
            }

            DateTime pDate = DateTime.Today;
            if (!string.IsNullOrEmpty(req.DeliveryDate) && DateTime.TryParse(req.DeliveryDate, out var d))
            {
                pDate = d.Date;
            }

            try
            {
                HttpContext.Session.SetString($"TourDraftLoaded_{req.TourCode}_{pDate:yyyyMMdd}", "1");
                HttpContext.Session.SetString($"TourDraftLoaded_{req.TourCode}", "1");
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = @"
                        INSERT INTO TourPickups (TourCode, Customer, OrderCode, Reason, Pieces, ItemDescription, Barcode, OfficeNotes, DriverNotes, IsCompleted, CreatedBy, CreatedAt, DeliveryDate, IsArchived)
                        VALUES (@TourCode, @Customer, @OrderCode, @Reason, @Pieces, @ItemDescription, @Barcode, @OfficeNotes, NULL, 0, 'Ufficio', GETDATE(), @DeliveryDate, 0);
                        SELECT SCOPE_IDENTITY();";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@TourCode", req.TourCode);
                        cmd.Parameters.AddWithValue("@Customer", req.Customer);
                        cmd.Parameters.AddWithValue("@OrderCode", (object)req.OrderCode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Reason", req.Reason ?? "Reso / Riparazione");
                        cmd.Parameters.AddWithValue("@Pieces", req.Pieces > 0 ? req.Pieces : 1);
                        cmd.Parameters.AddWithValue("@ItemDescription", (object)req.ItemDescription ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Barcode", (object)req.Barcode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@OfficeNotes", (object)req.OfficeNotes ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DeliveryDate", pDate);

                        var newId = Convert.ToInt32(cmd.ExecuteScalar());
                        var pickup = new TourPickupModel
                        {
                            Id = newId,
                            TourCode = req.TourCode,
                            Customer = req.Customer,
                            OrderCode = req.OrderCode,
                            Reason = req.Reason,
                            Pieces = req.Pieces,
                            ItemDescription = req.ItemDescription,
                            Barcode = req.Barcode,
                            OfficeNotes = req.OfficeNotes,
                            IsCompleted = false,
                            CreatedAt = DateTime.Now,
                            CreatedBy = "Ufficio",
                            DeliveryDate = pDate
                        };
                        return Json(new { success = true, message = $"Ritiro per '{req.Customer}' pianificato per il {pDate:dd/MM/yyyy} e inviato al device dell'autista!", pickup = pickup });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore durante la pianificazione del ritiro: " + ex.Message });
            }
        }

        // 4B. L'Autista conferma il ritiro eseguito dal device
        [HttpPost]
        public IActionResult ConfirmPickup(int id, string driverNotes = null, string barcode = null, string driverName = null)
        {
            if (string.IsNullOrEmpty(driverName))
            {
                driverName = HttpContext.Session.GetString("OperatorName") ?? User.Identity?.Name ?? "Autista";
            }

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = @"
                        UPDATE TourPickups 
                        SET IsCompleted = 1, 
                            CompletedAt = GETDATE(), 
                            CompletedBy = @DriverName, 
                            DriverNotes = COALESCE(NULLIF(@DriverNotes, ''), DriverNotes),
                            Barcode = COALESCE(NULLIF(@Barcode, ''), Barcode)
                        WHERE Id = @Id";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.Parameters.AddWithValue("@DriverName", driverName);
                        cmd.Parameters.AddWithValue("@DriverNotes", (object)driverNotes ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Barcode", (object)barcode ?? DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "Ritiro confermato e registrato a bordo furgone!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // 4C. Riapri / Annulla conferma ritiro
        [HttpPost]
        public IActionResult UndoPickup(int id)
        {
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("UPDATE TourPickups SET IsCompleted = 0, CompletedAt = NULL, CompletedBy = NULL WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "Ritiro riaperto (da completare)." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // 4D. Elimina un ritiro
        [HttpPost]
        public IActionResult DeletePickup(int id)
        {
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("DELETE FROM TourPickups WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "Ritiro eliminato." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // 4E. Autista registra un ritiro imprevisto / extra sul posto
        [HttpPost]
        public IActionResult AddPickup([FromBody] AddPickupRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Customer) || string.IsNullOrWhiteSpace(req.TourCode))
            {
                return Json(new { success = false, message = "Dati del ritiro incompleti (Cliente o Giro mancante)." });
            }

            string driver = !string.IsNullOrEmpty(req.DriverName)
                ? req.DriverName
                : (HttpContext.Session.GetString("OperatorName") ?? User.Identity?.Name ?? "Autista");

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = @"
                        INSERT INTO TourPickups (TourCode, Customer, OrderCode, Reason, Pieces, ItemDescription, Barcode, OfficeNotes, DriverNotes, IsCompleted, CompletedAt, CreatedBy, CompletedBy, CreatedAt)
                        VALUES (@TourCode, @Customer, @OrderCode, @Reason, @Pieces, @ItemDescription, @Barcode, 'Ritiro extra registrato dall''autista', @DriverNotes, 1, GETDATE(), 'Autista', @DriverName, GETDATE());
                        SELECT SCOPE_IDENTITY();";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@TourCode", req.TourCode);
                        cmd.Parameters.AddWithValue("@Customer", req.Customer);
                        cmd.Parameters.AddWithValue("@OrderCode", (object)req.OrderCode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Reason", req.Reason ?? "Reso / Ritiro");
                        cmd.Parameters.AddWithValue("@Pieces", req.Pieces > 0 ? req.Pieces : 1);
                        cmd.Parameters.AddWithValue("@ItemDescription", (object)req.ItemDescription ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Barcode", (object)req.Barcode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DriverNotes", (object)req.DriverNotes ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DriverName", driver);

                        var newId = Convert.ToInt32(cmd.ExecuteScalar());
                        var pickup = new TourPickupModel
                        {
                            Id = newId,
                            TourCode = req.TourCode,
                            Customer = req.Customer,
                            OrderCode = req.OrderCode,
                            Reason = req.Reason,
                            Pieces = req.Pieces,
                            ItemDescription = req.ItemDescription,
                            Barcode = req.Barcode,
                            DriverNotes = req.DriverNotes,
                            DriverName = driver,
                            IsCompleted = true,
                            CompletedAt = DateTime.Now,
                            CompletedBy = driver
                        };
                        return Json(new { success = true, message = $"Ritiro per '{req.Customer}' registrato a bordo!", pickup = pickup });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore: " + ex.Message });
            }
        }

        // 4F. Recupera elenco ritiri per un giro
        [HttpGet]
        public IActionResult GetPickups(string tourCode, string deliveryDate = null)
        {
            var list = new List<TourPickupModel>();
            DateTime? filterDate = null;
            if (!string.IsNullOrEmpty(deliveryDate) && DateTime.TryParse(deliveryDate, out var d))
            {
                filterDate = d.Date;
            }

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(@"
                        SELECT Id, TourCode, Customer, OrderCode, Reason, Pieces, ItemDescription, Barcode, OfficeNotes, DriverNotes, IsCompleted, CompletedAt, CreatedBy, CompletedBy, CreatedAt, ISNULL(DeliveryDate, CAST(CreatedAt AS DATE)) AS DeliveryDate 
                        FROM TourPickups 
                        WHERE TourCode = @TourCode 
                          AND (@FilterDate IS NULL OR CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @FilterDate)
                          AND ISNULL(IsArchived, 0) = 0
                        ORDER BY IsCompleted ASC, CreatedAt DESC", conn))
                    {
                        cmd.Parameters.AddWithValue("@TourCode", tourCode);
                        cmd.Parameters.AddWithValue("@FilterDate", (object)filterDate ?? DBNull.Value);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                list.Add(new TourPickupModel
                                {
                                    Id = r.GetInt32(0),
                                    TourCode = r.GetString(1),
                                    Customer = r.GetString(2),
                                    OrderCode = r.IsDBNull(3) ? "" : r.GetString(3),
                                    Reason = r.GetString(4),
                                    Pieces = r.GetInt32(5),
                                    ItemDescription = r.IsDBNull(6) ? "" : r.GetString(6),
                                    Barcode = r.IsDBNull(7) ? "" : r.GetString(7),
                                    OfficeNotes = r.IsDBNull(8) ? "" : r.GetString(8),
                                    DriverNotes = r.IsDBNull(9) ? "" : r.GetString(9),
                                    IsCompleted = Convert.ToBoolean(r[10]),
                                    CompletedAt = r.IsDBNull(11) ? (DateTime?)null : r.GetDateTime(11),
                                    CreatedBy = r.IsDBNull(12) ? "Ufficio" : r.GetString(12),
                                    CompletedBy = r.IsDBNull(13) ? "" : r.GetString(13),
                                    CreatedAt = r.GetDateTime(14),
                                    DeliveryDate = r.GetDateTime(15)
                                });
                            }
                        }
                    }
                }
                return Json(new { success = true, pickups = list });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==========================================
        // 5. ANNULLA E RESET SCANSIONI
        // ==========================================
        [HttpPost]
        public IActionResult UndoScan(string barcode, string tourCode = null)
        {
            if (string.IsNullOrWhiteSpace(barcode)) return Json(new { success = false, message = "Barcode non valido" });

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("DELETE FROM OrderLoadingScans WHERE UPPER(ItemBarcode) = UPPER(@Barcode)", conn))
                    {
                        cmd.Parameters.AddWithValue("@Barcode", barcode.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = $"Carico del collo '{barcode}' annullato." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public IActionResult ResetTour(string tourCode = null)
        {
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    string sql = @"
                        DELETE FROM OrderLoadingScans 
                        WHERE ItemBarcode IN (
                            SELECT s.ItemBarcode FROM v_ClientOrderLines s 
                            LEFT JOIN DispatchLoadingPlans dp ON dp.Customer = s.Customer AND dp.TourCode = @TourCode
                            WHERE (@TourCode IS NULL OR dp.TourCode = @TourCode OR s.TourCode = @TourCode)
                        )";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@TourCode", (object)tourCode ?? DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                return Json(new { success = true, message = "Carico del giro azzerato con successo per nuovi test." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==========================================
        // 6. HELPER CARICAMENTO AVANZAMENTO GIRO (Per Mobile Autista)
        // ==========================================
        private ShippingIndexViewModel LoadTourProgress(string tourCode, DateTime? deliveryDate = null)
        {
            var model = new ShippingIndexViewModel { SelectedTour = tourCode };
            DateTime filterDate = deliveryDate ?? DateTime.Today;
            model.SelectedDate = filterDate;

            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                // Check if tour is delivered for filterDate
                if (!string.IsNullOrEmpty(tourCode))
                {
                    using (var cmdDeliv = new SqlCommand(@"
                        DECLARE @DelivCount INT = 0;
                        DECLARE @UndelivCount INT = 0;

                        SELECT 
                            @DelivCount = SUM(CASE WHEN IsDelivered = 1 THEN 1 ELSE 0 END),
                            @UndelivCount = SUM(CASE WHEN ISNULL(IsDelivered, 0) = 0 THEN 1 ELSE 0 END)
                        FROM DispatchLoadingPlans 
                        WHERE TourCode = @TourCode 
                          AND (DeliveryDate = @FilterDate OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) = @FilterDate));
                          
                        IF @DelivCount > 0 AND @UndelivCount = 0
                            SELECT 1;
                        ELSE IF @DelivCount = 0 AND @UndelivCount = 0
                        BEGIN
                            DECLARE @Tot INT = 0;
                            DECLARE @Del INT = 0;
                            
                            SELECT @Tot = COUNT(DISTINCT s.OrderCode) 
                            FROM v_ClientOrderLines s 
                            WHERE s.TourCode = @TourCode AND CAST(s.DeliveryDate AS DATE) = @FilterDate;
                            
                            SELECT @Del = COUNT(DISTINCT s.OrderCode) 
                            FROM v_ClientOrderLines s 
                            INNER JOIN DeliveredOrders d ON d.OrderCode = s.OrderCode AND d.Consegnato = 'S'
                            WHERE s.TourCode = @TourCode AND CAST(s.DeliveryDate AS DATE) = @FilterDate;
                            
                            IF @Tot > 0 AND @Tot = @Del
                                SELECT 1;
                        END", conn))
                    {
                        cmdDeliv.Parameters.AddWithValue("@TourCode", tourCode);
                        cmdDeliv.Parameters.AddWithValue("@FilterDate", filterDate);
                        model.IsTourDelivered = cmdDeliv.ExecuteScalar() != null;
                    }
                }

                using (var cmdTours = new SqlCommand(@"
                    SELECT DISTINCT TourCode FROM v_ClientOrderLines WHERE TourCode IS NOT NULL AND TourCode <> '' AND CAST(DeliveryDate AS DATE) = @FilterDate
                    UNION 
                    SELECT DISTINCT TourCode FROM DispatchLoadingPlans 
                    WHERE TourCode IS NOT NULL AND TourCode <> '' 
                      AND (DeliveryDate = @FilterDate OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) = @FilterDate))
                    ORDER BY TourCode", conn))
                {
                    cmdTours.Parameters.AddWithValue("@FilterDate", filterDate);
                    using (var rTours = cmdTours.ExecuteReader())
                    {
                        while (rTours.Read())
                        {
                            model.AvailableTours.Add(rTours.GetString(0));
                        }
                    }
                }
                if ((string.IsNullOrEmpty(tourCode) || !model.AvailableTours.Contains(tourCode)) && model.AvailableTours.Count > 0)
                {
                    tourCode = model.AvailableTours.FirstOrDefault(t => t.StartsWith("ZONA")) ?? model.AvailableTours[0];
                }
                model.SelectedTour = tourCode;

                bool hasCustomPlan = false;
                using (var cmdCheck = new SqlCommand(@"
                    SELECT COUNT(*) FROM DispatchLoadingPlans 
                    WHERE TourCode = @TourCode 
                      AND (DeliveryDate = @FilterDate OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) = @FilterDate))", conn))
                {
                    cmdCheck.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                    cmdCheck.Parameters.AddWithValue("@FilterDate", filterDate);
                    hasCustomPlan = Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0;
                }

                string query;
                if (hasCustomPlan)
                {
                    query = @"
                        SELECT 
                            0 AS Id, @TourCode AS TourCode, ISNULL(s.DeliveryDate, GETDATE()) AS DeliveryDate, s.OrderCode, s.Customer, s.Destination,
                            s.ItemBarcode, s.ItemCode, s.ItemDescription, s.Dimensions, s.Pieces, NULL AS WeightKg,
                            ISNULL(dp.Notes, '') AS Notes,
                            CASE WHEN l.ItemBarcode IS NOT NULL THEN 1 ELSE 0 END AS IsLoaded,
                            l.LoadedAt, l.DriverName,
                            ISNULL(dp.SequenceOrder, 999) AS SequenceOrder,
                            ISNULL(dp.IsApproved, 1) AS IsApproved,
                            s.TourCode AS OriginalTourCode,
                            s.DeliveryDate AS OriginalDeliveryDate,
                            ISNULL(dp.IsPartial, 0) AS IsPartial,
                            CASE 
                                WHEN ISNULL(dp.IsPartial, 0) = 1 AND dpi.ItemBarcode IS NOT NULL THEN dpi.IsIncluded 
                                WHEN ISNULL(dp.IsPartial, 0) = 1 AND dpi.ItemBarcode IS NULL THEN 0
                                ELSE 1 
                            END AS IsIncludedInTour
                        FROM DispatchLoadingPlans dp
                        INNER JOIN v_ClientOrderLines s 
                            ON dp.Customer = s.Customer
                           AND dp.OrderCode = s.OrderCode
                        LEFT JOIN OrderLoadingScans l ON s.ItemBarcode = l.ItemBarcode
                        LEFT JOIN DispatchPlanItems dpi 
                            ON dpi.TourCode = dp.TourCode 
                           AND dpi.OrderCode = s.OrderCode 
                           AND dpi.ItemBarcode = s.ItemBarcode
                        WHERE dp.TourCode = @TourCode
                          AND (dp.DeliveryDate = @FilterDate OR (dp.DeliveryDate IS NULL AND CAST(dp.UpdatedAt AS DATE) = @FilterDate))
                          AND ISNULL(dp.IsApproved, 1) = 1
                          AND (ISNULL(s.Consegnato, 'N') <> 'S' OR ISNULL(dp.IsDelivered, 0) = 1)
                        ORDER BY ISNULL(dp.SequenceOrder, 999), s.Customer, s.ItemBarcode";
                }
                else
                {
                    query = @"
                        SELECT 
                            0 AS Id, s.TourCode, ISNULL(s.DeliveryDate, GETDATE()) AS DeliveryDate, s.OrderCode, s.Customer, s.Destination,
                            s.ItemBarcode, s.ItemCode, s.ItemDescription, s.Dimensions, s.Pieces, NULL AS WeightKg,
                            ISNULL(dp.Notes, '') AS Notes,
                            CASE WHEN l.ItemBarcode IS NOT NULL THEN 1 ELSE 0 END AS IsLoaded,
                            l.LoadedAt, l.DriverName,
                            ISNULL(dp.SequenceOrder, 999) AS SequenceOrder,
                            ISNULL(dp.IsApproved, 1) AS IsApproved,
                            s.TourCode AS OriginalTourCode,
                            s.DeliveryDate AS OriginalDeliveryDate,
                            ISNULL(dp.IsPartial, 0) AS IsPartial,
                            CASE 
                                WHEN ISNULL(dp.IsPartial, 0) = 1 AND dpi.ItemBarcode IS NOT NULL THEN dpi.IsIncluded 
                                WHEN ISNULL(dp.IsPartial, 0) = 1 AND dpi.ItemBarcode IS NULL THEN 0
                                ELSE 1 
                            END AS IsIncludedInTour
                        FROM v_ClientOrderLines s
                        LEFT JOIN OrderLoadingScans l ON s.ItemBarcode = l.ItemBarcode
                        LEFT JOIN DispatchLoadingPlans dp ON dp.TourCode = s.TourCode 
                                                          AND dp.Customer = s.Customer
                                                          AND dp.OrderCode = s.OrderCode
                                                          AND (dp.DeliveryDate = @FilterDate OR (dp.DeliveryDate IS NULL AND CAST(dp.UpdatedAt AS DATE) = @FilterDate))
                        LEFT JOIN DispatchPlanItems dpi 
                            ON dpi.TourCode = s.TourCode 
                           AND dpi.OrderCode = s.OrderCode 
                           AND dpi.ItemBarcode = s.ItemBarcode
                        WHERE s.TourCode = @TourCode
                          AND (@FilterDate IS NULL OR CAST(s.DeliveryDate AS DATE) = @FilterDate)
                          AND ISNULL(dp.IsApproved, 1) = 1
                          AND (ISNULL(s.Consegnato, 'N') <> 'S' OR ISNULL(dp.IsDelivered, 0) = 1)
                        ORDER BY ISNULL(dp.SequenceOrder, 999), s.Customer, s.ItemBarcode";
                }

                var list = new List<ShipmentItemModel>();
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                    cmd.Parameters.AddWithValue("@FilterDate", filterDate);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new ShipmentItemModel
                            {
                                Id = r.GetInt32(0),
                                TourCode = r.GetString(1),
                                DeliveryDate = r.GetDateTime(2),
                                OrderCode = r.GetString(3),
                                Customer = r.GetString(4),
                                Destination = r.GetString(5),
                                ItemBarcode = r.GetString(6),
                                ItemCode = r.GetString(7),
                                ItemDescription = r.GetString(8),
                                Dimensions = r.IsDBNull(9) ? "" : r.GetString(9),
                                Pieces = r.GetInt32(10),
                                WeightKg = r.IsDBNull(11) ? (decimal?)null : r.GetDecimal(11),
                                Notes = r.IsDBNull(12) ? "" : r.GetString(12),
                                IsLoaded = Convert.ToBoolean(r[13]),
                                LoadedAt = r.IsDBNull(14) ? (DateTime?)null : r.GetDateTime(14),
                                DriverName = r.IsDBNull(15) ? "" : r.GetString(15),
                                SequenceOrder = Convert.ToInt32(r[16]),
                                IsApproved = Convert.ToBoolean(r[17]),
                                OriginalTourCode = r.IsDBNull(18) ? "" : r.GetString(18),
                                OriginalDeliveryDate = r.IsDBNull(19) ? (DateTime?)null : r.GetDateTime(19),
                                IsPartial = Convert.ToBoolean(r[20]),
                                IsIncludedInTour = Convert.ToBoolean(r[21])
                            });
                        }
                    }
                }

                // Carica i Ritiri per il device dell'autista (solo data selezionata e non archiviati)
                using (var cmdPickups = new SqlCommand(@"
                        SELECT Id, TourCode, Customer, OrderCode, Reason, Pieces, ItemDescription, Barcode, OfficeNotes, DriverNotes, IsCompleted, CompletedAt, CreatedBy, CompletedBy, CreatedAt, ISNULL(DeliveryDate, CAST(CreatedAt AS DATE)) AS DeliveryDate 
                        FROM TourPickups 
                        WHERE TourCode = @TourCode 
                          AND CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @FilterDate
                        ORDER BY IsCompleted ASC, CreatedAt DESC", conn))
                    {
                        cmdPickups.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                        cmdPickups.Parameters.AddWithValue("@FilterDate", filterDate);
                        using (var r = cmdPickups.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                model.Pickups.Add(new TourPickupModel
                                {
                                    Id = r.GetInt32(0),
                                    TourCode = r.GetString(1),
                                    Customer = r.GetString(2),
                                    OrderCode = r.IsDBNull(3) ? "" : r.GetString(3),
                                    Reason = r.GetString(4),
                                    Pieces = r.GetInt32(5),
                                    ItemDescription = r.IsDBNull(6) ? "" : r.GetString(6),
                                    Barcode = r.IsDBNull(7) ? "" : r.GetString(7),
                                    OfficeNotes = r.IsDBNull(8) ? "" : r.GetString(8),
                                    DriverNotes = r.IsDBNull(9) ? "" : r.GetString(9),
                                    IsCompleted = Convert.ToBoolean(r[10]),
                                    CompletedAt = r.IsDBNull(11) ? (DateTime?)null : r.GetDateTime(11),
                                    CreatedBy = r.IsDBNull(12) ? "Ufficio" : r.GetString(12),
                                    CompletedBy = r.IsDBNull(13) ? "" : r.GetString(13),
                                    CreatedAt = r.GetDateTime(14),
                                    DeliveryDate = r.GetDateTime(15)
                                });
                            }
                        }
                    }

                var tourAccessories = new List<(string Customer, AccessoryItemDto Dto)>();
                using (var cmdAcc = new SqlCommand(@"
                    SELECT TourCode, Customer, OrderCode, AccessoryCode, Description, Quantity, Unit, IsIncluded, ISNULL(Notes, '')
                    FROM DispatchPlanAccessories
                    WHERE TourCode = @TourCode", conn))
                {
                    cmdAcc.Parameters.AddWithValue("@TourCode", model.SelectedTour);
                    using (var r = cmdAcc.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            tourAccessories.Add((
                                r.GetString(1),
                                new AccessoryItemDto
                                {
                                    AccessoryCode = r.GetString(3),
                                    OrderCode = r.IsDBNull(2) ? "" : r.GetString(2),
                                    Description = r.GetString(4),
                                    Quantity = r.GetInt32(5),
                                    Unit = r.GetString(6),
                                    IsIncluded = Convert.ToBoolean(r[7]),
                                    Notes = r.GetString(8)
                                }
                            ));
                        }
                    }
                }

                var grouped = list
                    .GroupBy(i => i.Customer)
                    .Select(g => new CustomerGroupModel
                    {
                        Customer = g.Key,
                        Destination = g.First().Destination,
                        OrderCode = string.Join(", ", g.Select(x => x.OrderCode).Distinct()),
                        SequenceOrder = g.First().SequenceOrder,
                        IsApproved = true,
                        Notes = g.First().Notes,
                        IsPartial = g.Any(x => x.IsPartial),
                        OriginalTourCode = g.First().OriginalTourCode,
                        OriginalDeliveryDate = g.First().OriginalDeliveryDate,
                        CustomerPickups = model.Pickups.Where(p => p.Customer == g.Key).ToList(),
                        Accessories = tourAccessories.Where(x => x.Customer == g.Key).Select(x => x.Dto).ToList(),
                        Items = g.ToList()
                    })
                    .OrderBy(c => c.SequenceOrder)
                    .ThenBy(c => c.Customer)
                    .ToList();

                int nextSeq = 1;
                foreach (var c in grouped)
                {
                    if (c.SequenceOrder >= 999)
                    {
                        c.SequenceOrder = nextSeq;
                    }
                    nextSeq = Math.Max(nextSeq + 1, c.SequenceOrder + 1);
                }
                model.Customers = grouped;

                model.TotalCustomers = model.Customers.Count;
                model.CompletedCustomers = model.Customers.Count(c => c.IsComplete);
                model.TotalOrderColli = list.Count;
                model.TotalColli = list.Count(i => i.IsIncludedInTour);
                model.LoadedColli = list.Count(i => i.IsIncludedInTour && i.IsLoaded);
                model.RemainingColli = model.TotalColli - model.LoadedColli;
                model.OverallPercent = model.TotalColli > 0 ? (model.LoadedColli * 100 / model.TotalColli) : 0;
            }
            return model;
        }

        // ==========================================
        // 6.5 STAMPA DISTINTA PERSONALIZZATA
        // ==========================================
        [HttpGet]
        public IActionResult PrintReport(string date, string zone, string status, bool includePickups, bool includeAccessories)
        {
            DateTime targetDate;
            if (string.IsNullOrEmpty(date) || date == "ALL") targetDate = DateTime.Today;
            else targetDate = DateTime.Parse(date);

            var model = new ShippingIndexViewModel { SelectedTour = zone, SelectedDate = targetDate };
            
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                // 1. Fetch Customers
                var allItems = new List<ShipmentItemModel>();
                string filterDate = targetDate.ToString("yyyy-MM-dd");
                string zoneFilter = (string.IsNullOrEmpty(zone) || zone == "ALL") ? "" : "AND TourCode = @TourCode";

                string dateFilter = (string.IsNullOrEmpty(date) || date == "ALL") ? "" : $"AND CAST(ISNULL(s.DeliveryDate, GETDATE()) AS DATE) = '{filterDate}'";

                string sql = $@"
                    SELECT s.OrderCode, s.Customer, s.Destination, ISNULL(dp.SequenceOrder, 999) as Sequence, 
                           s.ItemCode, s.ItemDescription, s.Pieces, ISNULL(s.DeliveryDate, GETDATE()) as DDate,
                           ISNULL(dp.TourCode, s.TourCode) as TourCode, 
                           CAST(CASE WHEN l.ItemBarcode IS NOT NULL THEN 1 ELSE 0 END AS BIT) as IsLoaded, 
                           CAST(CASE WHEN ISNULL(dp.IsDelivered, 0) = 1 OR ISNULL(s.Consegnato, 'N') = 'S' THEN 1 ELSE 0 END AS BIT) as IsDelivered,
                           ISNULL(dp.Notes, '') as Notes,
                           ISNULL(s.Dimensions, '') as Dimensions,
                           ISNULL(s.Misure, '') as Misure,
                           ISNULL(s.ItemBarcode, '') as ItemBarcode,
                           ISNULL(dp.IsPartial, 0) as IsPartial,
                           CAST(CASE 
                               WHEN ISNULL(dp.IsPartial, 0) = 1 AND dpi.ItemBarcode IS NOT NULL THEN dpi.IsIncluded 
                               WHEN ISNULL(dp.IsPartial, 0) = 1 AND dpi.ItemBarcode IS NULL THEN 0
                               ELSE 1 
                           END AS BIT) AS IsIncludedInTour
                    FROM v_ClientOrderLines s
                    LEFT JOIN OrderLoadingScans l ON s.ItemBarcode = l.ItemBarcode
                    LEFT JOIN DispatchLoadingPlans dp ON dp.Customer = s.Customer AND dp.OrderCode = s.OrderCode 
                        AND (dp.DeliveryDate = '{filterDate}' OR (dp.DeliveryDate IS NULL AND CAST(s.DeliveryDate AS DATE) = '{filterDate}'))
                    LEFT JOIN DispatchPlanItems dpi ON dpi.TourCode = ISNULL(dp.TourCode, s.TourCode) AND dpi.OrderCode = s.OrderCode AND dpi.ItemBarcode = s.ItemBarcode
                    WHERE 1=1 
                ";

                if (!string.IsNullOrEmpty(zone) && zone != "ALL")
                {
                    sql += " AND (dp.TourCode = @TourCode OR (dp.TourCode IS NULL AND s.TourCode = @TourCode)) ";
                }
                
                if (!string.IsNullOrEmpty(date) && date != "ALL")
                {
                    sql += $" AND ( (dp.TourCode IS NOT NULL AND (dp.DeliveryDate = '{filterDate}' OR CAST(s.DeliveryDate AS DATE) = '{filterDate}')) OR (dp.TourCode IS NULL AND CAST(ISNULL(s.DeliveryDate, GETDATE()) AS DATE) = '{filterDate}') ) ";
                }
                
                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (!string.IsNullOrEmpty(zone) && zone != "ALL")
                        cmd.Parameters.AddWithValue("@TourCode", zone);
                    
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            var item = new ShipmentItemModel
                            {
                                OrderCode = r.IsDBNull(0) ? "" : r.GetString(0),
                                Customer = r.IsDBNull(1) ? "" : r.GetString(1),
                                Destination = r.IsDBNull(2) ? "" : r.GetString(2),
                                SequenceOrder = r.IsDBNull(3) ? 999 : r.GetInt32(3),
                                ItemCode = r.IsDBNull(4) ? "" : r.GetString(4),
                                ItemDescription = r.IsDBNull(5) ? "" : r.GetString(5),
                                Pieces = r.IsDBNull(6) ? 0 : r.GetInt32(6),
                                DeliveryDate = r.IsDBNull(7) ? DateTime.MinValue : r.GetDateTime(7),
                                TourCode = r.IsDBNull(8) ? "" : r.GetString(8),
                                IsLoaded = r.GetBoolean(9),
                                IsApproved = r.GetBoolean(10), // Store IsDelivered here
                                Notes = r.IsDBNull(11) ? "" : r.GetString(11),
                                Dimensions = r.IsDBNull(12) ? "" : r.GetString(12),
                                Measures = r.IsDBNull(13) ? "" : r.GetString(13),
                                ItemBarcode = r.IsDBNull(14) ? "" : r.GetString(14),
                                IsPartial = !r.IsDBNull(15) && Convert.ToBoolean(r.GetValue(15)),
                                IsIncludedInTour = r.IsDBNull(16) || Convert.ToBoolean(r.GetValue(16))
                            };
                            
                            // Aggiunge solo gli articoli effettivamente inclusi nel giro
                            if (item.IsIncludedInTour)
                            {
                                allItems.Add(item);
                            }
                        }
                    }
                }

                // Group by Customer and Order
                var groupedList = allItems.GroupBy(x => new { x.OrderCode, x.Customer, x.TourCode })
                                      .Select(g => new CustomerGroupModel
                                      {
                                          OrderCode = g.Key.OrderCode,
                                          Customer = g.Key.Customer,
                                          OriginalTourCode = g.Key.TourCode,
                                          Notes = g.FirstOrDefault(x => !string.IsNullOrEmpty(x.Notes))?.Notes ?? "",
                                          Destination = g.FirstOrDefault(x => !string.IsNullOrEmpty(x.Destination))?.Destination ?? "",
                                          SequenceOrder = g.Min(x => x.SequenceOrder),
                                          IsPartial = g.Any(x => x.IsPartial),
                                          Items = g.ToList(),
                                          IsApproved = g.All(i => i.IsApproved) // True if all items are delivered
                                      }).ToList();

                if (status == "pending") groupedList = groupedList.Where(c => !c.IsApproved).ToList();
                else if (status == "completed") groupedList = groupedList.Where(c => c.IsApproved).ToList();

                // Ordina per sequenza fermata stabilita (1, 2, 3...), poi per Cliente e Ordine
                var sortedList = groupedList
                    .OrderBy(c => c.SequenceOrder >= 999 ? 999999 : c.SequenceOrder)
                    .ThenBy(c => c.Customer)
                    .ThenBy(c => c.OrderCode)
                    .ToList();

                int nextSeq = 1;
                foreach (var c in sortedList)
                {
                    if (c.SequenceOrder >= 999)
                    {
                        c.SequenceOrder = nextSeq;
                    }
                    nextSeq = Math.Max(nextSeq + 1, c.SequenceOrder + 1);
                }

                model.Customers = sortedList;

                // 2. Fetch Pickups
                if (includePickups)
                {
                    string sqlPickups = $@"
                        SELECT Id, TourCode, Customer, OrderCode, Reason, Pieces, ItemDescription, IsCompleted, ISNULL(OfficeNotes, '')
                        FROM TourPickups 
                        WHERE CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = '{filterDate}' {zoneFilter}
                        ORDER BY Id
                    ";
                    using (var cmdPickups = new SqlCommand(sqlPickups, conn))
                    {
                        if (!string.IsNullOrEmpty(zone) && zone != "ALL")
                            cmdPickups.Parameters.AddWithValue("@TourCode", zone);
                            
                        using (var r = cmdPickups.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                model.Pickups.Add(new TourPickupModel
                                {
                                    Id = r.GetInt32(0),
                                    TourCode = r.GetString(1),
                                    Customer = r.GetString(2),
                                    OrderCode = r.IsDBNull(3) ? "" : r.GetString(3),
                                    Reason = r.IsDBNull(4) ? "" : r.GetString(4),
                                    Pieces = r.IsDBNull(5) ? 0 : r.GetInt32(5),
                                    ItemDescription = r.IsDBNull(6) ? "" : r.GetString(6),
                                    IsCompleted = r.GetBoolean(7),
                                    OfficeNotes = r.IsDBNull(8) ? "" : r.GetString(8)
                                });
                            }
                        }
                    }
                    if (status == "pending") model.Pickups = model.Pickups.Where(p => !p.IsCompleted).ToList();
                    else if (status == "completed") model.Pickups = model.Pickups.Where(p => p.IsCompleted).ToList();

                    // Collega i ritiri ai relativi clienti del giro
                    foreach (var c in model.Customers)
                    {
                        c.CustomerPickups = model.Pickups.Where(p => p.Customer == c.Customer).ToList();
                    }
                }

                // 3. Fetch Accessories
                if (includeAccessories)
                {
                    var tourAccessories = new List<(string Customer, string OrderCode, AccessoryItemDto Dto)>();
                    string sqlAcc = @"
                        SELECT TourCode, Customer, OrderCode, AccessoryCode, Description, Quantity, Unit, IsIncluded, ISNULL(Notes, '')
                        FROM DispatchPlanAccessories
                        WHERE 1=1 " + ((string.IsNullOrEmpty(zone) || zone == "ALL") ? "" : "AND TourCode = @TourCode");

                    using (var cmdAcc = new SqlCommand(sqlAcc, conn))
                    {
                        if (!string.IsNullOrEmpty(zone) && zone != "ALL")
                            cmdAcc.Parameters.AddWithValue("@TourCode", zone);

                        using (var r = cmdAcc.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                tourAccessories.Add((
                                    r.GetString(1),
                                    r.IsDBNull(2) ? "" : r.GetString(2),
                                    new AccessoryItemDto
                                    {
                                        AccessoryCode = r.GetString(3),
                                        OrderCode = r.IsDBNull(2) ? "" : r.GetString(2),
                                        Description = r.GetString(4),
                                        Quantity = r.GetInt32(5),
                                        Unit = r.GetString(6),
                                        IsIncluded = Convert.ToBoolean(r[7]),
                                        Notes = r.GetString(8)
                                    }
                                ));
                            }
                        }
                    }

                    foreach (var c in model.Customers)
                    {
                        c.Accessories = tourAccessories
                            .Where(x => x.Customer == c.Customer && (string.IsNullOrEmpty(x.OrderCode) || x.OrderCode == c.OrderCode))
                            .Select(x => x.Dto)
                            .ToList();
                    }
                }

                // 4. Se è uno storico archiviato in TourArchives, recupera autista e note
                if (!string.IsNullOrEmpty(zone) && zone != "ALL")
                {
                    using (var cmdArch = new SqlCommand(@"
                        SELECT DriverName, Notes, Status 
                        FROM TourArchives 
                        WHERE TourCode = @TourCode AND DeliveryDate = @FilterDate", conn))
                    {
                        cmdArch.Parameters.AddWithValue("@TourCode", zone);
                        cmdArch.Parameters.AddWithValue("@FilterDate", targetDate.Date);
                        using (var rArch = cmdArch.ExecuteReader())
                        {
                            if (rArch.Read())
                            {
                                ViewBag.DriverName = rArch.IsDBNull(0) ? "" : rArch.GetString(0);
                                ViewBag.ArchiveNotes = rArch.IsDBNull(1) ? "" : rArch.GetString(1);
                                ViewBag.ArchiveStatus = rArch.IsDBNull(2) ? "" : rArch.GetString(2);
                            }
                        }
                    }
                }

                ViewBag.IncludeAccessories = includeAccessories;
                ViewBag.IncludePickups = includePickups;
                ViewBag.Status = status;
            }

            return View(model);
        }

        // ==========================================
        // 7. ARCHIVIO GIRI & CALENDARIO STORICO
        // ==========================================

        [HttpPost]
        public IActionResult ArchiveTour([FromBody] ArchiveTourRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TourCode))
            {
                return Json(new { success = false, message = "Specificare il giro da archiviare." });
            }

            DateTime date = DateTime.TryParse(req.DeliveryDate, out var d) ? d.Date : DateTime.Today;
            string archivedBy = HttpContext.Session.GetString("OperatorName") ?? User.Identity?.Name ?? "Ufficio";

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    // Calcola le statistiche attuali del giro per questa data
                    var tourModel = LoadTourProgress(req.TourCode, date);

                    int totalCust = tourModel.TotalCustomers;
                    int totalOrders = tourModel.Customers.Select(c => c.OrderCode).Distinct().Count();
                    int totalColli = tourModel.TotalColli;
                    int loadedColli = tourModel.LoadedColli;
                    int totalPickups = tourModel.TotalPickups;
                    int completedPickups = tourModel.CompletedPickups;

                    string driver = !string.IsNullOrEmpty(req.DriverName) 
                        ? req.DriverName 
                        : (tourModel.Customers.SelectMany(c => c.Items).FirstOrDefault(i => !string.IsNullOrEmpty(i.DriverName))?.DriverName ?? "Autista");

                    string status = (loadedColli == totalColli && totalColli > 0) ? "Confermato" : "Archiviato";

                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. Inserisci o aggiorna la card in TourArchives
                            string sqlArchive = @"
                                MERGE INTO TourArchives AS target
                                USING (SELECT @TourCode AS TourCode, @DeliveryDate AS DeliveryDate) AS source
                                ON (target.TourCode = source.TourCode AND target.DeliveryDate = source.DeliveryDate)
                                WHEN MATCHED THEN
                                    UPDATE SET 
                                        Status = @Status,
                                        TotalCustomers = @TotalCustomers,
                                        TotalOrders = @TotalOrders,
                                        TotalColli = @TotalColli,
                                        LoadedColli = @LoadedColli,
                                        TotalPickups = @TotalPickups,
                                        CompletedPickups = @CompletedPickups,
                                        DriverName = @DriverName,
                                        Notes = @Notes,
                                        ArchivedAt = GETDATE(),
                                        ArchivedBy = @ArchivedBy
                                WHEN NOT MATCHED THEN
                                    INSERT (TourCode, DeliveryDate, Status, TotalCustomers, TotalOrders, TotalColli, LoadedColli, TotalPickups, CompletedPickups, DriverName, Notes, ArchivedAt, ArchivedBy)
                                    VALUES (@TourCode, @DeliveryDate, @Status, @TotalCustomers, @TotalOrders, @TotalColli, @LoadedColli, @TotalPickups, @CompletedPickups, @DriverName, @Notes, GETDATE(), @ArchivedBy);";

                            using (var cmd = new SqlCommand(sqlArchive, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@TourCode", req.TourCode);
                                cmd.Parameters.AddWithValue("@DeliveryDate", date);
                                cmd.Parameters.AddWithValue("@Status", status);
                                cmd.Parameters.AddWithValue("@TotalCustomers", totalCust);
                                cmd.Parameters.AddWithValue("@TotalOrders", totalOrders);
                                cmd.Parameters.AddWithValue("@TotalColli", totalColli);
                                cmd.Parameters.AddWithValue("@LoadedColli", loadedColli);
                                cmd.Parameters.AddWithValue("@TotalPickups", totalPickups);
                                cmd.Parameters.AddWithValue("@CompletedPickups", completedPickups);
                                cmd.Parameters.AddWithValue("@DriverName", (object)driver ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Notes", (object)req.Notes ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@ArchivedBy", archivedBy);
                                cmd.ExecuteNonQuery();
                            }

                            // 2. Marca come Consegnato ('S') in DeliveredOrders per tutti gli ordini del giro
                            foreach (var cust in tourModel.Customers)
                            {
                                string sqlDeliver = @"
                                    MERGE INTO DeliveredOrders AS target
                                    USING (SELECT @OrderCode AS OrderCode) AS source
                                    ON (target.OrderCode = source.OrderCode)
                                    WHEN MATCHED THEN
                                        UPDATE SET Consegnato = 'S', DeliveredAt = GETDATE(), DeliveredBy = @DriverName, TourCode = @TourCode, Customer = @Customer, Notes = 'Archiviazione fine giornata'
                                    WHEN NOT MATCHED THEN
                                        INSERT (OrderCode, Customer, TourCode, Consegnato, DeliveredAt, DeliveredBy, Notes)
                                        VALUES (@OrderCode, @Customer, @TourCode, 'S', GETDATE(), @DriverName, 'Archiviazione fine giornata');";

                                using (var cmdDel = new SqlCommand(sqlDeliver, conn, tx))
                                {
                                    cmdDel.Parameters.AddWithValue("@OrderCode", cust.OrderCode);
                                    cmdDel.Parameters.AddWithValue("@Customer", cust.Customer);
                                    cmdDel.Parameters.AddWithValue("@TourCode", req.TourCode);
                                    cmdDel.Parameters.AddWithValue("@DriverName", (object)driver ?? "Ufficio/Autista");
                                    cmdDel.ExecuteNonQuery();
                                }
                            }

                            // 3. Marca come archiviati e consegnati i record di DispatchLoadingPlans
                            string sqlPlan = @"
                                UPDATE DispatchLoadingPlans 
                                SET IsArchived = 1, IsDelivered = 1, DeliveredAt = GETDATE(), DeliveredBy = @DriverName 
                                WHERE TourCode = @TourCode 
                                  AND (DeliveryDate = @DeliveryDate OR @DeliveryDate IS NULL)";
                            using (var cmdPlan = new SqlCommand(sqlPlan, conn, tx))
                            {
                                cmdPlan.Parameters.AddWithValue("@TourCode", req.TourCode);
                                cmdPlan.Parameters.AddWithValue("@DeliveryDate", date);
                                cmdPlan.Parameters.AddWithValue("@DriverName", (object)driver ?? "Ufficio/Autista");
                                cmdPlan.ExecuteNonQuery();
                            }

                            // 3. Marca come archiviati i ritiri di questa data e giro
                            string sqlPickups = @"
                                UPDATE TourPickups 
                                SET IsArchived = 1 
                                WHERE TourCode = @TourCode 
                                  AND CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @DeliveryDate";
                            using (var cmdPick = new SqlCommand(sqlPickups, conn, tx))
                            {
                                cmdPick.Parameters.AddWithValue("@TourCode", req.TourCode);
                                cmdPick.Parameters.AddWithValue("@DeliveryDate", date);
                                cmdPick.ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }

                    return Json(new { 
                        success = true, 
                        message = $"Giro '{req.TourCode}' del {date:dd/MM/yyyy} archiviato con successo! Scheda creata nell'Archivio e schermata ripulita.",
                        date = date.ToString("yyyy-MM-dd"),
                        tourCode = req.TourCode
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore durante l'archiviazione: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult PermanentlyDeleteTour(string tourCode, string deliveryDate)
        {
            if (string.IsNullOrWhiteSpace(tourCode))
                return Json(new { success = false, message = "Parametro giro non valido." });

            DateTime date = DateTime.TryParse(deliveryDate, out var d) ? d.Date : DateTime.Today;

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            using (var cmd = new SqlCommand(@"
                                DELETE FROM DispatchLoadingPlans WHERE TourCode = @TourCode AND (DeliveryDate = @DeliveryDate OR @DeliveryDate IS NULL);
                                DELETE FROM TourPickups WHERE TourCode = @TourCode AND CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @DeliveryDate;
                                DELETE FROM TourArchives WHERE TourCode = @TourCode AND DeliveryDate = @DeliveryDate;
                                DELETE FROM OrderLoadingScans WHERE TourCode = @TourCode;
                            ", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@TourCode", tourCode);
                                cmd.Parameters.AddWithValue("@DeliveryDate", date);
                                cmd.ExecuteNonQuery();
                            }
                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
                return Json(new { success = true, message = $"Giro '{tourCode}' eliminato definitivamente dal database." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Errore nell'eliminazione: {ex.Message}" });
            }
        }

        [HttpPost]
        public IActionResult ReopenTour(string tourCode, string deliveryDate)
        {
            if (string.IsNullOrWhiteSpace(tourCode))
            {
                return Json(new { success = false, message = "Parametro giro non valido." });
            }

            DateTime date = DateTime.TryParse(deliveryDate, out var d) ? d.Date : DateTime.Today;

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. Riapri DispatchLoadingPlans
                            using (var cmd = new SqlCommand(@"
                                UPDATE DispatchLoadingPlans 
                                SET IsArchived = 0, IsDelivered = 0 
                                WHERE TourCode = @TourCode AND (DeliveryDate = @DeliveryDate OR @DeliveryDate IS NULL)", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@TourCode", tourCode);
                                cmd.Parameters.AddWithValue("@DeliveryDate", date);
                                cmd.ExecuteNonQuery();
                            }

                            // 2. Riapri TourPickups
                            using (var cmd = new SqlCommand(@"
                                UPDATE TourPickups 
                                SET IsArchived = 0 
                                WHERE TourCode = @TourCode AND CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @DeliveryDate", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@TourCode", tourCode);
                                cmd.Parameters.AddWithValue("@DeliveryDate", date);
                                cmd.ExecuteNonQuery();
                            }

                            // 3. Aggiorna stato archivio
                            using (var cmd = new SqlCommand(@"
                                UPDATE TourArchives 
                                SET Status = 'Da Confermare' 
                                WHERE TourCode = @TourCode AND DeliveryDate = @DeliveryDate", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@TourCode", tourCode);
                                cmd.Parameters.AddWithValue("@DeliveryDate", date);
                                cmd.ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
                return Json(new { success = true, message = $"Giro '{tourCode}' del {date:dd/MM/yyyy} ripristinato nella schermata attiva!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==========================================
        // 7B. CALENDARIO: DATI MENSILI PER I BADGE
        // ==========================================
        [HttpGet]
        public IActionResult GetCalendarMonthData(int year, int month)
        {
            var dayData = new List<CalendarDaySummaryDto>();
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    // Raccoglie tutti i giri da TourArchives per il mese
                    string sql = @"
                        SELECT 
                            DeliveryDate, TourCode, Status, TotalCustomers, TotalOrders, TotalColli, LoadedColli, TotalPickups, CompletedPickups, DriverName, Notes, ArchivedAt
                        FROM TourArchives
                        WHERE YEAR(DeliveryDate) = @Year AND MONTH(DeliveryDate) = @Month
                        ORDER BY DeliveryDate DESC, TourCode ASC";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Year", year);
                        cmd.Parameters.AddWithValue("@Month", month);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                dayData.Add(new CalendarDaySummaryDto
                                {
                                    DeliveryDate = r.GetDateTime(0).ToString("yyyy-MM-dd"),
                                    TourCode = r.GetString(1),
                                    Status = r.GetString(2),
                                    TotalCustomers = r.GetInt32(3),
                                    TotalOrders = r.GetInt32(4),
                                    TotalColli = r.GetInt32(5),
                                    LoadedColli = r.GetInt32(6),
                                    TotalPickups = r.GetInt32(7),
                                    CompletedPickups = r.GetInt32(8),
                                    DriverName = r.IsDBNull(9) ? "" : r.GetString(9),
                                    Notes = r.IsDBNull(10) ? "" : r.GetString(10),
                                    ArchivedAt = r.GetDateTime(11).ToString("dd/MM/yyyy HH:mm")
                                });
                            }
                        }
                    }

                    // Include anche eventuali giorni con colli spediti o piani attivi non ancora esplicitamente archiviati
                    string sqlActive = @"
                        SELECT DISTINCT 
                            CAST(s.DeliveryDate AS DATE) as DDate, 
                            s.TourCode
                        FROM v_ClientOrderLines s
                        WHERE YEAR(s.DeliveryDate) = @Year AND MONTH(s.DeliveryDate) = @Month AND s.TourCode IS NOT NULL AND s.TourCode <> ''
                        UNION
                        SELECT DISTINCT
                            CAST(DeliveryDate AS DATE) as DDate,
                            TourCode
                        FROM DispatchLoadingPlans
                        WHERE YEAR(DeliveryDate) = @Year AND MONTH(DeliveryDate) = @Month AND TourCode IS NOT NULL AND TourCode <> ''
                        UNION
                        SELECT DISTINCT
                            CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) as DDate,
                            TourCode
                        FROM TourPickups
                        WHERE YEAR(ISNULL(DeliveryDate, CreatedAt)) = @Year AND MONTH(ISNULL(DeliveryDate, CreatedAt)) = @Month";

                    var extraTours = new List<(string Date, string TourCode)>();
                    using (var cmdExtra = new SqlCommand(sqlActive, conn))
                    {
                        cmdExtra.Parameters.AddWithValue("@Year", year);
                        cmdExtra.Parameters.AddWithValue("@Month", month);
                        using (var r = cmdExtra.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                var dStr = r.GetDateTime(0).ToString("yyyy-MM-dd");
                                var tCode = r.GetString(1);
                                if (!dayData.Any(x => x.DeliveryDate == dStr && x.TourCode == tCode))
                                {
                                    extraTours.Add((dStr, tCode));
                                }
                            }
                        }
                    }

                    // Aggiungi le info calcolate per gli extra
                    foreach (var ext in extraTours)
                    {
                        DateTime.TryParse(ext.Date, out var dt);
                        var prog = LoadTourProgress(ext.TourCode, dt);
                        dayData.Add(new CalendarDaySummaryDto
                        {
                            DeliveryDate = ext.Date,
                            TourCode = ext.TourCode,
                            Status = (prog.LoadedColli == prog.TotalColli && prog.TotalColli > 0) ? "Confermato" : (prog.LoadedColli > 0 ? "Da Confermare" : "Bozza"),
                            TotalCustomers = prog.TotalCustomers,
                            TotalOrders = prog.Customers.Select(c => c.OrderCode).Distinct().Count(),
                            TotalColli = prog.TotalColli,
                            LoadedColli = prog.LoadedColli,
                            TotalPickups = prog.TotalPickups,
                            CompletedPickups = prog.CompletedPickups,
                            DriverName = prog.Customers.SelectMany(c => c.Items).FirstOrDefault(i => !string.IsNullOrEmpty(i.DriverName))?.DriverName ?? "In attesa",
                            Notes = "",
                            ArchivedAt = ""
                        });
                    }
                }

                return Json(new { success = true, year = year, month = month, tours = dayData });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==========================================
        // 7C. DETTAGLIO GIORNO ARCHIVIATO: CARD & DRILL-DOWN COMPLETO
        // ==========================================
        [HttpGet]
        public IActionResult GetDayArchiveDetails(string date, string tourCode = null)
        {
            if (string.IsNullOrEmpty(date) || !DateTime.TryParse(date, out var parsedDate))
            {
                return Json(new { success = false, message = "Data non valida." });
            }

            DateTime filterDate = parsedDate.Date;
            var response = new DayArchiveDetailsResponse
            {
                SelectedDate = filterDate.ToString("yyyy-MM-dd"),
                FormattedDate = filterDate.ToString("dddd d MMMM yyyy", new System.Globalization.CultureInfo("it-IT"))
            };

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    // Trova tutti i giri per questo giorno
                    var toursForDay = new HashSet<string>();

                    using (var cmd = new SqlCommand(@"
                        SELECT TourCode FROM TourArchives WHERE DeliveryDate = @FilterDate
                        UNION
                        SELECT TourCode FROM DispatchLoadingPlans WHERE DeliveryDate = @FilterDate
                        UNION
                        SELECT TourCode FROM v_ClientOrderLines WHERE CAST(DeliveryDate AS DATE) = @FilterDate AND TourCode IS NOT NULL AND TourCode <> ''
                        UNION
                        SELECT TourCode FROM TourPickups WHERE CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @FilterDate", conn))
                    {
                        cmd.Parameters.AddWithValue("@FilterDate", filterDate);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                toursForDay.Add(r.GetString(0));
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(tourCode) && toursForDay.Contains(tourCode))
                    {
                        toursForDay = new HashSet<string> { tourCode };
                    }

                    foreach (var tour in toursForDay.OrderBy(t => t))
                    {
                        var card = new TourArchiveCardDto
                        {
                            TourCode = tour,
                            DeliveryDate = filterDate.ToString("yyyy-MM-dd"),
                            Status = "Confermato"
                        };

                        // 1. Controlla se c'è record esplicito in TourArchives
                        using (var cmdArch = new SqlCommand(@"
                            SELECT Status, DriverName, Notes, TotalCustomers, TotalOrders, TotalColli, LoadedColli, TotalPickups, CompletedPickups, ArchivedAt, ArchivedBy 
                            FROM TourArchives 
                            WHERE TourCode = @TourCode AND DeliveryDate = @FilterDate", conn))
                        {
                            cmdArch.Parameters.AddWithValue("@TourCode", tour);
                            cmdArch.Parameters.AddWithValue("@FilterDate", filterDate);
                            using (var rArch = cmdArch.ExecuteReader())
                            {
                                if (rArch.Read())
                                {
                                    card.Status = rArch.GetString(0);
                                    card.DriverName = rArch.IsDBNull(1) ? "" : rArch.GetString(1);
                                    card.Notes = rArch.IsDBNull(2) ? "" : rArch.GetString(2);
                                    card.TotalCustomers = rArch.GetInt32(3);
                                    card.TotalOrders = rArch.GetInt32(4);
                                    card.TotalColli = rArch.GetInt32(5);
                                    card.LoadedColli = rArch.GetInt32(6);
                                    card.TotalPickups = rArch.GetInt32(7);
                                    card.CompletedPickups = rArch.GetInt32(8);
                                    card.ArchivedAt = rArch.GetDateTime(9).ToString("dd/MM/yyyy HH:mm");
                                    card.ArchivedBy = rArch.IsDBNull(10) ? "Ufficio" : rArch.GetString(10);
                                    card.IsExplicitlyArchived = true;
                                }
                            }
                        }

                        // 2. Carica i clienti e i colli dettagliati
                        string itemsSql = @"
                            SELECT 
                                s.Customer, s.Destination, s.OrderCode,
                                s.ItemBarcode, s.ItemCode, s.ItemDescription, s.Dimensions, s.Pieces,
                                CASE WHEN l.ItemBarcode IS NOT NULL THEN 1 ELSE 0 END AS IsLoaded,
                                l.LoadedAt, l.DriverName,
                                ISNULL(dp.SequenceOrder, 999) as SequenceOrder,
                                ISNULL(dp.Notes, '') as Notes
                            FROM v_ClientOrderLines s
                            LEFT JOIN DispatchLoadingPlans dp 
                                ON dp.Customer = s.Customer 
                               AND dp.OrderCode = s.OrderCode 
                               AND (dp.DeliveryDate = @FilterDate OR (dp.DeliveryDate IS NULL AND CAST(s.DeliveryDate AS DATE) = @FilterDate))
                            LEFT JOIN OrderLoadingScans l 
                                ON s.ItemBarcode = l.ItemBarcode
                            WHERE 
                                (dp.TourCode = @TourCode AND (dp.DeliveryDate = @FilterDate OR dp.DeliveryDate IS NULL))
                                OR 
                                (dp.TourCode IS NULL AND s.TourCode = @TourCode AND CAST(s.DeliveryDate AS DATE) = @FilterDate)
                            ORDER BY ISNULL(dp.SequenceOrder, 999), s.Customer, s.OrderCode, s.ItemBarcode";

                        var rawItems = new List<ArchiveItemDetailDto>();
                        using (var cmdItems = new SqlCommand(itemsSql, conn))
                        {
                            cmdItems.Parameters.AddWithValue("@TourCode", tour);
                            cmdItems.Parameters.AddWithValue("@FilterDate", filterDate);
                            using (var r = cmdItems.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    rawItems.Add(new ArchiveItemDetailDto
                                    {
                                        Customer = r.GetString(0),
                                        Destination = r.GetString(1),
                                        OrderCode = r.GetString(2),
                                        Barcode = r.GetString(3),
                                        ItemCode = r.GetString(4),
                                        ItemDescription = r.GetString(5),
                                        Dimensions = r.IsDBNull(6) ? "" : r.GetString(6),
                                        Pieces = r.GetInt32(7),
                                        IsLoaded = Convert.ToBoolean(r[8]),
                                        LoadedAt = r.IsDBNull(9) ? "" : r.GetDateTime(9).ToString("dd/MM HH:mm:ss"),
                                        DriverName = r.IsDBNull(10) ? "" : r.GetString(10),
                                        SequenceOrder = Convert.ToInt32(r[11]),
                                        Notes = r.IsDBNull(12) ? "" : r.GetString(12)
                                    });
                                }
                            }
                        }

                        // Raggruppa per cliente/ordine
                        card.Customers = rawItems
                            .GroupBy(x => new { x.Customer, x.Destination, x.OrderCode })
                            .Select(g => new ArchiveCustomerGroupDto
                            {
                                Customer = g.Key.Customer,
                                Destination = g.Key.Destination,
                                OrderCode = g.Key.OrderCode,
                                SequenceOrder = g.First().SequenceOrder,
                                Notes = g.First().Notes,
                                TotalColli = g.Count(),
                                LoadedColli = g.Count(x => x.IsLoaded),
                                Items = g.ToList()
                            })
                            .OrderBy(c => c.SequenceOrder)
                            .ThenBy(c => c.Customer)
                            .ToList();

                        // Ricalcola sempre dinamicamente dai rawItems per garantire coerenza con il dettaglio
                        if (rawItems.Count > 0)
                        {
                            card.TotalCustomers = card.Customers.Count;
                            card.TotalOrders = card.Customers.Select(c => c.OrderCode).Distinct().Count();
                            card.TotalColli = rawItems.Count;
                            card.LoadedColli = rawItems.Count(x => x.IsLoaded);
                            var dName = rawItems.FirstOrDefault(x => !string.IsNullOrEmpty(x.DriverName))?.DriverName;
                            if (!string.IsNullOrEmpty(dName)) card.DriverName = dName;
                        }

                        // 3. Carica i ritiri dettagliati per questo giro e data
                        string pickupsSql = @"
                            SELECT Id, Customer, OrderCode, Reason, Pieces, ItemDescription, Barcode, OfficeNotes, DriverNotes, IsCompleted, CompletedAt, CompletedBy, CreatedAt, CreatedBy
                            FROM TourPickups
                            WHERE TourCode = @TourCode 
                              AND CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @FilterDate
                            ORDER BY IsCompleted DESC, CreatedAt DESC";

                        using (var cmdPick = new SqlCommand(pickupsSql, conn))
                        {
                            cmdPick.Parameters.AddWithValue("@TourCode", tour);
                            cmdPick.Parameters.AddWithValue("@FilterDate", filterDate);
                            using (var r = cmdPick.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    card.Pickups.Add(new ArchivePickupDetailDto
                                    {
                                        Id = r.GetInt32(0),
                                        Customer = r.GetString(1),
                                        OrderCode = r.IsDBNull(2) ? "" : r.GetString(2),
                                        Reason = r.GetString(3),
                                        Pieces = r.GetInt32(4),
                                        ItemDescription = r.IsDBNull(5) ? "" : r.GetString(5),
                                        Barcode = r.IsDBNull(6) ? "" : r.GetString(6),
                                        OfficeNotes = r.IsDBNull(7) ? "" : r.GetString(7),
                                        DriverNotes = r.IsDBNull(8) ? "" : r.GetString(8),
                                        IsCompleted = Convert.ToBoolean(r[9]),
                                        CompletedAt = r.IsDBNull(10) ? "" : r.GetDateTime(10).ToString("dd/MM HH:mm:ss"),
                                        CompletedBy = r.IsDBNull(11) ? "" : r.GetString(11),
                                        CreatedAt = r.GetDateTime(12).ToString("dd/MM/yyyy HH:mm"),
                                        CreatedBy = r.IsDBNull(13) ? "Ufficio" : r.GetString(13)
                                    });
                                }
                            }
                        }

                        if (card.Pickups.Count > 0)
                        {
                            card.TotalPickups = card.Pickups.Count;
                            card.CompletedPickups = card.Pickups.Count(x => x.IsCompleted);
                        }

                        response.Tours.Add(card);
                    }
                }

                return Json(new { success = true, data = response });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore durante il recupero dei dettagli archivio: " + ex.Message });
            }
        }

        // ==========================================
        // 8. GESTIONE CONSEGNA COMPLETA O PARZIALE (SELEZIONE COLLI)
        // ==========================================

        [HttpGet]
        public IActionResult GetOrderItemsForPartial(string tourCode, string orderCode, string customer)
        {
            if (string.IsNullOrWhiteSpace(customer) && string.IsNullOrWhiteSpace(orderCode))
            {
                return Json(new { success = false, message = "Cliente o codice ordine non specificato." });
            }

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    // 1. Recupera tutti gli OPR (ordini) del cliente in questo giro che NON siano già consegnati
                    var oprCodes = new List<string>();
                    string sqlOprs = @"
                        SELECT DISTINCT s.OrderCode 
                        FROM v_ClientOrderLines s
                        LEFT JOIN DispatchLoadingPlans dp ON dp.Customer = s.Customer AND dp.OrderCode = s.OrderCode
                        WHERE s.Customer = @Customer
                          AND ISNULL(s.Consegnato, 'N') <> 'S'
                          AND (
                              (@OrderCode IS NOT NULL AND @OrderCode <> '' AND s.OrderCode = @OrderCode)
                              OR 
                              ((@OrderCode IS NULL OR @OrderCode = '') AND dp.TourCode = @TourCode)
                          )
                        ORDER BY s.OrderCode";

                    using (var cmdOpr = new SqlCommand(sqlOprs, conn))
                    {
                        cmdOpr.Parameters.AddWithValue("@TourCode", (object)tourCode ?? DBNull.Value);
                        cmdOpr.Parameters.AddWithValue("@Customer", (object)customer ?? DBNull.Value);
                        cmdOpr.Parameters.AddWithValue("@OrderCode", (object)orderCode ?? DBNull.Value);
                        using (var r = cmdOpr.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                oprCodes.Add(r.GetString(0));
                            }
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(orderCode))
                    {
                        var split = orderCode.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim());
                        foreach (var op in split)
                        {
                            if (!oprCodes.Contains(op)) oprCodes.Add(op);
                        }
                    }

                    // Escludi rigorosamente qualsiasi ordine già presente in DeliveredOrders con Consegnato = 'S'
                    if (oprCodes.Count > 0)
                    {
                        var deliveredSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        string inParams = string.Join(",", oprCodes.Select((_, i) => "@del" + i));
                        using (var cmdDel = new SqlCommand($"SELECT OrderCode FROM DeliveredOrders WHERE Consegnato = 'S' AND OrderCode IN ({inParams})", conn))
                        {
                            for (int i = 0; i < oprCodes.Count; i++)
                            {
                                cmdDel.Parameters.AddWithValue("@del" + i, oprCodes[i]);
                            }
                            using (var rd = cmdDel.ExecuteReader())
                            {
                                while (rd.Read()) deliveredSet.Add(rd.GetString(0));
                            }
                        }
                        oprCodes = oprCodes.Where(o => !deliveredSet.Contains(o)).ToList();
                    }

                    if (oprCodes.Count == 0 && !string.IsNullOrWhiteSpace(orderCode))
                    {
                        // Verifica se orderCode è già consegnato prima di aggiungerlo
                        bool isDelivered = false;
                        using (var cmdChk = new SqlCommand("SELECT TOP 1 1 FROM DeliveredOrders WHERE OrderCode = @O AND Consegnato = 'S'", conn))
                        {
                            cmdChk.Parameters.AddWithValue("@O", orderCode.Trim());
                            isDelivered = cmdChk.ExecuteScalar() != null;
                        }
                        if (!isDelivered)
                        {
                            oprCodes.Add(orderCode.Trim());
                        }
                    }

                    // 2. Costruisci il dettaglio per ogni OPR (con i suoi colli, stato inclusione e approvazione)
                    var oprList = new List<object>();
                    var allFlatItems = new List<object>();
                    bool anyPartial = false;
                    string generalNotes = "";

                    foreach (var opr in oprCodes)
                    {
                        bool oprIsApproved = true;
                        bool oprIsPartial = false;
                        string oprNotes = "";

                        using (var cmdPlan = new SqlCommand(@"
                            SELECT ISNULL(IsApproved, 1), ISNULL(IsPartial, 0), ISNULL(Notes, '') 
                            FROM DispatchLoadingPlans 
                            WHERE TourCode = @TourCode AND OrderCode = @OrderCode", conn))
                        {
                            cmdPlan.Parameters.AddWithValue("@TourCode", tourCode ?? "");
                            cmdPlan.Parameters.AddWithValue("@OrderCode", opr);
                            using (var r = cmdPlan.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    oprIsApproved = Convert.ToBoolean(r[0]);
                                    oprIsPartial = Convert.ToBoolean(r[1]);
                                    oprNotes = r.GetString(2);
                                }
                            }
                        }

                        if (oprIsPartial) anyPartial = true;
                        if (!string.IsNullOrEmpty(oprNotes) && string.IsNullOrEmpty(generalNotes)) generalNotes = oprNotes;

                        var oprItems = new List<object>();
                        string sqlItems = @"
                            SELECT 
                                s.ItemBarcode, s.ItemCode, s.ItemDescription, s.Dimensions, s.Pieces,
                                CASE WHEN l.ItemBarcode IS NOT NULL THEN 1 ELSE 0 END AS IsLoaded,
                                l.LoadedAt,
                                ISNULL(dpi.IsIncluded, 1) AS IsIncluded
                            FROM v_ClientOrderLines s
                            LEFT JOIN OrderLoadingScans l ON s.ItemBarcode = l.ItemBarcode
                            LEFT JOIN DispatchPlanItems dpi 
                                ON dpi.TourCode = @TourCode 
                               AND dpi.OrderCode = s.OrderCode 
                               AND dpi.ItemBarcode = s.ItemBarcode
                            WHERE s.OrderCode = @OrderCode
                            ORDER BY s.ItemBarcode";

                        using (var cmd = new SqlCommand(sqlItems, conn))
                        {
                            cmd.Parameters.AddWithValue("@TourCode", tourCode ?? "");
                            cmd.Parameters.AddWithValue("@OrderCode", opr);
                            using (var r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    string barcode = r.GetString(0);
                                    string itemCode = r.GetString(1);
                                    string desc = r.GetString(2);
                                    string dims = r.IsDBNull(3) ? "" : r.GetString(3);
                                    int pcs = r.GetInt32(4);
                                    bool isLoaded = Convert.ToBoolean(r[5]);
                                    string loadedAt = r.IsDBNull(6) ? "" : r.GetDateTime(6).ToString("HH:mm:ss");
                                    bool isIncluded = Convert.ToBoolean(r[7]);

                                    if (!oprIsPartial && oprIsApproved)
                                    {
                                        isIncluded = true;
                                    }
                                    else if (!oprIsApproved)
                                    {
                                        isIncluded = false;
                                    }

                                    var itemObj = new
                                    {
                                        orderCode = opr,
                                        barcode,
                                        itemCode,
                                        description = desc,
                                        dimensions = dims,
                                        pieces = pcs,
                                        isLoaded,
                                        loadedAt,
                                        isIncluded
                                    };
                                    oprItems.Add(itemObj);
                                    allFlatItems.Add(itemObj);
                                }
                            }
                        }

                        oprList.Add(new
                        {
                            orderCode = opr,
                            isApproved = oprIsApproved,
                            isPartial = oprIsPartial,
                            totalColli = oprItems.Count,
                            includedColli = oprItems.Count(x => {
                                var prop = x.GetType().GetProperty("isIncluded");
                                return prop != null && (bool)prop.GetValue(x);
                            }),
                            items = oprItems
                        });
                    }

                    // 3. Recupera gli ACCESSORI per questo cliente e giro
                    // =========================================================================
                    // NOTA ARCHITETTURALE PRODUZIONE:
                    // In ambiente di produzione questa query leggerà dalla vista ufficiale accessori di EVO
                    // (es. SELECT CodiceAccessorio, CodiceOrdine, Descrizione, Qta, Um FROM [evo].dbo.v_OrdineAccessori WHERE Cliente = @Customer).
                    // Sul server 215 / test leggiamo da DispatchPlanAccessories con fallback su accessori standard simulati.
                    // =========================================================================
                    var accessories = new List<object>();
                    string sqlAcc = @"
                        SELECT AccessoryCode, OrderCode, Description, Quantity, Unit, IsIncluded, ISNULL(Notes, '')
                        FROM DispatchPlanAccessories
                        WHERE TourCode = @TourCode AND Customer = @Customer
                        ORDER BY AccessoryCode ASC";

                    using (var cmdAcc = new SqlCommand(sqlAcc, conn))
                    {
                        cmdAcc.Parameters.AddWithValue("@TourCode", tourCode ?? "");
                        cmdAcc.Parameters.AddWithValue("@Customer", customer ?? "");
                        using (var r = cmdAcc.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                accessories.Add(new
                                {
                                    accessoryCode = r.GetString(0),
                                    orderCode = r.IsDBNull(1) ? "" : r.GetString(1),
                                    description = r.GetString(2),
                                    quantity = r.GetInt32(3),
                                    unit = r.GetString(4),
                                    isIncluded = Convert.ToBoolean(r[5]),
                                    notes = r.GetString(6)
                                });
                            }
                        }
                    }

                    // Se non ci sono ancora accessori salvati per questo cliente, generiamo gli accessori standard/simulati
                    if (accessories.Count == 0)
                    {
                        string primaryOpr = oprCodes.FirstOrDefault() ?? orderCode ?? "";
                        var defaultAccessories = new[]
                        {
                            new { code = "ACC-KIT-01", desc = "Kit Supporti e Rullini Guida Zanzariera", qta = 1, um = "KIT" },
                            new { code = "ACC-PRF-02", desc = "Profili Compensatori Laterali Alluminio H 240cm", qta = 2, um = "PZ" },
                            new { code = "ACC-VIT-03", desc = "Confezione Viteria e Tasselli Fissaggio", qta = 1, um = "CF" },
                            new { code = "ACC-MAN-04", desc = "Maniglie e Accessori Speciali di Chiusura", qta = 2, um = "PZ" },
                            new { code = "ACC-SPA-05", desc = "Guarnizioni Spazzolino Antipolvere", qta = 1, um = "RT" }
                        };

                        foreach (var da in defaultAccessories)
                        {
                            accessories.Add(new
                            {
                                accessoryCode = da.code,
                                orderCode = primaryOpr,
                                description = da.desc,
                                quantity = da.qta,
                                unit = da.um,
                                isIncluded = true,
                                notes = ""
                            });
                        }
                    }

                    return Json(new
                    {
                        success = true,
                        customer,
                        orderCode,
                        tourCode,
                        isPartial = anyPartial,
                        notes = generalNotes,
                        oprs = oprList,
                        accessories = accessories,
                        items = allFlatItems
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore recupero configurazione parziale: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult SavePartialOrderConfig([FromBody] SavePartialOrderConfigRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TourCode) || (string.IsNullOrWhiteSpace(req.OrderCode) && string.IsNullOrWhiteSpace(req.Customer)))
            {
                return Json(new { success = false, message = "Dati richiesta non validi." });
            }

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            var excludedOprsSet = new HashSet<string>(req.ExcludedOprs ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
                            var includedBarcodesSet = new HashSet<string>(req.IncludedBarcodes ?? new List<string>(), StringComparer.OrdinalIgnoreCase);

                            // Recupera tutti gli OPR del cliente
                            var allOprs = new List<string>();
                            if (!string.IsNullOrWhiteSpace(req.OrderCode))
                            {
                                var parts = req.OrderCode.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim());
                                allOprs.AddRange(parts);
                            }

                            if (!string.IsNullOrWhiteSpace(req.Customer))
                            {
                                using (var cmdCustOprs = new SqlCommand(@"
                                    SELECT DISTINCT s.OrderCode 
                                    FROM v_ClientOrderLines s
                                    LEFT JOIN DispatchLoadingPlans dp ON dp.Customer = s.Customer AND dp.OrderCode = s.OrderCode
                                    WHERE (s.TourCode = @TourCode OR dp.TourCode = @TourCode)
                                      AND s.Customer = @Customer", conn, tx))
                                {
                                    cmdCustOprs.Parameters.AddWithValue("@TourCode", req.TourCode);
                                    cmdCustOprs.Parameters.AddWithValue("@Customer", req.Customer);
                                    using (var r = cmdCustOprs.ExecuteReader())
                                    {
                                        while (r.Read())
                                        {
                                            var o = r.GetString(0);
                                            if (!allOprs.Contains(o)) allOprs.Add(o);
                                        }
                                    }
                                }
                            }

                            DateTime dDate = DateTime.TryParse(req.DeliveryDate, out var dt) ? dt.Date : DateTime.Today;

                            // 1. Salva lo stato per ogni OPR (Incluso o Escluso, Parziale o Completo)
                            foreach (var opr in allOprs)
                            {
                                bool isOprExcluded = excludedOprsSet.Contains(opr);
                                bool isApproved = !isOprExcluded;
                                bool isOprPartial = req.IsPartial;

                                bool planExists = false;
                                using (var cmdCheck = new SqlCommand(@"
                                    SELECT COUNT(*) FROM DispatchLoadingPlans 
                                    WHERE TourCode = @TourCode AND OrderCode = @OrderCode
                                      AND (DeliveryDate = @DeliveryDate OR DeliveryDate IS NULL)
                                      AND ISNULL(IsArchived, 0) = 0", conn, tx))
                                {
                                    cmdCheck.Parameters.AddWithValue("@TourCode", req.TourCode);
                                    cmdCheck.Parameters.AddWithValue("@OrderCode", opr);
                                    cmdCheck.Parameters.AddWithValue("@DeliveryDate", dDate);
                                    planExists = Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0;
                                }

                                if (planExists)
                                {
                                    using (var cmdUpd = new SqlCommand(@"
                                        UPDATE DispatchLoadingPlans 
                                        SET IsApproved = @IsApproved, IsPartial = @IsPartial, UpdatedAt = GETDATE()
                                        WHERE TourCode = @TourCode AND OrderCode = @OrderCode
                                          AND (DeliveryDate = @DeliveryDate OR DeliveryDate IS NULL)
                                          AND ISNULL(IsArchived, 0) = 0", conn, tx))
                                    {
                                        cmdUpd.Parameters.AddWithValue("@IsApproved", isApproved);
                                        cmdUpd.Parameters.AddWithValue("@IsPartial", isOprPartial);
                                        cmdUpd.Parameters.AddWithValue("@TourCode", req.TourCode);
                                        cmdUpd.Parameters.AddWithValue("@OrderCode", opr);
                                        cmdUpd.Parameters.AddWithValue("@DeliveryDate", dDate);
                                        cmdUpd.ExecuteNonQuery();
                                    }
                                }
                                else
                                {
                                    int nextSeq = 1;
                                    using (var cmdMax = new SqlCommand(@"
                                        SELECT ISNULL(MAX(SequenceOrder), 0) + 1 
                                        FROM DispatchLoadingPlans 
                                        WHERE TourCode = @TourCode
                                          AND (DeliveryDate = @DeliveryDate OR DeliveryDate IS NULL)
                                          AND ISNULL(IsArchived, 0) = 0", conn, tx))
                                    {
                                        cmdMax.Parameters.AddWithValue("@TourCode", req.TourCode);
                                        cmdMax.Parameters.AddWithValue("@DeliveryDate", dDate);
                                        nextSeq = Convert.ToInt32(cmdMax.ExecuteScalar());
                                    }

                                    using (var cmdIns = new SqlCommand(@"
                                        INSERT INTO DispatchLoadingPlans (TourCode, DeliveryDate, Customer, SequenceOrder, IsApproved, OrderCode, UpdatedAt, IsArchived, IsPartial)
                                        VALUES (@TourCode, @DeliveryDate, @Customer, @Seq, @IsApproved, @OrderCode, GETDATE(), 0, @IsPartial)", conn, tx))
                                    {
                                        cmdIns.Parameters.AddWithValue("@TourCode", req.TourCode);
                                        cmdIns.Parameters.AddWithValue("@DeliveryDate", dDate);
                                        cmdIns.Parameters.AddWithValue("@Customer", req.Customer ?? "");
                                        cmdIns.Parameters.AddWithValue("@Seq", nextSeq);
                                        cmdIns.Parameters.AddWithValue("@IsApproved", isApproved);
                                        cmdIns.Parameters.AddWithValue("@OrderCode", opr);
                                        cmdIns.Parameters.AddWithValue("@IsPartial", isOprPartial);
                                        cmdIns.ExecuteNonQuery();
                                    }
                                }

                                // 2. Aggiorna colli in DispatchPlanItems per questo OPR
                                using (var cmdDel = new SqlCommand("DELETE FROM DispatchPlanItems WHERE TourCode = @TourCode AND OrderCode = @OrderCode", conn, tx))
                                {
                                    cmdDel.Parameters.AddWithValue("@TourCode", req.TourCode);
                                    cmdDel.Parameters.AddWithValue("@OrderCode", opr);
                                    cmdDel.ExecuteNonQuery();
                                }

                                if (req.IsPartial || isOprExcluded)
                                {
                                    var oprItems = new List<string>();
                                    using (var cmdAll = new SqlCommand("SELECT DISTINCT ItemBarcode FROM v_ClientOrderLines WHERE OrderCode = @OrderCode", conn, tx))
                                    {
                                        cmdAll.Parameters.AddWithValue("@OrderCode", opr);
                                        using (var rAll = cmdAll.ExecuteReader())
                                        {
                                            while (rAll.Read())
                                            {
                                                oprItems.Add(rAll.GetString(0));
                                            }
                                        }
                                    }

                                    if (oprItems.Count == 0 && req.AllItems != null && req.AllItems.Count > 0)
                                    {
                                        oprItems.AddRange(req.AllItems.Select(x => x.Barcode));
                                    }

                                    foreach (var barcode in oprItems)
                                    {
                                        if (string.IsNullOrWhiteSpace(barcode)) continue;
                                        bool isIncluded = !isOprExcluded && includedBarcodesSet.Contains(barcode);
                                        using (var cmdItem = new SqlCommand(@"
                                            INSERT INTO DispatchPlanItems (TourCode, OrderCode, ItemBarcode, IsIncluded, UpdatedAt, UpdatedBy)
                                            VALUES (@TourCode, @OrderCode, @Barcode, @IsIncluded, GETDATE(), 'Ufficio')", conn, tx))
                                        {
                                            cmdItem.Parameters.AddWithValue("@TourCode", req.TourCode);
                                            cmdItem.Parameters.AddWithValue("@OrderCode", opr);
                                            cmdItem.Parameters.AddWithValue("@Barcode", barcode);
                                            cmdItem.Parameters.AddWithValue("@IsIncluded", isIncluded ? 1 : 0);
                                            cmdItem.ExecuteNonQuery();
                                        }
                                    }
                                }
                            }

                            // 3. Salva la configurazione degli ACCESSORI in DispatchPlanAccessories
                            // =========================================================================
                            // NOTA ARCHITETTURALE PRODUZIONE:
                            // In produzione qui viene salvato l'override dell'ufficio per gli accessori del cliente,
                            // che verrà integrato con la vista ufficiale accessori di EVO.
                            // =========================================================================
                            if (req.Accessories != null && req.Accessories.Count > 0 && !string.IsNullOrWhiteSpace(req.Customer))
                            {
                                using (var cmdDelAcc = new SqlCommand("DELETE FROM DispatchPlanAccessories WHERE TourCode = @TourCode AND Customer = @Customer", conn, tx))
                                {
                                    cmdDelAcc.Parameters.AddWithValue("@TourCode", req.TourCode);
                                    cmdDelAcc.Parameters.AddWithValue("@Customer", req.Customer);
                                    cmdDelAcc.ExecuteNonQuery();
                                }

                                foreach (var acc in req.Accessories)
                                {
                                    using (var cmdInsAcc = new SqlCommand(@"
                                        INSERT INTO DispatchPlanAccessories (TourCode, Customer, OrderCode, AccessoryCode, Description, Quantity, Unit, IsIncluded, Notes, UpdatedAt, UpdatedBy)
                                        VALUES (@TourCode, @Customer, @OrderCode, @AccessoryCode, @Description, @Quantity, @Unit, @IsIncluded, @Notes, GETDATE(), 'Ufficio')", conn, tx))
                                    {
                                        cmdInsAcc.Parameters.AddWithValue("@TourCode", req.TourCode);
                                        cmdInsAcc.Parameters.AddWithValue("@Customer", req.Customer);
                                        cmdInsAcc.Parameters.AddWithValue("@OrderCode", (object)acc.OrderCode ?? DBNull.Value);
                                        cmdInsAcc.Parameters.AddWithValue("@AccessoryCode", acc.AccessoryCode);
                                        cmdInsAcc.Parameters.AddWithValue("@Description", acc.Description ?? "");
                                        cmdInsAcc.Parameters.AddWithValue("@Quantity", acc.Quantity > 0 ? acc.Quantity : 1);
                                        cmdInsAcc.Parameters.AddWithValue("@Unit", string.IsNullOrEmpty(acc.Unit) ? "PZ" : acc.Unit);
                                        cmdInsAcc.Parameters.AddWithValue("@IsIncluded", acc.IsIncluded ? 1 : 0);
                                        cmdInsAcc.Parameters.AddWithValue("@Notes", (object)acc.Notes ?? DBNull.Value);
                                        cmdInsAcc.ExecuteNonQuery();
                                    }
                                }
                            }

                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }

                int inclOprCount = (req.ExcludedOprs?.Count ?? 0) == 0 ? 1 : 0;
                string msg = req.IsPartial 
                    ? $"Configurazione PARZIALE salvata per '{req.Customer}': {req.IncludedBarcodes?.Count ?? 0} colli e {req.Accessories?.Count(a => a.IsIncluded) ?? 0} accessori autorizzati per questo giro!"
                    : $"Configurazione salvata: Consegna per '{req.Customer}' impostata come COMPLETA (tutti i colli e accessori inclusi)!";

                return Json(new { success = true, message = msg });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore durante il salvataggio: " + ex.Message });
            }
        }

        // ==========================================
        // 9. CONFERMA GIRO / CONSEGNA (AUTISTA / FINE GIORNATA)
        // ==========================================
        [HttpPost]
        public IActionResult ConfirmTourDelivery([FromBody] ConfirmTourDeliveryRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TourCode))
            {
                return Json(new { success = false, message = "Specificare il giro da confermare." });
            }

            DateTime date = DateTime.TryParse(req.DeliveryDate, out var d) ? d.Date : DateTime.Today;
            string driver = !string.IsNullOrEmpty(req.DriverName) 
                ? req.DriverName 
                : (HttpContext.Session.GetString("OperatorName") ?? User.Identity?.Name ?? "Autista");

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    // Trova tutti gli ordini del giro (da v_ClientOrderLines e DispatchLoadingPlans)
                    var orders = new List<(string OrderCode, string Customer)>();
                    string sqlFind = @"
                        SELECT DISTINCT s.OrderCode, s.Customer
                        FROM v_ClientOrderLines s
                        LEFT JOIN DispatchLoadingPlans dp 
                            ON dp.TourCode = s.TourCode 
                           AND dp.Customer = s.Customer 
                           AND dp.OrderCode = s.OrderCode
                        WHERE (s.TourCode = @TourCode OR dp.TourCode = @TourCode)
                          AND (@FilterDate IS NULL OR CAST(s.DeliveryDate AS DATE) = @FilterDate)
                          AND ISNULL(dp.IsApproved, 1) = 1";

                    using (var cmdFind = new SqlCommand(sqlFind, conn))
                    {
                        cmdFind.Parameters.AddWithValue("@TourCode", req.TourCode);
                        cmdFind.Parameters.AddWithValue("@FilterDate", date);
                        using (var r = cmdFind.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                orders.Add((r.GetString(0), r.GetString(1)));
                            }
                        }
                    }

                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. Marca ciascun ordine come Consegnato ('S') in DeliveredOrders
                            foreach (var ord in orders)
                            {
                                string sqlMerge = @"
                                    MERGE INTO DeliveredOrders AS target
                                    USING (SELECT @OrderCode AS OrderCode) AS source
                                    ON (target.OrderCode = source.OrderCode)
                                    WHEN MATCHED THEN
                                        UPDATE SET 
                                            Consegnato = 'S', 
                                            DeliveredAt = GETDATE(), 
                                            DeliveredBy = @DriverName, 
                                            TourCode = @TourCode, 
                                            Customer = @Customer,
                                            Notes = @Notes
                                    WHEN NOT MATCHED THEN
                                        INSERT (OrderCode, Customer, TourCode, Consegnato, DeliveredAt, DeliveredBy, Notes)
                                        VALUES (@OrderCode, @Customer, @TourCode, 'S', GETDATE(), @DriverName, @Notes);";

                                using (var cmdMerge = new SqlCommand(sqlMerge, conn, tx))
                                {
                                    cmdMerge.Parameters.AddWithValue("@OrderCode", ord.OrderCode);
                                    cmdMerge.Parameters.AddWithValue("@Customer", ord.Customer);
                                    cmdMerge.Parameters.AddWithValue("@TourCode", req.TourCode);
                                    cmdMerge.Parameters.AddWithValue("@DriverName", driver);
                                    cmdMerge.Parameters.AddWithValue("@Notes", (object)req.Notes ?? "Giro confermato dall'autista");
                                    cmdMerge.ExecuteNonQuery();
                                }
                            }

                            // 2. Aggiorna DispatchLoadingPlans (consegna e archiviazione per questa data)
                            string sqlUpdateDp = @"
                                UPDATE DispatchLoadingPlans 
                                SET IsArchived = 1, IsDelivered = 1, DeliveredAt = GETDATE(), DeliveredBy = @DriverName
                                WHERE TourCode = @TourCode
                                  AND (DeliveryDate = @DeliveryDate OR @DeliveryDate IS NULL)";
                            using (var cmdDp = new SqlCommand(sqlUpdateDp, conn, tx))
                            {
                                cmdDp.Parameters.AddWithValue("@TourCode", req.TourCode);
                                cmdDp.Parameters.AddWithValue("@DeliveryDate", date);
                                cmdDp.Parameters.AddWithValue("@DriverName", driver);
                                cmdDp.ExecuteNonQuery();
                            }

                            // 2b. Aggiorna TourPickups per la data
                            string sqlUpdatePick = @"
                                UPDATE TourPickups
                                SET IsArchived = 1
                                WHERE TourCode = @TourCode
                                  AND CAST(ISNULL(DeliveryDate, CreatedAt) AS DATE) = @DeliveryDate";
                            using (var cmdPick = new SqlCommand(sqlUpdatePick, conn, tx))
                            {
                                cmdPick.Parameters.AddWithValue("@TourCode", req.TourCode);
                                cmdPick.Parameters.AddWithValue("@DeliveryDate", date);
                                cmdPick.ExecuteNonQuery();
                            }

                            // 3. Aggiorna TourArchives
                            string sqlUpdateArch = @"
                                UPDATE TourArchives 
                                SET Status = 'Confermato', DriverName = @DriverName 
                                WHERE TourCode = @TourCode AND DeliveryDate = @DeliveryDate";
                            using (var cmdArch = new SqlCommand(sqlUpdateArch, conn, tx))
                            {
                                cmdArch.Parameters.AddWithValue("@TourCode", req.TourCode);
                                cmdArch.Parameters.AddWithValue("@DeliveryDate", date.ToString("yyyy-MM-dd"));
                                cmdArch.Parameters.AddWithValue("@DriverName", driver);
                                cmdArch.ExecuteNonQuery();
                            }

                            tx.Commit();
                            HttpContext.Session.Remove($"TourDraftLoaded_{req.TourCode}_{date:yyyyMMdd}");
                            HttpContext.Session.Remove($"TourDraftLoaded_{req.TourCode}");
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }

                    return Json(new { 
                        success = true, 
                        message = $"Giro {req.TourCode} confermato! {orders.Count} ordini contrassegnati come Consegnati (S).",
                        count = orders.Count
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore durante la conferma giro: " + ex.Message });
            }
        }

        [HttpPost]
        public IActionResult ConfirmCustomerDelivery([FromBody] ConfirmCustomerDeliveryRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Customer))
            {
                return Json(new { success = false, message = "Specificare il cliente da confermare." });
            }

            string driver = !string.IsNullOrEmpty(req.DriverName) 
                ? req.DriverName 
                : (HttpContext.Session.GetString("OperatorName") ?? User.Identity?.Name ?? "Autista");

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    var orders = new List<string>();
                    string sqlFind = @"
                        SELECT DISTINCT s.OrderCode
                        FROM v_ClientOrderLines s
                        WHERE s.Customer = @Customer
                          AND (@TourCode IS NULL OR @TourCode = '' OR s.TourCode = @TourCode)
                          AND (@OrderCode IS NULL OR @OrderCode = '' OR s.OrderCode = @OrderCode)";

                    using (var cmdFind = new SqlCommand(sqlFind, conn))
                    {
                        cmdFind.Parameters.AddWithValue("@Customer", req.Customer);
                        cmdFind.Parameters.AddWithValue("@TourCode", (object)req.TourCode ?? DBNull.Value);
                        cmdFind.Parameters.AddWithValue("@OrderCode", (object)req.OrderCode ?? DBNull.Value);
                        using (var r = cmdFind.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                orders.Add(r.GetString(0));
                            }
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(req.OrderCode) && !orders.Contains(req.OrderCode))
                    {
                        orders.Add(req.OrderCode);
                    }

                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (var ord in orders)
                            {
                                string sqlMerge = @"
                                    MERGE INTO DeliveredOrders AS target
                                    USING (SELECT @OrderCode AS OrderCode) AS source
                                    ON (target.OrderCode = source.OrderCode)
                                    WHEN MATCHED THEN
                                        UPDATE SET 
                                            Consegnato = 'S', 
                                            DeliveredAt = GETDATE(), 
                                            DeliveredBy = @DriverName, 
                                            TourCode = @TourCode, 
                                            Customer = @Customer,
                                            Notes = @Notes
                                    WHEN NOT MATCHED THEN
                                        INSERT (OrderCode, Customer, TourCode, Consegnato, DeliveredAt, DeliveredBy, Notes)
                                        VALUES (@OrderCode, @Customer, @TourCode, 'S', GETDATE(), @DriverName, @Notes);";

                                using (var cmdMerge = new SqlCommand(sqlMerge, conn, tx))
                                {
                                    cmdMerge.Parameters.AddWithValue("@OrderCode", ord);
                                    cmdMerge.Parameters.AddWithValue("@Customer", req.Customer);
                                    cmdMerge.Parameters.AddWithValue("@TourCode", (object)req.TourCode ?? "");
                                    cmdMerge.Parameters.AddWithValue("@DriverName", driver);
                                    cmdMerge.Parameters.AddWithValue("@Notes", (object)req.Notes ?? "Consegna cliente confermata");
                                    cmdMerge.ExecuteNonQuery();
                                }
                            }

                            string sqlUpdateDp = @"
                                UPDATE DispatchLoadingPlans 
                                SET IsDelivered = 1, DeliveredAt = GETDATE(), DeliveredBy = @DriverName
                                WHERE Customer = @Customer
                                  AND (@TourCode IS NULL OR @TourCode = '' OR TourCode = @TourCode)";
                            using (var cmdDp = new SqlCommand(sqlUpdateDp, conn, tx))
                            {
                                cmdDp.Parameters.AddWithValue("@Customer", req.Customer);
                                cmdDp.Parameters.AddWithValue("@TourCode", (object)req.TourCode ?? DBNull.Value);
                                cmdDp.Parameters.AddWithValue("@DriverName", driver);
                                cmdDp.ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }

                    return Json(new { 
                        success = true, 
                        message = $"Consegna per '{req.Customer}' confermata! {orders.Count} ordini registrati come Consegnati (S).",
                        count = orders.Count
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Errore durante la conferma: " + ex.Message });
            }
        }

        // ==========================================
        // 10. ELIMINA BOZZA / SVUOTA SCHERMATA
        // ==========================================
        [HttpPost]
        public IActionResult DiscardTourDraft(string tourCode, string deliveryDate = null)
        {
            if (string.IsNullOrWhiteSpace(tourCode))
            {
                return Json(new { success = false, message = "Specificare il giro da eliminare." });
            }

            DateTime dDate = DateTime.TryParse(deliveryDate, out var d) ? d.Date : DateTime.Today;

            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand(@"
                        UPDATE DispatchLoadingPlans 
                        SET IsArchived = 1 
                        WHERE TourCode = @TourCode 
                          AND (DeliveryDate = @DeliveryDate OR (DeliveryDate IS NULL AND CAST(UpdatedAt AS DATE) = @DeliveryDate))
                          AND ISNULL(IsArchived, 0) = 0", conn))
                    {
                        cmd.Parameters.AddWithValue("@TourCode", tourCode);
                        cmd.Parameters.AddWithValue("@DeliveryDate", dDate);
                        cmd.ExecuteNonQuery();
                    }
                    using (var cmdItems = new SqlCommand(@"
                        DELETE FROM DispatchPlanItems 
                        WHERE TourCode = @TourCode", conn))
                    {
                        cmdItems.Parameters.AddWithValue("@TourCode", tourCode);
                        cmdItems.Parameters.AddWithValue("@DeliveryDate", dDate);
                        cmdItems.ExecuteNonQuery();
                    }
                    using (var cmdAcc = new SqlCommand("DELETE FROM DispatchPlanAccessories WHERE TourCode = @TourCode", conn))
                    {
                        cmdAcc.Parameters.AddWithValue("@TourCode", tourCode);
                        cmdAcc.ExecuteNonQuery();
                    }
                }

                HttpContext.Session.Remove($"TourDraftLoaded_{tourCode}_{dDate:yyyyMMdd}");
                HttpContext.Session.Remove($"TourDraftLoaded_{tourCode}");
                return Json(new { success = true, message = $"Bozza del giro '{tourCode}' eliminata. Schermata pulita!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ======================================================
        // CALENDARIO GIRI FUTURI: DEVICE AUTISTA
        // ======================================================
        [HttpGet]
        public IActionResult GetFutureToursForDriver(string tourCode = null)
        {
            try
            {
                var today = DateTime.Today;
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    // Recupera i piani futuri (da oggi in poi)
                    var sql = @"
                        SELECT 
                            p.TourCode,
                            p.DeliveryDate,
                            p.Notes,
                            ISNULL(p.IsDelivered, 0) AS IsDelivered,
                            COUNT(DISTINCT p.Customer) AS CustomerCount,
                            SUM(CASE WHEN p.IsApproved = 1 THEN 1 ELSE 0 END) AS TotalColli
                        FROM DispatchLoadingPlans p
                        WHERE CAST(p.DeliveryDate AS DATE) >= @Today
                          AND ISNULL(p.IsArchived, 0) = 0
                          AND (@TourCode IS NULL OR p.TourCode = @TourCode)
                        GROUP BY p.TourCode, p.DeliveryDate, p.Notes, p.IsDelivered
                        ORDER BY p.DeliveryDate ASC";

                    var tours = new List<object>();
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Today", today);
                        cmd.Parameters.AddWithValue("@TourCode", string.IsNullOrEmpty(tourCode) ? (object)DBNull.Value : tourCode);

                        using (var rdr = cmd.ExecuteReader())
                        {
                            while (rdr.Read())
                            {
                                var delivDate = rdr["DeliveryDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rdr["DeliveryDate"]);
                                tours.Add(new {
                                    tourCode = rdr["TourCode"]?.ToString(),
                                    deliveryDate = delivDate?.ToString("yyyy-MM-dd"),
                                    notes = rdr["Notes"]?.ToString(),
                                    customerCount = rdr["CustomerCount"] == DBNull.Value ? 0 : Convert.ToInt32(rdr["CustomerCount"]),
                                    totalColli = rdr["TotalColli"] == DBNull.Value ? 0 : Convert.ToInt32(rdr["TotalColli"]),
                                    status = Convert.ToInt32(rdr["IsDelivered"]) == 1 ? "confirmed" : "planned",
                                    isToday = delivDate.HasValue && delivDate.Value.Date == today,
                                    isTomorrow = delivDate.HasValue && delivDate.Value.Date == today.AddDays(1),
                                    customers = new List<string>() // lista clienti non caricata per performance
                                });
                            }
                        }
                    }

                    // Per ogni giro futuro, aggiungi i clienti principali (massimo 5)
                    var toursWithCustomers = new List<object>();
                    foreach (dynamic t in tours)
                    {
                        var customers = new List<string>();
                        if (!string.IsNullOrEmpty(t.deliveryDate))
                        {
                            using (var cmdC = new SqlCommand(@"
                                SELECT DISTINCT TOP 5 Customer 
                                FROM DispatchLoadingPlans
                                WHERE TourCode = @TourCode 
                                  AND CAST(DeliveryDate AS DATE) = @Date
                                ORDER BY Customer", conn))
                            {
                                cmdC.Parameters.AddWithValue("@TourCode", t.tourCode);
                                cmdC.Parameters.AddWithValue("@Date", DateTime.Parse(t.deliveryDate).Date);
                                using (var rC = cmdC.ExecuteReader())
                                {
                                    while (rC.Read())
                                        customers.Add(rC["Customer"]?.ToString() ?? "");
                                }
                            }
                        }
                        toursWithCustomers.Add(new {
                            tourCode = (string)t.tourCode,
                            deliveryDate = (string)t.deliveryDate,
                            notes = (string)t.notes,
                            customerCount = (int)t.customerCount,
                            totalColli = (int)t.totalColli,
                            status = (string)t.status,
                            isToday = (bool)t.isToday,
                            isTomorrow = (bool)t.isTomorrow,
                            customers = customers
                        });
                    }

                    return Json(toursWithCustomers);
                }
            }
            catch (Exception ex)
            {
                return Json(new object[] { });
            }
        }
    }

    // ==========================================
    // MODELLI DATI
    // ==========================================
    public class ShipmentItemModel
    {
        public int Id { get; set; }
        public string TourCode { get; set; }
        public DateTime DeliveryDate { get; set; }
        public string OrderCode { get; set; }
        public string Customer { get; set; }
        public string Destination { get; set; }
        public string ItemBarcode { get; set; }
        public string ItemCode { get; set; }
        public string ItemDescription { get; set; }
        public string Dimensions { get; set; }
        public string Measures { get; set; } = "";
        public int Pieces { get; set; } = 1;
        public decimal? WeightKg { get; set; }
        public string Notes { get; set; }
        public bool IsLoaded { get; set; }
        public DateTime? LoadedAt { get; set; }
        public string DriverName { get; set; }
        public int SequenceOrder { get; set; } = 1;
        public bool IsApproved { get; set; } = true;
        public string OriginalTourCode { get; set; }
        public DateTime? OriginalDeliveryDate { get; set; }
        public bool IsPartial { get; set; }
        public bool IsIncludedInTour { get; set; } = true;
    }

    public class CustomerGroupModel
    {
        public string Customer { get; set; }
        public string Destination { get; set; }
        public string OrderCode { get; set; }
        public int SequenceOrder { get; set; } = 1;
        public bool IsApproved { get; set; } = true;
        public string Notes { get; set; }
        public bool IsPartial { get; set; }
        public string OriginalTourCode { get; set; }
        public DateTime? OriginalDeliveryDate { get; set; }
        public List<TourPickupModel> CustomerPickups { get; set; } = new List<TourPickupModel>();
        public List<ShipmentItemModel> Items { get; set; } = new List<ShipmentItemModel>();
        public List<AccessoryItemDto> Accessories { get; set; } = new List<AccessoryItemDto>();

        public int TotalAccessoriesCount => Accessories.Count;
        public int IncludedAccessoriesCount => Accessories.Count(a => a.IsIncluded);
        public int ExcludedAccessoriesCount => Accessories.Count(a => !a.IsIncluded);

        public int TotalOrderItemsCount => Items.Count;
        public int IncludedItemsCount => Items.Count(i => i.IsIncludedInTour);
        public int ExcludedItemsCount => Items.Count(i => !i.IsIncludedInTour);

        public int TotalItems => Items.Count(i => i.IsIncludedInTour);
        public int LoadedItems => Items.Count(i => i.IsIncludedInTour && i.IsLoaded);
        public int RemainingItems => TotalItems - LoadedItems;
        public bool IsComplete => TotalItems > 0 && RemainingItems == 0;
        public int ProgressPercent => TotalItems > 0 ? (LoadedItems * 100 / TotalItems) : 0;
    }

    public class TourPickupModel
    {
        public int Id { get; set; }
        public string TourCode { get; set; } = "";
        public string Customer { get; set; } = "";
        public string? OrderCode { get; set; }
        public string Reason { get; set; } = "Reso / Riparazione";
        public int Pieces { get; set; } = 1;
        public string? ItemDescription { get; set; }
        public string? Barcode { get; set; }
        public string? OfficeNotes { get; set; }
        public string? DriverNotes { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string CreatedBy { get; set; } = "Ufficio";
        public string? CompletedBy { get; set; }
        public string? DriverName { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? DeliveryDate { get; set; }
        public bool IsArchived { get; set; }
    }

    public class PlanPickupRequest
    {
        public string TourCode { get; set; } = "";
        public string Customer { get; set; } = "";
        public string? OrderCode { get; set; }
        public string Reason { get; set; } = "Reso / Riparazione";
        public int Pieces { get; set; } = 1;
        public string? ItemDescription { get; set; }
        public string? Barcode { get; set; }
        public string? OfficeNotes { get; set; }
        public string? DeliveryDate { get; set; }
    }

    public class AddPickupRequest
    {
        public string TourCode { get; set; } = "";
        public string Customer { get; set; } = "";
        public string? OrderCode { get; set; }
        public string Reason { get; set; } = "Reso / Ritiro";
        public int Pieces { get; set; } = 1;
        public string? ItemDescription { get; set; }
        public string? Barcode { get; set; }
        public string? DriverNotes { get; set; }
        public string? DriverName { get; set; }
        public string? DeliveryDate { get; set; }
    }

    public class AvailableOrderDto
    {
        public string OrderCode { get; set; }
        public string Customer { get; set; }
        public string Destination { get; set; }
        public string City { get; set; }
        public string OriginalTourCode { get; set; }
        public DateTime OriginalDeliveryDate { get; set; }
        public int ColliCount { get; set; }
        public bool IsAlreadyInTour { get; set; }
    }

    public class AssignOrdersRequest
    {
        public string TargetTourCode { get; set; }
        public string ExecutionDate { get; set; }
        public List<OrderAssignmentItem> Items { get; set; } = new List<OrderAssignmentItem>();
    }

    public class OrderAssignmentItem
    {
        public string Customer { get; set; }
        public string OrderCode { get; set; }
        public int SequenceOrder { get; set; }
        public bool IsApproved { get; set; } = true;
        public string OriginalDeliveryDate { get; set; }
        public string OriginalTourCode { get; set; }
        public string Notes { get; set; }
    }

    public class ShippingIndexViewModel
    {
        public string SelectedTour { get; set; } = "ZONA 3";
        public DateTime SelectedDate { get; set; } = DateTime.Today;
        public List<DateTime> AvailableDates { get; set; } = new List<DateTime>();
        public List<string> AvailableTours { get; set; } = new List<string>();
        public List<string> ActiveDraftTours { get; set; } = new List<string>();
        public List<string> AllZones { get; set; } = new List<string>();
        public bool IsTourDelivered { get; set; } = false;
        public List<CustomerGroupModel> Customers { get; set; } = new List<CustomerGroupModel>();
        public List<TourPickupModel> Pickups { get; set; } = new List<TourPickupModel>();

        public int TotalCustomers { get; set; }
        public int CompletedCustomers { get; set; }
        public int TotalOrderColli { get; set; }
        public int TotalColli { get; set; }
        public int LoadedColli { get; set; }
        public int RemainingColli { get; set; }
        public int OverallPercent { get; set; }
        public int ExcludedColli => TotalOrderColli - TotalColli;
        public int TotalPickups => Pickups.Count;
        public int PendingPickups => Pickups.Count(p => !p.IsCompleted);
        public int CompletedPickups => Pickups.Count(p => p.IsCompleted);

        // GESTIONE BOZZA & SCHERMATA PULITA
        public bool HasDraft { get; set; }
        public bool IsDraftLoaded { get; set; }
        public int DraftCustomerCount { get; set; }
        public int DraftOrderCount { get; set; }
        public int DraftColliCount { get; set; }
        public DateTime? DraftUpdatedAt { get; set; }
    }

    public class SavePartialOrderConfigRequest
    {
        public string TourCode { get; set; } = "";
        public string DeliveryDate { get; set; } = "";
        public string Customer { get; set; } = "";
        public string OrderCode { get; set; } = "";
        public bool IsPartial { get; set; }
        public List<string> ExcludedOprs { get; set; } = new List<string>();
        public List<string> IncludedBarcodes { get; set; } = new List<string>();
        public List<ItemBarcodeSimpleDto> AllItems { get; set; } = new List<ItemBarcodeSimpleDto>();
        public List<AccessoryItemDto> Accessories { get; set; } = new List<AccessoryItemDto>();
        public string? Notes { get; set; }
    }

    public class AccessoryItemDto
    {
        public string AccessoryCode { get; set; } = "";
        public string? OrderCode { get; set; }
        public string Description { get; set; } = "";
        public int Quantity { get; set; } = 1;
        public string Unit { get; set; } = "PZ";
        public bool IsIncluded { get; set; } = true;
        public string? Notes { get; set; }
    }

    public class ItemBarcodeSimpleDto
    {
        public string Barcode { get; set; } = "";
        public string Description { get; set; } = "";
    }

    public class LoadingPlanItemDto
    {
        public string Customer { get; set; }
        public string? OrderCode { get; set; }
        public int SequenceOrder { get; set; }
        public bool IsApproved { get; set; }
        public string Notes { get; set; }
    }

    public class SaveLoadingPlanRequest
    {
        public string TourCode { get; set; }
        public string DeliveryDate { get; set; }
        public List<LoadingPlanItemDto> Items { get; set; } = new List<LoadingPlanItemDto>();
    }

    public class ArchiveTourRequest
    {
        public string TourCode { get; set; } = "";
        public string DeliveryDate { get; set; } = "";
        public string? Notes { get; set; }
        public string? DriverName { get; set; }
    }

    public class CalendarDaySummaryDto
    {
        public string DeliveryDate { get; set; } = "";
        public string TourCode { get; set; } = "";
        public string Status { get; set; } = "Completato";
        public int TotalCustomers { get; set; }
        public int TotalOrders { get; set; }
        public int TotalColli { get; set; }
        public int LoadedColli { get; set; }
        public int TotalPickups { get; set; }
        public int CompletedPickups { get; set; }
        public string DriverName { get; set; } = "";
        public string Notes { get; set; } = "";
        public string ArchivedAt { get; set; } = "";
    }

    public class DayArchiveDetailsResponse
    {
        public string SelectedDate { get; set; } = "";
        public string FormattedDate { get; set; } = "";
        public List<TourArchiveCardDto> Tours { get; set; } = new List<TourArchiveCardDto>();
    }

    public class TourArchiveCardDto
    {
        public string TourCode { get; set; } = "";
        public string DeliveryDate { get; set; } = "";
        public string Status { get; set; } = "Completato";
        public int TotalCustomers { get; set; }
        public int TotalOrders { get; set; }
        public int TotalColli { get; set; }
        public int LoadedColli { get; set; }
        public int TotalPickups { get; set; }
        public int CompletedPickups { get; set; }
        public string DriverName { get; set; } = "";
        public string Notes { get; set; } = "";
        public string ArchivedAt { get; set; } = "";
        public string ArchivedBy { get; set; } = "Ufficio";
        public bool IsExplicitlyArchived { get; set; }
        public List<ArchiveCustomerGroupDto> Customers { get; set; } = new List<ArchiveCustomerGroupDto>();
        public List<ArchivePickupDetailDto> Pickups { get; set; } = new List<ArchivePickupDetailDto>();
    }

    public class ArchiveCustomerGroupDto
    {
        public string Customer { get; set; } = "";
        public string Destination { get; set; } = "";
        public string OrderCode { get; set; } = "";
        public int SequenceOrder { get; set; } = 1;
        public string Notes { get; set; } = "";
        public int TotalColli { get; set; }
        public int LoadedColli { get; set; }
        public List<ArchiveItemDetailDto> Items { get; set; } = new List<ArchiveItemDetailDto>();
    }

    public class ArchiveItemDetailDto
    {
        public string Customer { get; set; } = "";
        public string Destination { get; set; } = "";
        public string OrderCode { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string ItemCode { get; set; } = "";
        public string ItemDescription { get; set; } = "";
        public string Dimensions { get; set; } = "";
        public int Pieces { get; set; } = 1;
        public bool IsLoaded { get; set; }
        public string LoadedAt { get; set; } = "";
        public string DriverName { get; set; } = "";
        public int SequenceOrder { get; set; } = 1;
        public string Notes { get; set; } = "";
    }

    public class ArchivePickupDetailDto
    {
        public int Id { get; set; }
        public string Customer { get; set; } = "";
        public string OrderCode { get; set; } = "";
        public string Reason { get; set; } = "";
        public int Pieces { get; set; } = 1;
        public string ItemDescription { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string OfficeNotes { get; set; } = "";
        public string DriverNotes { get; set; } = "";
        public bool IsCompleted { get; set; }
        public string CompletedAt { get; set; } = "";
        public string CompletedBy { get; set; } = "";
        public string CreatedAt { get; set; } = "";
        public string CreatedBy { get; set; } = "Ufficio";
    }

    public class ConfirmTourDeliveryRequest
    {
        public string TourCode { get; set; } = "";
        public string? DeliveryDate { get; set; }
        public string? DriverName { get; set; }
        public string? Notes { get; set; }
    }

    public class ConfirmCustomerDeliveryRequest
    {
        public string TourCode { get; set; } = "";
        public string Customer { get; set; } = "";
        public string? OrderCode { get; set; }
        public string? DriverName { get; set; }
        public string? Notes { get; set; }
    }
}
