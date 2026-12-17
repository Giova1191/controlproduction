# Setup Database Locale per Test MES
Write-Host "Avvio istanza SQL LocalDB..." -ForegroundColor Cyan
sqllocaldb start MSSQLLocalDB

Add-Type -AssemblyName "System.Data"

$masterConnStr = "Server=(localdb)\MSSQLLocalDB;Integrated Security=True;TrustServerCertificate=True;"
$dbConnStr = "Server=(localdb)\MSSQLLocalDB;Database=mes_demo;Integrated Security=True;TrustServerCertificate=True;"

# 1. Creazione Database mes_demo se non esiste
Write-Host "Verifica esistenza database mes_demo..." -ForegroundColor Cyan
$connMaster = New-Object System.Data.SqlClient.SqlConnection($masterConnStr)
$connMaster.Open()
$cmdCreateDb = $connMaster.CreateCommand()
$cmdCreateDb.CommandText = @"
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'mes_demo')
BEGIN
    CREATE DATABASE mes_demo;
END
"@
$cmdCreateDb.ExecuteNonQuery() | Out-Null
$connMaster.Close()
Write-Host "Database mes_demo pronto." -ForegroundColor Green

# 2. Connessione a mes_demo e creazione tabelle
Write-Host "Creazione schema tabelle..." -ForegroundColor Cyan
$conn = New-Object System.Data.SqlClient.SqlConnection($dbConnStr)
$conn.Open()

$schemaSql = @"
-- 1. Tabella Operators
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Operators')
BEGIN
    CREATE TABLE Operators (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        FirstName NVARCHAR(100) NULL,
        LastName NVARCHAR(100) NULL,
        Username NVARCHAR(50) NULL,
        BadgeCode NVARCHAR(50) NOT NULL,
        PasswordHash NVARCHAR(255) NULL,
        Role NVARCHAR(50) NOT NULL,
        Active BIT DEFAULT 1
    );
END

-- 2. Tabella Stations
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Stations')
BEGIN
    CREATE TABLE Stations (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Department NVARCHAR(100) NULL,
        PcName NVARCHAR(100) NULL,
        Version VARCHAR(50) NULL,
        LastActivity DATETIME NULL,
        IsActive BIT DEFAULT 1,
        AutoLogoutMinutes INT DEFAULT 480,
        UpdatePending BIT DEFAULT 0
    );
END

-- 3. Tabella Sessions
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Sessions')
BEGIN
    CREATE TABLE Sessions (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        OperatorId INT NOT NULL,
        LoginTime DATETIME NOT NULL,
        LogoutTime DATETIME NULL,
        Status NVARCHAR(50) NOT NULL,
        Station NVARCHAR(100) NULL,
        PcName NVARCHAR(100) NULL,
        ReasonLogout NVARCHAR(255) NULL
    );
END

-- 4. Tabella SessionPauses
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'SessionPauses')
BEGIN
    CREATE TABLE SessionPauses (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        SessionId INT NOT NULL,
        PauseStart DATETIME NOT NULL,
        PauseEnd DATETIME NULL,
        Reason NVARCHAR(100) NULL
    );
END

-- 5. Tabella Changelogs
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Changelogs')
BEGIN
    CREATE TABLE Changelogs (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Version VARCHAR(50) NOT NULL,
        ReleaseDate DATETIME DEFAULT GETDATE(),
        Category VARCHAR(50) NOT NULL,
        Description NVARCHAR(MAX) NOT NULL,
        Details NVARCHAR(MAX) NULL
    );
END

-- 6. Tabella UpdateLogs
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'UpdateLogs')
BEGIN
    CREATE TABLE UpdateLogs (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        StationId INT NOT NULL,
        StationName NVARCHAR(100) NOT NULL,
        OldVersion VARCHAR(50) NOT NULL,
        NewVersion VARCHAR(50) NOT NULL,
        LogDate DATETIME DEFAULT GETDATE(),
        Description NVARCHAR(MAX) NULL,
        Status VARCHAR(50) NOT NULL
    );
END

-- 7. Tabella ProductionOrders (Ordini di Produzione)
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ProductionOrders')
BEGIN
    CREATE TABLE ProductionOrders (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        OrderCode NVARCHAR(50) NOT NULL,
        Customer NVARCHAR(150) NOT NULL,
        Description NVARCHAR(255) NOT NULL,
        Quantity INT NOT NULL DEFAULT 1,
        CompletedQuantity INT NOT NULL DEFAULT 0,
        Department NVARCHAR(100) NULL,
        AssignedStation NVARCHAR(100) NULL,
        Priority NVARCHAR(50) NOT NULL DEFAULT 'Normale',
        Status NVARCHAR(50) NOT NULL DEFAULT 'Pianificato',
        TargetDate DATETIME NULL,
        StartDate DATETIME NULL,
        CompletedDate DATETIME NULL,
        Notes NVARCHAR(MAX) NULL,
        TotalAmount DECIMAL(18, 2) NOT NULL DEFAULT 0,
        DepositAmount DECIMAL(18, 2) NOT NULL DEFAULT 0,
        PaymentStatus NVARCHAR(50) NOT NULL DEFAULT 'Sospeso',
        PaymentMethod NVARCHAR(50) NOT NULL DEFAULT 'Contanti',
        PaidDate DATETIME NULL,
        PaymentNotes NVARCHAR(255) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
    );
