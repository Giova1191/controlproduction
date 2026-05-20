# 🧪 Guida Ambiente di Test (Staging) vs Produzione

Questa guida ti spiega come configurare un **Ambiente di Test** isolato per fare tutte le prove e le modifiche al codice che desideri **senza interrompere il lavoro degli operatori in fabbrica**, e come rilasciare in sicurezza le modifiche in **Produzione** una volta verificate.

---

## 🏗️ L'Architettura Consigliata

Per evitare qualsiasi tipo di interferenza, separiamo tre cose fondamentali:
1. **Il Database**: `operations` (Produzione) vs `operations_test` (Test).
2. **La Cartella degli Aggiornamenti**: `C:\MES_Update\` (Produzione) vs `C:\MES_Update_Test\` (Test).
3. **Le Connessioni nel Codice**: Configurate su Test mentre sviluppi, ripristinate su Produzione al rilascio.

---

## 🛠️ PARTE 1: Configurare l'Ambiente di Test (Per lo Sviluppo)

Segui questi passaggi per iniziare a fare prove in totale sicurezza:

### STEP 1: Crea il Database di Test
1. Apri **SQL Server Management Studio (SSMS)**.
2. Esegui questa query per creare il database di test vuoto:
   ```sql
   CREATE DATABASE operations_test;
   ```
*(Nota: Al primo avvio della Dashboard puntata sul nuovo db di test, le tabelle e i dati di prova verranno autogenerati dal codice!)*

### STEP 2: Cambia la Connessione nel Client desktop
* **File da modificare**: [DbConfig.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/ProductionClient/DbConfig.cs)
* **Cosa cambiare**: Modifica la stringa puntando a `Database=operations_test`:
  ```csharp
  // TEST:
  public static string ConnectionString = "Server=LUIGISCUPOLA-VE;Database=operations_test;User Id=g.diluca;Password=Giovanni_25;TrustServerCertificate=True;";
  
  // PRODUZIONE (Commentata durante i test):
  // public static string ConnectionString = "Server=LUIGISCUPOLA-VE;Database=operations;User Id=g.diluca;Password=Giovanni_25;TrustServerCertificate=True;";
  ```

### STEP 3: Cambia la Connessione nel Pannello Web (Dashboard)
Devi allineare i due punti in cui è presente la stringa:
1. **File 1**: [appsettings.json](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/appsettings.json)
   * Modifica `Initial Catalog=operations;` in `Initial Catalog=operations_test;` alla riga 10.
2. **File 2**: [ReportsController.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Controllers/ReportsController.cs)
   * Alla riga 38, imposta `Database=operations_test;` anziché `Database=operations;`.

### STEP 4: Cambia la Cartella di Update del Server (Opzionale)
Se modifichi il codice del client e vuoi testare anche il funzionamento degli aggiornamenti automatici in isolamento:
* **File da modificare**: [StationsController.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Controllers/StationsController.cs) (riga 205) e [SettingsController.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Controllers/SettingsController.cs) (riga 140):
  * Cambia il percorso `C:\MES_Update\ProductionClient.exe` in `C:\MES_Update_Test\ProductionClient.exe`.
  * Crea la cartella `C:\MES_Update_Test` sul tuo computer.

> [!TIP]
> Ora puoi avviare la suite tramite `Avvia_Tutto.bat`. Qualsiasi operazione effettuerai (login, pause, logout, modifiche impostazioni) rimarrà **isolata nel database di test**, lasciando gli operatori reali liberi di lavorare senza alcun rallentamento o interferenza!

---

## 🚀 PARTE 2: Rilasciare in Produzione (Una volta finiti i test)

Dopo aver completato e verificato le tue modifiche nel database di test, segui questa procedura ordinata per pubblicare l'aggiornamento in Produzione:

### STEP 1: Incrementa la Versione del Codice
1. In [DbConfig.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/ProductionClient/DbConfig.cs) imposta la nuova versione (es. `AppVersion = "v2.1.0"`).
2. In [ProductionClient.csproj](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/ProductionClient/ProductionClient.csproj) imposta la stessa versione (es. `<Version>2.1.0</Version>`).

### STEP 2: Ripristina i puntamenti a Produzione nel Client
* In [DbConfig.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/ProductionClient/DbConfig.cs) scommenta la stringa di produzione puntando a `Database=operations` e commenta quella di test.

### STEP 3: Compila il Client Definitivo
Apri il terminale del progetto ed esegui la build di rilascio:
```bash
dotnet build ProductionClient/ProductionClient.csproj -c Release
```

### STEP 4: Ripristina i puntamenti a Produzione nel Server Web
1. In [appsettings.json](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/appsettings.json), imposta nuovamente `Initial Catalog=operations;`.
2. In [ReportsController.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Controllers/ReportsController.cs), rimetti `Database=operations;`.
3. In [StationsController.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Controllers/StationsController.cs) e [SettingsController.cs](file:///c:/Users/Giovanni.diluca/.gemini/antigravity/scratch/MES_System/DashboardAdmin/Controllers/SettingsController.cs) assicurati che il percorso punti a `C:\MES_Update\ProductionClient.exe`.

### STEP 5: Deposita l'Aggiornamento sul Server
Prendi il file `ProductionClient.exe` appena compilato nella cartella `bin\Release\net10.0-windows\` del tuo client e copialo nella cartella di produzione del server:
`C:\MES_Update\ProductionClient.exe`

---

## 🔒 Regole d'Oro per Evitare Errori
> [!IMPORTANT]
> 1. **Non testare mai in Produzione**: Anche una semplice modifica ad una query SQL può rallentare o bloccare temporaneamente le tabelle, interrompendo la tracciabilità degli operatori attivi.
> 2. **Controlla due volte le Stringhe prima di compilare**: Prima di spostare l'eseguibile compilato in `C:\MES_Update`, assicurati al 100% che in `DbConfig.cs` la stringa attiva sia quella di Produzione (`Database=operations`).
> 3. **Conserva i backup**: Prima di apportare grandi modifiche strutturali al database di test, esegui sempre un commit git di sicurezza con `git add .` e `git commit -m "messaggio"`. In questo modo potrai tornare indietro all'istante in caso di problemi!
