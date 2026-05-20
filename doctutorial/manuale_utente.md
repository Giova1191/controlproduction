# 📖 Manuale Utente & Guida all'Utilizzo - Sistema MES

Benvenuto nel manuale d'uso ufficiale del **Sistema MES (Manufacturing Execution System)**. Questa guida è pensata per spiegare in modo chiaro e passo-passo il funzionamento dell'intero software, sia dal punto di vista dell'**Operatore** in officina che dell'**Amministratore/Supervisore** in ufficio.

---

## 🖥️ 1. Applicazione Operatore (Production Client)

Il client operatore è l'applicazione desktop installata sulle postazioni di lavoro in fabbrica. Serve a monitorare le ore di lavoro effettive e a rilevare i tempi di inattività.

### 🔑 A. Effettuare il Login (Inizio Turno)
1. All'avvio dell'applicazione compare la schermata di login.
2. L'operatore seleziona il proprio **Nome** dal menu a tendina.
3. Seleziona la **Postazione** fisica su cui sta lavorando (es. "TAGLIO LINDA").
4. Clicca sul pulsante grande **ACCEDI**.
5. Da questo momento la postazione risulta **ATTIVA** sulla dashboard e il sistema inizia a conteggiare il tempo di lavoro.

### ⏸️ B. Gestione degli Stati: Produzione e Pausa
Una volta loggato, lo schermo del client mostra due pulsanti principali al centro:
*🟢 IN LAVORAZIONE* e *🟡 IN PAUSA*.
* **In Lavorazione**: È lo stato predefinito all'accesso. Il sistema registra che la macchina sta producendo e l'operatore è attivo.
* **In Pausa**: Cliccando il pulsante giallo, l'operatore dichiara di essersi allontanato (es. pausa pranzo, manutenzione temporanea, ecc.).
  * Lo schermo diventa giallo-arancione con la scritta **IN PAUSA**.
  * Cliccando sul pulsante verde **RIPRENDI**, l'operatore dichiara di essere tornato operativo e il sistema chiude la pausa registrandone la durata esatta.

### 🚪 C. Effettuare il Logout (Fine Turno)
A fine giornata o in caso di cambio turno:
1. L'operatore preme il pulsante **SCOLLEGATI / LOGOUT** in basso.
2. Il sistema chiude in modo sicuro la sessione di lavoro, salvando il tempo totale netto ed eventuale pausa rimasta aperta.
3. Lo schermo torna alla schermata di Login, pronto per l'operatore successivo.

---

### 🛡️ D. Funzionalità di Sicurezza e Sospensione Automatica

Per evitare che una postazione rimanga loggata se l'operatore si dimentica di disconnettersi a fine giornata, il sistema è dotato di un meccanismo di sicurezza avanzato.

#### 🕒 Il Timer di Logout Automatico
* Se l'applicazione rileva che l'operatore non compie azioni al computer per il tempo impostato dall'amministratore (es. 480 minuti), fa scattare la procedura di disconnessione di sicurezza.
* **Pre-avviso di 1 Minuto**: Prima di chiudere la sessione, l'applicazione mostra un **grandissimo conto alla rovescia di 60 secondi** al centro dello schermo con sfondo rosso lampeggiante.
  * Se l'operatore è ancora presente, gli basta cliccare su un punto qualsiasi dello schermo o premere un tasto per annullare il timer e continuare a lavorare normalmente.
  * Se i 60 secondi scadono senza interazione, la sessione viene **chiusa forzatamente** e salvata con il motivo *"Scollegamento automatico per inattività"*.

#### 🔓 Il Codice Amministratore di Sblocco: `2712`
* Se l'applicazione si è bloccata sulla schermata di logout automatico o se è necessario sbloccare l'interfaccia dell'operatore, è possibile inserire il codice numerico **`2712`**.
* **Funzionamento Offline**: Questo codice di sblocco è integrato nativamente all'interno dell'applicazione operatore. **Funziona sempre, anche in totale assenza di rete internet o di collegamento al database sql server**, per garantire che gli operatori non rimangano mai bloccati a causa di un guasto di rete.

---

## 📊 2. Pannello di Controllo Amministratore (Admin Dashboard)

La dashboard amministrativa è un'applicazione web protetta ed elegante accessibile dal browser dei supervisori. Consente di monitorare in tempo reale l'intero stabilimento e consultare i report storici delle ore lavorate.

