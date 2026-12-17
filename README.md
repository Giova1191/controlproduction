# 🏭 Production Hub — Manufacturing Execution System (MES)

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-0d6efd)](https://learn.microsoft.com/aspnet/core/)
[![WinForms](https://img.shields.io/badge/Desktop-Windows%20Forms-0078D6)](https://learn.microsoft.com/dotnet/desktop/winforms/)
[![SQL Server](https://img.shields.io/badge/Database-Microsoft%20SQL%20Server-CC2927?logo=microsoftsqlserver)](https://www.microsoft.com/sql-server)

**Production Hub** è una suite **MES (Manufacturing Execution System)** client-server progettata e sviluppata per il monitoraggio in tempo reale delle postazioni produttive, il tracciamento delle ore lavorate e delle pause, e la supervisione centralizzata dei reparti.

> **Nota per i Recruiter / Reviewer:**  
> Questo repository contiene una versione pubblica e sanitizzata di un sistema **realmente utilizzato in ambiente produttivo**. Tutte le stringhe di connessione, gli indirizzi server, i nomi dei database aziendali e le credenziali sono stati rimossi ed esclusi tramite `.gitignore`; sono inclusi file di esempio (`appsettings.example.json`, `DbConfig.example.cs`) e uno script di setup locale (`setup_test_db.ps1`) per testare l'intera suite su SQL Server LocalDB.

---

## 🎯 Obiettivo e Architettura

In contesti manifatturieri, avere visibilità immediata su quali macchine siano attive, in pausa o ferme — e calcolare con precisione il tempo netto di produzione — è fondamentale. La suite risolve il problema con un'architettura a due componenti collegati a un database **SQL Server** centralizzato:

```text
┌─────────────────────────────┐         ┌──────────────────────────────────┐
│   ProductionClient (WinForms)│         │   DashboardAdmin (ASP.NET MVC)   │
│   Postazioni in Officina    │         │   Console Web Supervisori        │
│   • Login operatore/macchina│         │   • Griglia stato Real-Time      │
│   • Stati Lavoro / Pausa    │         │   • Report & Export Excel/PDF    │
│   • Heartbeat & Auto-Update │         │   • Gestione Operatori/Postazioni│
└──────────────┬──────────────┘         └────────────────┬─────────────────┘
               │                                         │
               └──────────────► SQL Server ◄─────────────┘
                        (ADO.NET / SqlClient)
```

---

## ✨ Funzionalità Principali

### 🖥️ 1. Client Operatore (`ProductionClient` — C# WinForms)
Progettato per l'uso su PC industriali e touch/desktop in officina:
* **Accesso Rapido e Singola Istanza**: Selezione immediata di operatore e postazione; `Mutex` integrato per impedire aperture duplicate dell'applicativo.
* **Gestione Stati in Tempo Reale**: Interfaccia ad alta leggibilità (*In Lavorazione* / *In Pausa*) con cambio stato istantaneo e registrazione puntuale degli intervalli di pausa (`SessionPauses`).
* **Sicurezza e Auto-Logout**: Rilevamento automatico dell'inattività (configurabile da dashboard) con conto alla rovescia visivo di pre-avviso di 60 secondi prima della chiusura forzata della sessione.
* **Sblocco di Emergenza Offline**: Codice amministratore integrato per lo sblocco della postazione anche in assenza di rete o di connessione al database.
* **Telemetria & Auto-Update Silenzioso**: Invio periodico di heartbeat verso il server e aggiornamento automatico dell'eseguibile in background quando viene rilasciata una nuova versione.

### 📊 2. Console Web Supervisori (`DashboardAdmin` — ASP.NET Core 10 MVC)
Interfaccia web moderna (Tema Scuro / Chiaro, Glassmorphism, supporto PWA) pensata per responsabili di produzione e amministrazione:
* **Monitoraggio Real-Time (Flicker-Free)**: Griglia delle postazioni aggiornata tramite polling AJAX asincrono (frequenza configurabile da *Impostazioni*) con stato visivo immediato (*Attiva*, *In Pausa*, *Offline*).
* **Controllo Remoto Sessioni**: Possibilità per il supervisore di disconnettere da remoto una postazione rimasta attiva.
* **Reportistica Avanzata & Export**:
  * Filtri dinamici per intervallo date, operatore e postazione.
  * Calcolo automatico del **tempo netto lavorato**, delle ore complessive e visualizzazione dettagliata di ogni singola pausa (es. `14:10 - 14:15 (5m)`).
  * Esportazione istantanea in **Excel (`.xlsx`)** tramite `SheetJS` e in **PDF (`.pdf`)** tramite `jsPDF`.
* **Gestione Anagrafiche & Costi**: CRUD completo per operatori, postazioni, log aggiornamenti/changelog e modulo di calcolo costi prodotto.

---

## 🛠️ Stack Tecnologico

* **Backend & Web**: ASP.NET Core 10 MVC, C#, `Microsoft.Data.SqlClient` (ADO.NET)
* **Desktop Client**: .NET 10 Windows Forms (`net10.0-windows`)
* **Frontend**: Razor Views, Bootstrap 5, Vanilla CSS (Dark/Light theme), Chart.js, SheetJS, jsPDF
* **Database**: Microsoft SQL Server / SQL Server LocalDB
* **Automazione & Build**: PowerShell (`setup_test_db.ps1`, `IncrementVersion.ps1`), Batch (`Avvia_Tutto.bat`, `Pubblica_Client.bat`)

---

## 📂 Struttura del Repository

```text
controlproduction/
├── DashboardAdmin/                  # Applicazione Web ASP.NET Core MVC
│   ├── Controllers/                 # Home, Operators, Stations, Reports, ProductCost, Settings, Account
│   ├── Views/                       # Viste Razor e layout responsivo
│   ├── wwwroot/                     # Asset statici, icone, manifest PWA
│   └── appsettings.example.json     # Template di configurazione connessione DB
├── ProductionClient/                # Applicazione Desktop Windows Forms per operatori
│   ├── LoginForm.cs                 # Schermata login, check aggiornamenti e telemetria
│   ├── MainForm.cs                  # Gestione turno, pause, heartbeat e auto-logout
│   └── DbConfig.example.cs          # Template configurazione stringa di connessione e versione
├── doctutorial/                     # Manuale utente, guida sviluppatore e note di staging
├── setup_test_db.ps1                # Script PowerShell per creare e popolare il DB demo su LocalDB
├── Avvia_Tutto.bat                  # Avvio rapido locale di Dashboard + Client
└── README.md
```

---

## 🚀 Come Eseguire il Progetto in Locale

### Prerequisiti
* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* SQL Server o **SQL Server Express LocalDB** (incluso con Visual Studio)

### 1. Inizializza il Database Demo
Esegui lo script PowerShell incluso nella root per creare automaticamente il database `mes_demo`, le tabelle e alcuni dati di esempio:
```powershell
powershell -ExecutionPolicy Bypass -File .\setup_test_db.ps1
```

### 2. Configura le Connessioni Locali
Copia i file di esempio rimuovendo `.example` (entrambi i file finali sono già esclusi da Git tramite `.gitignore`):
* `DashboardAdmin/appsettings.example.json` → `DashboardAdmin/appsettings.json`
* `ProductionClient/DbConfig.example.cs` → `ProductionClient/DbConfig.cs`

*(I template puntano già a `(localdb)\MSSQLLocalDB` con database `mes_demo`).*

### 3. Avvia la Suite
Puoi avviare entrambi i progetti con lo script batch:
```bash
Avvia_Tutto.bat
```
Oppure avviare la sola dashboard web:
```bash
dotnet run --project DashboardAdmin/DashboardAdmin.csproj
```
Accesso demo predefinito alla dashboard: username `admin`, password `admin` (oppure gli operatori generati da `setup_test_db.ps1`).
