# 📘 Guida per lo Sviluppatore - Architettura & Manutenzione MES

Questa guida tecnica è scritta appositamente per te (developer) per consentirti di mettere le mani sul codice in totale autonomia domani, sapendo esattamente **cosa cambiare, in quale file, in quale riga e in quale cartella**.

---

## 🚀 1. Come Pubblicare un Nuovo Aggiornamento (Release)
Quando desideri apportare modifiche al client operatore e fare in modo che tutte le postazioni si aggiornino da sole in tempo reale:

### STEP 1: Incrementa la versione nel codice del Client
* **File da modificare**: [DbConfig.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/ProductionClient/DbConfig.cs)
* **Cosa cambiare**: Modifica la stringa della versione alla riga 8:
  ```csharp
  public static string AppVersion = "v2.0.9"; // <-- Cambia es. in "v2.1.0"
  ```

### STEP 2: Allinea la versione fisica dell'eseguibile
* **File da modificare**: [ProductionClient.csproj](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/ProductionClient/ProductionClient.csproj)
* **Cosa cambiare**: Aggiorna i metadati del compilatore all'interno del blocco `<PropertyGroup>` alla riga 10:
  ```xml
  <Version>2.0.9</Version>          <!-- <-- Cambia in "2.1.0" -->
  <AssemblyVersion>2.0.9.0</AssemblyVersion> <!-- <-- Cambia in "2.1.0.0" -->
  <FileVersion>2.0.9.0</FileVersion>     <!-- <-- Cambia in "2.1.0.0" -->
  ```

### STEP 3: Compila il Client
Apri il terminale nella cartella principale del progetto ed esegui:
```bash
dotnet build ProductionClient/ProductionClient.csproj -c Debug
```
*(Se preferisci la versione di produzione ottimizzata, usa `-c Release`)*.

### STEP 4: Copia il file compilato sul Server
Prendi il file appena generato in:
`ProductionClient\bin\Debug\net10.0-windows\ProductionClient.exe`
e incollalo sovrascrivendolo nella cartella di update del server:
`C:\MES_Update\ProductionClient.exe`

> [!NOTE]
> Il server (pannello web) si accorgerà **in automatico** del cambio di versione, registrerà la nuova versione nella tabella `Changelogs` del database e invierà un comando di auto-aggiornamento silenzioso a tutti i client attivi! Non devi toccare nient'altro!

---

## 🎨 2. Gestione del Tema Chiaro e Stili Grafici
Se in futuro vuoi cambiare un colore, un bordo o sistemare la visibilità di un elemento nel Tema Chiaro:

* **File da modificare**: [_Layout.cshtml](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Views/Shared/_Layout.cshtml)
* **Dove andare**: Cerca la sezione denominata `LIGHT THEME OVERRIDES` (riga 94).
* **Come intervenire**:
  Tutte le classi che hanno davanti il selettore `.light-theme` si applicano **solo** quando l'utente attiva il tema chiaro.
  * Esempio: se vuoi cambiare lo sfondo della dashboard in tema chiaro, modifica la riga 105:
    ```css
    .light-theme .mes-dashboard {
        background-color: #f3f4f6 !important; /* Metti il tuo colore chiaro preferito */
    }
    ```
  * Se vuoi modificare i testi delle Tab nei report, vai alla riga 213:
    ```css
    .light-theme .nav-tabs .nav-link {
        color: #4b5563 !important; /* Colore scuro dei testi delle tab in tema chiaro */
    }
    ```

---

## ⏱️ 3. Frequenza di Aggiornamento (Refresh Rate)
La frequenza con cui la dashboard principale e la pagina dei report si aggiornano da sole in background senza sfarfallio.

### Le Opzioni disponibili nel Menu Impostazioni
* **File da modificare**: [Index.cshtml (Settings)](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Views/Settings/Index.cshtml)
* **Dove andare**: Alla riga 25 trovi la select delle impostazioni del timer:
  ```html
  <select id="refreshRateSelect" ...>
      <option value="3000">3 Secondi (Consigliato)</option>
      <option value="5000">5 Secondi</option>
      ...
  </select>
  ```

### Il loop AJAX nella Dashboard Principale
* **File da modificare**: [Index.cshtml (Home)](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Views/Home/Index.cshtml)
* **Dove andare**: Riga 385. Trovi il timer che esegue `updateRealtimeDashboard`:
  ```javascript
  var refreshInterval = parseInt(localStorage.getItem('refreshRate'));
  ```

### Il loop AJAX nella Pagina Report
* **File da modificare**: [Index.cshtml (Reports)](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Views/Reports/Index.cshtml)
* **Dove andare**: Riga 195. Trovi la funzione `updateReportsData()` che scarica l'HTML in-place in background e lo inserisce senza sfarfallio.

---

## ⏸️ 4. Logica delle Pause (Tracciamento e Visualizzazione)
Se vuoi cambiare il modo in cui vengono calcolati i tempi di pausa o dove vengono mostrate:

### Nel Client Operatore (Scrittura sul Database)
* **File da modificare**: [MainForm.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/ProductionClient/MainForm.cs)
* **Dove andare**:
  * Riga 371 (`UpdateSessionStatus`): Gestisce l'apertura e la chiusura degli intervalli di pausa nella tabella `SessionPauses` quando l'operatore preme **PAUSA** o **RIPRENDI**.
  * Riga 391 (`CloseSession`): Chiude forzatamente qualsiasi pausa rimasta aperta quando l'operatore fa il logout.

### Nel Controller Web (Lettura dal Database)
* **File da modificare**: [ReportsController.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Controllers/ReportsController.cs)
* **Dove andare**:
  * Riga 11: Definizione del modello `PauseIntervalModel` (calcolo durata intervallo e formattazione testo).
  * Riga 43: Query SQL per caricare tutte le pause associate alle sessioni visualizzate.
  * Riga 91 (`EnsureSessionPausesTable`): Contiene la query di migrazione automatica che genera la tabella `SessionPauses` sul database SQL Server se mancante.

### Nella Vista Report (Rendering grafico)
* **File da modificare**: [Index.cshtml (Reports)](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Views/Reports/Index.cshtml)
* **Dove andare**: Riga 118. Qui trovi il ciclo `@foreach` che genera i bellissimi badge dorati delle pause:
  ```html
  <span class="badge bg-warning-soft text-warning ...">
      <i class="bi bi-pause-fill me-1"></i>@p.FormattedInterval
  </span>
  ```

---

> [!TIP]
> **Consiglio per il futuro**: Per qualsiasi modifica estetica globale, lavora sempre su `_Layout.cshtml`. Se invece devi fare manutenzione del database o del funzionamento del client desktop, fai riferimento a `DbConfig.cs` e `MainForm.cs`. Buon codice! 🚀