### 📡 A. Monitoraggio Real-Time delle Postazioni
La pagina principale (Dashboard) mostra una griglia con tutte le postazioni registrate nello stabilimento:
* **Postazione Verde (Attiva)**: Mostra il nome dell'operatore loggato, il computer da cui è connesso, l'orario di inizio e la scritta pulsante **🟢 IN PRODUZIONE**.
* **Postazione Gialla (In Pausa)**: Mostra i dettagli dell'operatore e la scritta **🟡 IN PAUSA**, indicando che la macchina è temporaneamente ferma.
* **Postazione Grigia (Disponibile / Offline)**: Indica che non c'è nessun operatore loggato su quella macchina.
* **❌ Forza Disconnessione**: In alto a destra di ogni postazione attiva è presente un'icona rossa a forma di `X`. Cliccandoci, l'amministratore può scollegare forzatamente l'operatore dal pannello (ad esempio se ha lasciato l'app aperta e se n'è andato a casa).

### ⚙️ B. Velocità di Aggiornamento della Dashboard
Nella sezione **Impostazioni** (accessibile dalla barra laterale sinistra), l'amministratore può selezionare la frequenza di aggiornamento automatico dei dati:
* **3, 5 o 10 Secondi**: I dati e i grafici della dashboard si aggiorneranno da soli in background.
* **Manuale**: I dati si aggiornano solo al caricamento o premendo il tasto rinfresca.

### 🎨 C. Tema Scuro (Dark Mode) e Tema Chiaro (Light Mode)
* In alto a destra è presente il tasto di **Cambio Tema**.
* **Tema Scuro**: È il tema predefinito, riposante per gli occhi in uffici con luci soffuse.
* **Tema Chiaro**: Uno stile pulito, bianco e grigio ad altissimo contrasto con ombreggiature moderne, ideale per uffici molto luminosi o per proiettare la dashboard su monitor industriali sotto luci forti.

---

### 📈 D. Storico e Reportistica Avanzata (Sezione Report)

Questa sezione consente di fare audit completi sul tempo di produzione effettivo e di esportare le tabelle per l'ufficio paghe o la pianificazione della produzione.

#### 🔍 Filtri Dinamici
Puoi filtrare lo storico inserendo:
* Un intervallo di date (**Da data** / **A data**).
* Un singolo **Operatore** dal menu a tendina.
* Una singola **Postazione** di lavoro.
Premendo *"Filtra"*, i dati si aggiornano all'istante **in background senza ricaricare la pagina (flicker-free)**, mantenendo la visualizzazione fluida.

#### 📊 Tab "Riepilogo Totali"
Mostra una tabella riassuntiva che raggruppa gli operatori e calcola per ciascuno:
* Le ore complessive lavorate nel periodo selezionato.
* Le ore totali in produzione effettiva.
* Le ore totali trascorse in pausa.

#### ⏸️ Tab "Dettaglio Log" (Novità Tracciamento Pause)
Mostra l'elenco cronologico di tutte le sessioni di accesso effettuate nel periodo selezionato.
* **Pause Rilevate**: In questa nuova colonna vengono visualizzati, per ciascun turno, tutti gli intervalli di pausa esatti effettuati dall'operatore.
  * Ogni intervallo è racchiuso in un elegante badge dorato che riporta: **Ora inizio pausa - Ora fine pausa (durata in minuti)** (es. `⏸️ 14:10 - 14:15 (5m)`).
  * In questo modo puoi vedere subito se l'operatore ha effettuato una sola pausa lunga o più pause brevi e a che ora si sono verificate.
* **Tempo Netto**: Calcola la durata totale della sessione sottratti gli intervalli di pausa rilevati.
* **Stato**: Riporta il motivo della disconnessione (es. *Logout manuale*, *Scollegamento automatico*, *Disconnesso da Supervisor*).

#### 📥 Esportazione Dati con un Click
In alto a destra sono presenti due pulsanti:
* **Esporta in Excel**: Genera istantaneamente un file `.xlsx` formattato contenente esattamente le righe e le colonne visualizzate a schermo (incluse le pause rilevate!).
* **Esporta in PDF**: Genera un documento stampabile ed elegante in formato `.pdf` pronto per essere inviato via email o archiviato.

---

## 🔄 3. Aggiornamenti Software Automatici

Il sistema MES si aggiorna da solo in modo trasparente e privo di intoppi:
1. Quando il programmatore rilascia una nuova versione del client, la deposita sul server.
2. Al primo accesso di una postazione di lavoro, il pannello web rileva che il client ha una versione precedente.
3. Sotto la colonna *"Versione App"* nella gestione postazioni compare un segnale giallo **Disponibile vX.X.X**.
4. Il client scarica l'aggiornamento in background in pochi secondi ed effettua l'allineamento automatico, senza che l'operatore debba fare alcuna installazione manuale o configurazione di rete.