END

-- Verifica colonna CustomerRef in ProductionOrders
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('ProductionOrders') AND name = 'CustomerRef')
BEGIN
    ALTER TABLE ProductionOrders ADD CustomerRef NVARCHAR(100) NULL;
END

-- 8. Tabella ProductionOrderLines (Righe Ordine in parallelo a Business Central)
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ProductionOrderLines')
BEGIN
    CREATE TABLE ProductionOrderLines (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        OrderId INT NOT NULL,
        LineNumber INT NOT NULL DEFAULT 10000,
        ItemType NVARCHAR(50) NOT NULL DEFAULT 'Articolo',
        ItemCode NVARCHAR(100) NOT NULL,
        Description NVARCHAR(255) NOT NULL,
        ItemCategory NVARCHAR(50) NULL,
        VariantCode NVARCHAR(50) NULL,
        VariantDescription NVARCHAR(255) NULL,
        VariantConfigKey NVARCHAR(MAX) NULL,
        LocationCode NVARCHAR(50) NULL DEFAULT 'MYSYSTEM',
        
        -- Misure Tecniche e Dimensioni (mm)
        WidthMm DECIMAL(18,2) NOT NULL DEFAULT 0,
        HeightMm DECIMAL(18,2) NOT NULL DEFAULT 0,
        TotalWidthMm DECIMAL(18,2) NOT NULL DEFAULT 0,
        TotalHeightMm DECIMAL(18,2) NOT NULL DEFAULT 0,
        LengthMm DECIMAL(18,2) NOT NULL DEFAULT 0,
        Pieces INT NOT NULL DEFAULT 1,
        UnitMeasure NVARCHAR(20) NOT NULL DEFAULT 'MQ',
        UnitMeasureQty DECIMAL(18,2) NOT NULL DEFAULT 0,
        MinBillable DECIMAL(18,2) NOT NULL DEFAULT 0,
        Quantity DECIMAL(18,2) NOT NULL DEFAULT 1,
        
        -- Limiti Dimensionali
        MinWidth DECIMAL(18,2) NULL DEFAULT 0,
        MaxWidth DECIMAL(18,2) NULL DEFAULT 1500,
        MinHeight DECIMAL(18,2) NULL DEFAULT 600,
        
        -- Business Central: Distinta Base e Ciclo di Lavorazione
        DibaVersion NVARCHAR(100) NULL,
        RoutingVersion NVARCHAR(100) NULL,
        
        -- Prezzi, Sconti, IVA e Contabilità
        UnitPrice DECIMAL(18,2) NOT NULL DEFAULT 0,
        DiscountPercent DECIMAL(18,2) NOT NULL DEFAULT 0,
        LineAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
        VatRate DECIMAL(18,2) NOT NULL DEFAULT 22,
        AccountNumber NVARCHAR(50) NULL DEFAULT '70.01.01',
        CustomerRef NVARCHAR(100) NULL,
        
        -- Stato Avanzamento Riga
        CompletedPieces INT NOT NULL DEFAULT 0,
        Notes NVARCHAR(MAX) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_ProductionOrderLines_ProductionOrders FOREIGN KEY (OrderId) REFERENCES ProductionOrders(Id) ON DELETE CASCADE
    );
END
"@

$cmdSchema = $conn.CreateCommand()
$cmdSchema.CommandText = $schemaSql
$cmdSchema.ExecuteNonQuery() | Out-Null
Write-Host "Tabelle create con successo." -ForegroundColor Green

# 3. Seed Dati Iniziali
Write-Host "Popolamento dati di test..." -ForegroundColor Cyan
$pcName = [System.Environment]::MachineName

$seedSql = @"
-- Operatore Admin e Test
IF NOT EXISTS (SELECT * FROM Operators WHERE Username = 'admin')
BEGIN
    INSERT INTO Operators (Name, FirstName, LastName, Username, BadgeCode, PasswordHash, Role, Active)
    VALUES ('Administrator', 'Super', 'Admin', 'admin', '000', 'admin', 'Supervisor', 1);
END

IF NOT EXISTS (SELECT * FROM Operators WHERE BadgeCode = '001')
BEGIN
    INSERT INTO Operators (Name, FirstName, LastName, Username, BadgeCode, PasswordHash, Role, Active)
    VALUES ('Mario Rossi', 'Mario', 'Rossi', 'mario', '001', '0101', 'Operator', 1);
