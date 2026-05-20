# 🏭 MES Application Suite - Controllo & Monitoraggio della Produzione

[![Framework](https://img.shields.io/badge/Framework-.NET%2010%20%7C%20WinForms%20%7C%20MVC-blue.svg)](https://dotnet.microsoft.com/)
[![Database](https://img.shields.io/badge/Database-SQL%20Server-red.svg)](https://www.microsoft.com/sql-server)
[![Design](https://img.shields.io/badge/Design-Glassmorphism%20%26%20Vanilla%20CSS-ff69b4.svg)]()
[![License](https://img.shields.io/badge/License-Proprietary%20%2F%20MIT-green.svg)]()

Una suite software **MES (Manufacturing Execution System)** aziendale e moderna, progettata per tracciare e ottimizzare in tempo reale i turni di lavoro, la produttività degli operatori e l'attività delle macchine in fabbrica.

La suite è composta da due applicazioni perfettamente integrate tramite un database SQL Server centralizzato:
1. **Production Client (Desktop)**: Un'applicazione leggera in Windows Forms (.NET 10) installata sui PC industriali delle postazioni di lavoro, utilizzata dagli operatori per loggarsi, dichiarare gli stati di produzione e registrare le pause in tempo reale.
2. **Dashboard Admin (Web)**: Una splendida console web in ASP.NET Core MVC con stile grafico *Glassmorphic* e supporto al *Tema Chiaro/Scuro*, che offre ai supervisori il monitoraggio in tempo reale degli operatori attivi, statistiche di produzione e reportistica avanzata esportabile in Excel e PDF.

---

## 🌟 Caratteristiche Principali

### 🖥️ Lato Operatore (Production Client)
* **Login Semplificato**: Selezione rapida del nome operatore e della macchina da un menu a tendina.
* **Gestione degli Stati in Tempo Reale**: Interfaccia a due stati (*In Lavorazione* / *In Pausa*) con cambio colore immediato per la massima chiarezza visiva in fabbrica.
* **Logout di Sicurezza Automatico**: Rilevamento di inattività con timer personalizzabile.
* **Pre-avviso Visivo**: Schermata rossa di conto alla rovescia di 60 secondi prima della disconnessione automatica, annullabile con un click.
* **Sblocco di Emergenza Offline (`2712`)**: Codice di sblocco integrato nell'interfaccia dell'operatore che **funziona sempre offline in totale assenza di rete internet o database**, garantendo la continuità lavorativa in officina.

### 📊 Lato Amministratore (Dashboard Web)
* **Monitoraggio Real-Time**: Griglia visiva con lo stato in tempo reale di tutte le postazioni (Verde = Attivo, Giallo = In Pausa, Grigio = Offline).
* **Forzatura della Sessione**: Controllo supervisore per sconnettere da remoto gli operatori che hanno dimenticato l'applicazione aperta a fine turno.
* **Frequenza di Aggiornamento Dinamica**: Scelta del tempo di auto-refresh della dashboard (3s, 5s, 10s, o Manuale) salvato localmente nel browser.
* **Tema Chiaro e Scuro Integrato**: Passaggio fluido a un tema chiaro ad altissimo contrasto per ambienti molto luminosi, con interfacce e pulsanti ottimizzati senza testi sovrapposti.
* **Aggiornamento Client Automatico**: Sistema intelligente che rileva se l'eseguibile sul server è più recente, registra il changelog e notifica le postazioni per l'aggiornamento automatico silenzioso.

### 📈 Reportistica & Analisi Telemetria
* **Filtri Dinamici Multi-Parametro**: Ricerca immediata dei dati storici per intervallo di date, singolo operatore o macchina.
* **Refresh Silenzioso dei Report**: Aggiornamento in-place dei dati in background senza sfarfallio dello schermo (flicker-free).
* **Riepilogo Totali**: Tabella che calcola le ore lavorative lorde, nette e le ore di inattività/pausa per ogni singolo dipendente.
* **Tracciamento Avanzato delle Pause**: Nel tab "Dettaglio Log", ogni pausa viene registrata singolarmente e mostrata in eleganti badge dorati che indicano l'ora di inizio, fine e la durata in minuti (es. `14:10 - 14:15 (5m)`).
* **Esportazione in Un Click**: Esportazione istantanea di qualsiasi tabella in formato **Excel (.xlsx)** e **PDF (.pdf)** con layout e colonne allineate.

---

## 🛠️ Stack Tecnologico

### 🖥️ Client Desktop
* **C# / Windows Forms** (.NET 10)
* **Microsoft.Data.SqlClient** (Accesso diretto e super leggero tramite ADO.NET a SQL Server per massimizzare le prestazioni industriali)

### 📊 Console Web
* **ASP.NET Core 10 MVC**
* **Vanilla CSS** con variabili HSL dinamiche per Glassmorphism e stili responsive
* **Chart.js** per grafici orari di produzione e tempi medi lavorati
* **Bootstrap 5** (Layout di base)
* **SheetJS (XLSX) & jsPDF** per la generazione di report pronti all'uso sul client browser

### 🗄️ Database
* **Microsoft SQL Server**

---

## 📂 Struttura del Progetto

```text
MES_System/
│
├── ProductionClient/        # Applicazione desktop per gli operatori in fabbrica (C# WinForms)
│   ├── DbConfig.cs          # Configurazione connessione database e tag versione
│   ├── LoginForm.cs         # Interfaccia login operatore
│   └── MainForm.cs          # Interfaccia di produzione (Lavorazione, Pausa, Logout automatico)
│
├── DashboardAdmin/          # Console web di amministrazione (ASP.NET Core MVC)
│   ├── Controllers/         # Logica dei report, gestione postazioni e impostazioni automatiche
│   ├── Views/               # Viste HTML/Razor per dashboard, reportistica e tema chiaro/scuro
│   └── wwwroot/             # Icone, stili e librerie JS per esportazioni Excel/PDF
│
├── doctutorial/             # Cartella documentazione ufficiale
│   ├── guida_sviluppatore.md # Guida tecnica per programmatori (manutenzione codice e release)
│   └── manuale_utente.md    # Manuale d'uso completo per operatori e clienti
│
├── Avvia_Tutto.bat          # Script batch per compilazione pulita e avvio contemporaneo della suite
└── README.md                # Questo file di presentazione
```

---

## 🚀 Installazione e Avvio Rapido

### 1. Prerequisiti
* .NET SDK 10 o superiore installato sul computer.
* Microsoft SQL Server configurato ed attivo.

### 2. Configurazione Database
Il sistema è progettato per essere **auto-installante**. 
1. Configura la stringa di connessione in [DbConfig.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/ProductionClient/DbConfig.cs) per il client e in `appsettings.json` per la dashboard web.
2. Al primo avvio della console Web, il sistema **esegue automaticamente le migrazioni**, creando le tabelle necessarie (`Sessions`, `Stations`, `Operators`, `Changelogs`, `SessionPauses`) e inserendo i dati predefiniti e le pause di prova.

### 3. Avvio della Suite
Per compilare ed avviare contemporaneamente il client operatore, il server web e aprire il browser dei supervisori, ti basta fare doppio click sul file di automazione situato nella radice del progetto:
```bash
./Avvia_Tutto.bat
```

---

## 📖 Documentazione Aggiuntiva
* Per istruzioni dettagliate su come fare manutenzione al codice o rilasciare una nuova versione del client desktop, consulta la [Guida dello Sviluppatore](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/doctutorial/guida_sviluppatore.md).
* Per comprendere a fondo l'utilizzo di ogni pulsante dell'applicazione o come leggere i grafici e le pause, consulta il [Manuale Utente Cliente](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/doctutorial/manuale_utente.md).

---

*Sviluppato con passione per l'efficienza industriale. MES System Suite è pronto a rendere smart la tua fabbrica.* 🚀