END

IF NOT EXISTS (SELECT * FROM Operators WHERE BadgeCode = '002')
BEGIN
    INSERT INTO Operators (Name, FirstName, LastName, Username, BadgeCode, PasswordHash, Role, Active)
    VALUES ('Luigi Bianchi', 'Luigi', 'Bianchi', 'luigi', '002', '0101', 'Supervisor', 1);
END

-- Postazione PC Locale ($pcName)
IF NOT EXISTS (SELECT * FROM Stations WHERE PcName = '$pcName')
BEGIN
    INSERT INTO Stations (Name, Department, PcName, Version, LastActivity, IsActive, AutoLogoutMinutes, UpdatePending)
    VALUES ('Postazione Sviluppo 1', 'Officina', '$pcName', 'v2.1.0-dev', GETDATE(), 1, 480, 0);
END
ELSE
BEGIN
    UPDATE Stations SET IsActive = 1, Version = 'v2.1.0-dev', LastActivity = GETDATE() WHERE PcName = '$pcName';
END

-- Changelogs Demo
IF NOT EXISTS (SELECT * FROM Changelogs WHERE Version = 'v2.1.0')
BEGIN
    INSERT INTO Changelogs (Version, ReleaseDate, Category, Description, Details) VALUES 
    ('v2.0.0', '2026-05-10 09:00:00', 'Core', 'Lancio iniziale della suite MES 4.0', 'Architettura client-server; Gestione postazioni centralizzata'),
    ('v2.1.0', '2026-05-20 15:00:00', 'Dashboard', 'Dashboard Realtime Flicker-Free e Reportistica', 'Aggiornamenti AJAX asincroni; Esportazione Excel e PDF'),
    ('v2.1.0-dev', GETDATE(), 'Test', 'Ambiente di sviluppo locale configurato', 'Ambiente isolato su SQL LocalDB per nuovi sviluppi');
END

-- Sessioni demo storiche per popolare i grafici e i report
IF NOT EXISTS (SELECT * FROM Sessions)
BEGIN
    DECLARE @opId INT;
    SELECT TOP 1 @opId = Id FROM Operators WHERE BadgeCode = '001';

    INSERT INTO Sessions (OperatorId, LoginTime, LogoutTime, Status, Station, PcName, ReasonLogout)
    VALUES 
    (@opId, DATEADD(hour, -4, GETDATE()), DATEADD(minute, -30, GETDATE()), 'Logout', 'Postazione Sviluppo 1', '$pcName', 'Termine Turno'),
    (@opId, DATEADD(day, -1, GETDATE()), DATEADD(hour, 4, DATEADD(day, -1, GETDATE())), 'Logout', 'Postazione Sviluppo 1', '$pcName', 'Fine Giornata');

    DECLARE @sessId INT = SCOPE_IDENTITY();
    INSERT INTO SessionPauses (SessionId, PauseStart, PauseEnd, Reason)
    VALUES (@sessId, DATEADD(minute, 60, DATEADD(day, -1, GETDATE())), DATEADD(minute, 75, DATEADD(day, -1, GETDATE())), 'Pausa Caffè');
END

-- Ordini di Produzione Demo
IF NOT EXISTS (SELECT * FROM ProductionOrders)
BEGIN
    INSERT INTO ProductionOrders (OrderCode, Customer, Description, Quantity, CompletedQuantity, Department, AssignedStation, Priority, Status, TargetDate, StartDate, Notes, CreatedAt)
    VALUES 
    ('ODP-2026-001', 'Infissi Rossi Srl', 'Zanzariera Mod. Plissè Silver 120x220', 25, 10, 'Officina', 'Postazione Sviluppo 1', 'Alta', 'In Lavorazione', DATEADD(day, 2, GETDATE()), DATEADD(hour, -5, GETDATE()), 'Profili alluminio pretagliati a misura', GETDATE()),
    ('ODP-2026-002', 'Serramenti Bianchi Spa', 'Rullo Avvolgibile Coibentato 140x240', 50, 0, 'Officina', 'Postazione Sviluppo 1', 'Urgente', 'Pianificato', DATEADD(day, 1, GETDATE()), NULL, 'Consegna tassativa entro 24h', GETDATE()),
    ('ODP-2026-003', 'Edilizia Moderna', 'Guarnizioni di Tenuta EPDM 50m', 10, 10, 'Officina', 'Postazione Sviluppo 1', 'Normale', 'Completato', DATEADD(day, -1, GETDATE()), DATEADD(day, -2, GETDATE()), 'Collaudo superato con successo', DATEADD(day, -2, GETDATE()));
END

"@

$cmdSeed = $conn.CreateCommand()
$cmdSeed.CommandText = $seedSql
$cmdSeed.ExecuteNonQuery() | Out-Null

$conn.Close()
Write-Host "Database mes_demo pronto e popolato con successo!" -ForegroundColor Green
