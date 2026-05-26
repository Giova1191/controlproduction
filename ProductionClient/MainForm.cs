using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace ProductionClient
{
    public partial class MainForm : Form, IMessageFilter
    {
        private System.Windows.Forms.Timer idleTimer;
        private System.Windows.Forms.Timer runtimeTimer;
        private System.Windows.Forms.Timer checkCommandTimer;
        private System.Diagnostics.Stopwatch productionStopwatch;
        private int idleTimeoutSeconds = 300;
        private int currentIdleTime = 0;
        private bool isLoggingOut = false;
        private bool canClose = false;
        private bool isMiniMode = false;
        private bool isVertical = true;
        private float currentScale = 0.95f; 
        
        private Button? btnStop;
        private Button? btnToggleOrientation;
        private Button? btnEnlarge;
        private Button? btnShrink;
        
        private bool dragging = false;
        private Point dragCursorPoint;
        private Point dragFormPoint;

        private int operatorId;
        private string operatorName;
        private int currentSessionId = 0;
        private int stationId = 0;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        private static uint GetIdleTime()
        {
            LASTINPUTINFO lastInputInfo = new LASTINPUTINFO();
            lastInputInfo.cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf(lastInputInfo);
            lastInputInfo.dwTime = 0;
            uint envTicks = (uint)Environment.TickCount;
            if (GetLastInputInfo(ref lastInputInfo))
            {
                return envTicks - lastInputInfo.dwTime;
            }
            return 0;
        }

        private static LowLevelKeyboardProc _proc = HookCallback;
        private static IntPtr _hookID = IntPtr.Zero;
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;

        public MainForm(int opId, string opName, string opRole, string statName)
        {
            InitializeComponent();
            this.operatorId = opId;
            this.operatorName = opName;
            lblOperatorName.Text = opName.ToUpper();
            lblStation.Text = statName;

            Application.AddMessageFilter(this);
            
            idleTimer = new System.Windows.Forms.Timer();
            idleTimer.Interval = 1000;
            idleTimer.Tick += IdleTimer_Tick;

            runtimeTimer = new System.Windows.Forms.Timer();
            runtimeTimer.Interval = 100;
            runtimeTimer.Tick += RuntimeTimer_Tick;
            productionStopwatch = new System.Diagnostics.Stopwatch();

            checkCommandTimer = new System.Windows.Forms.Timer();
            checkCommandTimer.Interval = 5000;
            checkCommandTimer.Tick += CheckCommandTimer_Tick;

            SetupAdditionalUI();
            EnableDragging(pnlContent);
        }

        private void SetupAdditionalUI()
        {
            btnStop = CreateModernButton("FINE", Color.FromArgb(231, 76, 60));
            btnStop.Click += btnStop_Click;
            pnlContent.Controls.Add(btnStop);
        }

        private Button CreateModernButton(string text, Color backColor)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.BackColor = backColor;
            btn.ForeColor = Color.White;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Font = new Font("Segoe UI Semibold", 10f);
            btn.Visible = false;
            return btn;
        }

        private void EnableDragging(Control ctrl)
        {
            ctrl.MouseDown += (s, e) => {
                if (isMiniMode && e.Button == MouseButtons.Left) {
                    dragging = true;
                    dragCursorPoint = Cursor.Position;
                    dragFormPoint = this.Location;
                }
            };
            ctrl.MouseMove += (s, e) => {
                if (dragging) {
                    Point dif = Point.Subtract(Cursor.Position, new Size(dragCursorPoint));
                    this.Location = Point.Add(dragFormPoint, new Size(dif));
                }
            };
            ctrl.MouseUp += (s, e) => { dragging = false; };
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            idleTimer.Start();
            _hookID = SetHook(_proc);
            CreateSession();
        }

        private void CreateSession()
        {
            try
            {
                    // Leggi il vero nome del PC
                    string pcName = Environment.MachineName;
                    
                    // Imposta il nome PC come nome postazione di default
                    string stationName = pcName;

                    using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                    {
                        conn.Open();

                    // 0. Chiudi eventuali sessioni rimaste appese su questa postazione/PC
                    string closeOldQuery = "UPDATE Sessions SET LogoutTime = GETDATE(), Status = 'Recuperata' WHERE (Station = @st OR PcName = @pc) AND LogoutTime IS NULL";
                    using (SqlCommand cCmd = new SqlCommand(closeOldQuery, conn))
                    {
                        cCmd.Parameters.AddWithValue("@st", stationName);
                        cCmd.Parameters.AddWithValue("@pc", pcName);
                        cCmd.ExecuteNonQuery();
                    }

                        // Cerca se questo PC ha un nome "logico" assegnato (es. Taglio Laser 1)
                        string findStationQuery = "SELECT Id, Name, AutoLogoutMinutes FROM Stations WHERE PcName = @pc AND IsActive = 1";
                        using (SqlCommand fCmd = new SqlCommand(findStationQuery, conn))
                        {
                            fCmd.Parameters.AddWithValue("@pc", pcName);
                            using (SqlDataReader reader = fCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    stationId = reader.GetInt32(0);
                                    stationName = reader.GetString(1);
                                    int minutes = reader.IsDBNull(2) ? 5 : reader.GetInt32(2);
                                    if (minutes > 0)
                                    {
                                        idleTimeoutSeconds = minutes * 60;
                                    }
                                }
                            }
                        }

                        // Aggiorna l'etichetta a video con il vero nome PC o la postazione mappata
                        lblStation.Invoke((MethodInvoker)delegate { lblStation.Text = stationName.ToUpper(); });

                        string query = "INSERT INTO Sessions (OperatorId, LoginTime, Status, Station, PcName) OUTPUT INSERTED.Id VALUES (@opId, @loginTime, @status, @station, @pcName)";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@opId", operatorId);
                            cmd.Parameters.AddWithValue("@loginTime", DateTime.Now);
                            cmd.Parameters.AddWithValue("@status", "Logged In");
                            cmd.Parameters.AddWithValue("@station", stationName);
                            cmd.Parameters.AddWithValue("@pcName", pcName);
                            currentSessionId = (int)cmd.ExecuteScalar();
                            checkCommandTimer.Start();

                            // Aggiorna l'attività immediatamente
                            if (stationId > 0)
                            {
                                string hbQuery = "UPDATE Stations SET LastActivity = GETDATE(), Version = @ver WHERE Id = @sid";
                                using (SqlCommand hbCmd = new SqlCommand(hbQuery, conn))
                                {
                                    hbCmd.Parameters.AddWithValue("@sid", stationId);
                                    hbCmd.Parameters.AddWithValue("@ver", DbConfig.AppVersion);
                                    hbCmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
            }
            catch { }
        }

        private void CheckCommandTimer_Tick(object? sender, EventArgs e)
        {
            if (currentSessionId == 0) return;
            try
            {
                using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    
                    // 1. Controlla se il supervisore ha terminato forzatamente la sessione
                    string query = "SELECT Status FROM Sessions WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", currentSessionId);
                        var status = cmd.ExecuteScalar()?.ToString();
                        if (status == "Chiusura Forzata")
                        {
                            checkCommandTimer.Stop();
                            MessageBox.Show("Sessione terminata forzatamente dal supervisore.", "Sistema", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            DoLogout();
                            return;
                        }
                    }

                    // 2. Controlla aggiornamento in sospeso e timeout automatico per questa postazione
                    if (stationId > 0)
                    {
                        string infoQuery = "SELECT UpdatePending, AutoLogoutMinutes FROM Stations WHERE Id = @sid";
                        using (SqlCommand infoCmd = new SqlCommand(infoQuery, conn))
                        {
                            infoCmd.Parameters.AddWithValue("@sid", stationId);
                            using (SqlDataReader sReader = infoCmd.ExecuteReader())
                            {
                                if (sReader.Read())
                                {
                                    bool upPending = sReader.IsDBNull(0) ? false : Convert.ToBoolean(sReader.GetValue(0));
                                    int minutes = sReader.IsDBNull(1) ? 5 : sReader.GetInt32(1);
                                    
                                    if (minutes > 0)
                                    {
                                        idleTimeoutSeconds = minutes * 60;
                                    }

                                    if (upPending)
                                    {
                                        sReader.Close(); // Chiudi il reader prima di procedere all'aggiornamento
                                        checkCommandTimer.Stop();
                                        ExecuteAutoUpdate();
                                        return;
                                    }
                                }
                            }
                        }
                        
                        // Aggiorna l'ultimo segnale della postazione (Heartbeat)
                        string hbQuery = "UPDATE Stations SET LastActivity = GETDATE(), Version = @ver WHERE Id = @sid";
                        using (SqlCommand hbCmd = new SqlCommand(hbQuery, conn))
                        {
                            hbCmd.Parameters.AddWithValue("@sid", stationId);
                            hbCmd.Parameters.AddWithValue("@ver", DbConfig.AppVersion);
                            hbCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch { }
        }

        private void ExecuteAutoUpdate()
        {
            try
            {
                string currentExe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                
                // Percorso di rete del server per prelevare il nuovo file .exe
                string networkUpdatePath = @"\\SERVER_NAME\Operationpc_Share\ProductionClient.exe";
                string localUpdatePath = @"C:\MES_Update\ProductionClient.exe"; // Utile come alternativa di backup o per test veloci
                
                string updateSource = "";
                if (System.IO.File.Exists(networkUpdatePath))
                {
                    updateSource = networkUpdatePath;
                }
                else if (System.IO.File.Exists(localUpdatePath))
                {
                    updateSource = localUpdatePath;
                }

                if (string.IsNullOrEmpty(updateSource))
                {
                    MessageBox.Show("Aggiornamento rilevato, ma non è stato possibile trovare il file sorgente dell'eseguibile sul Server.\n\nAssicurati che il nuovo file sia presente in:\n" + networkUpdatePath, "Aggiornamento MES", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    ResetUpdateFlag();
                    checkCommandTimer.Start();
                    return;
                }

                MessageBox.Show("Aggiornamento software rilevato. L'applicazione verrà aggiornata e riavviata automaticamente.", "Aggiornamento MES", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Scrittura dello script batch temporaneo per sovrascrittura a caldo ed esecuzione
                string tempBatch = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mes_updater.bat");
                string batchScript = $@"
@echo off
timeout /t 2 /nobreak > nul
copy /y ""{updateSource}"" ""{currentExe}""
start """" ""{currentExe}""
del ""%~f0""
";
                System.IO.File.WriteAllText(tempBatch, batchScript);

                // Ripristina a 0 il flag prima del riavvio
                ResetUpdateFlag();

                // Eseguiamo l'updater batch in modo asincrono invisibile e chiudiamo l'applicazione
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = tempBatch,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });

                DoLogout();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Errore durante la preparazione dell'aggiornamento: " + ex.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ResetUpdateFlag();
                checkCommandTimer.Start();
            }
        }

        private void ResetUpdateFlag()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    string query = "UPDATE Stations SET UpdatePending = 0 WHERE Id = @sid";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@sid", stationId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
        }

        private void UpdateSessionStatus(string status, string reason = null)
        {
            if (currentSessionId == 0) return;
            try
            {
                using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    string query = "UPDATE Sessions SET Status = @status WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@id", currentSessionId);
                        cmd.ExecuteNonQuery();
                    }

                    // Gestione degli intervalli di pausa in tempo reale nel database
                    if (status == "In Pausa")
                    {
                        string insertPause = "INSERT INTO SessionPauses (SessionId, PauseStart, Reason) VALUES (@sid, @now, @reason)";
                        using (SqlCommand cmd = new SqlCommand(insertPause, conn))
                        {
                            cmd.Parameters.AddWithValue("@sid", currentSessionId);
                            cmd.Parameters.AddWithValue("@now", DateTime.Now);
                            cmd.Parameters.AddWithValue("@reason", (object)reason ?? DBNull.Value);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else if (status == "In Lavorazione")
                    {
                        string closePause = "UPDATE SessionPauses SET PauseEnd = @now WHERE SessionId = @sid AND PauseEnd IS NULL";
                        using (SqlCommand cmd = new SqlCommand(closePause, conn))
                        {
                            cmd.Parameters.AddWithValue("@sid", currentSessionId);
                            cmd.Parameters.AddWithValue("@now", DateTime.Now);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch { }
        }

        private void CloseSession(string reason)
        {
            if (currentSessionId == 0) return;
            try
            {
                using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();

                    // Assicura che l'eventuale pausa rimasta aperta al logout venga chiusa
                    string closePause = "UPDATE SessionPauses SET PauseEnd = @now WHERE SessionId = @sid AND PauseEnd IS NULL";
                    using (SqlCommand cmd = new SqlCommand(closePause, conn))
                    {
                        cmd.Parameters.AddWithValue("@sid", currentSessionId);
                        cmd.Parameters.AddWithValue("@now", DateTime.Now);
                        cmd.ExecuteNonQuery();
                    }

                    string query = "UPDATE Sessions SET LogoutTime = @logout, Status = @status, ReasonLogout = @reason WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@logout", DateTime.Now);
                        cmd.Parameters.AddWithValue("@status", "Disconnected");
                        cmd.Parameters.AddWithValue("@reason", reason);
                        cmd.Parameters.AddWithValue("@id", currentSessionId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
        }

        private void RuntimeTimer_Tick(object? sender, EventArgs e)
        {
            TimeSpan ts = productionStopwatch.Elapsed;
            lblStatus.Text = string.Format("{0:00}:{1:00}:{2:00}", (int)ts.TotalHours, ts.Minutes, ts.Seconds);
        }

        private void tmrClock_Tick(object sender, EventArgs e) => lblClock.Text = DateTime.Now.ToString("HH:mm:ss");

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (System.Diagnostics.Process curProcess = System.Diagnostics.Process.GetCurrentProcess())
            using (System.Diagnostics.ProcessModule curModule = curProcess.MainModule)
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                int vkCode = System.Runtime.InteropServices.Marshal.ReadInt32(lParam);
                Keys key = (Keys)vkCode;
                if (key == Keys.LWin || key == Keys.RWin || (Control.ModifierKeys == Keys.Alt && key == Keys.Tab)) return (IntPtr)1;
            }
            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        public bool PreFilterMessage(ref Message m)
        {
            return false;
        }

        private void IdleTimer_Tick(object? sender, EventArgs e)
        {
            if (isLoggingOut) return;

            // Il logout automatico deve avvenire sempre in caso di inattività totale del PC (stile screensaver), anche se la lavorazione è attiva.

            uint idleMs = GetIdleTime();
            int idleSec = (int)(idleMs / 1000);

            if (idleSec >= idleTimeoutSeconds)
            {
                DoLogout();
            }
        }

        private void btnLogout_Click(object sender, EventArgs e) => DoLogout();

        private void btnStart_Click(object sender, EventArgs e)
        {
            productionStopwatch.Start();
            runtimeTimer.Start();
            UpdateSessionStatus("In Lavorazione");
            EnterMiniMode();
        }

        private void btnPause_Click(object sender, EventArgs e)
        {
            if (productionStopwatch.IsRunning)
            {
                ShowPauseMenu();
            }
            else
            {
                productionStopwatch.Start();
                UpdateSessionStatus("In Lavorazione");
                btnPause.Text = "PAUSA";
                btnPause.BackColor = Color.FromArgb(243, 156, 18); 
            }
        }

        private void ShowPauseMenu()
        {
            Form pauseForm = new Form();
            pauseForm.StartPosition = FormStartPosition.CenterScreen;
            pauseForm.FormBorderStyle = FormBorderStyle.None;
            pauseForm.BackColor = Color.FromArgb(30, 30, 30);
            pauseForm.Size = new Size(550, 680);
            pauseForm.TopMost = true;

            Label lblTitle = new Label();
            lblTitle.Text = "SELEZIONA MOTIVAZIONE PAUSA";
            lblTitle.Font = new Font("Segoe UI Semibold", 16, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 80;
            pauseForm.Controls.Add(lblTitle);

            FlowLayoutPanel flp = new FlowLayoutPanel();
            flp.Dock = DockStyle.Fill;
            flp.Padding = new Padding(25, 0, 25, 20);
            flp.AutoScroll = true;
            flp.BackColor = Color.FromArgb(30, 30, 30);
            pauseForm.Controls.Add(flp);

            string[] reasons = new string[] {
                "CAMBIO DIMA",
                "RIFORNIMENTO ALLUMINIO",
                "RIFORNIMENTO ACCESSORI",
                "BLOCCO MACCHINARIO",
                "CAMBIO ROTOLO RETE",
                "CAMBIO ROTOLO FETTUCCIA",
                "MANUTENZIONE MACCHINARIO",
                "RIFORNIMENTO MATERIALE IMBALLAGGIO"
            };

            foreach(string r in reasons)
            {
                Button btnR = new Button();
                btnR.Text = r;
                btnR.Size = new Size(500, 55);
                btnR.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
                btnR.FlatStyle = FlatStyle.Flat;
                btnR.FlatAppearance.BorderSize = 0;
                btnR.BackColor = Color.FromArgb(50, 50, 50);
                btnR.ForeColor = Color.FromArgb(241, 196, 15); // Accent color for text
                btnR.Margin = new Padding(0, 0, 0, 10);
                btnR.Cursor = Cursors.Hand;

                // Effetto Hover
                btnR.MouseEnter += (s, ev) => { btnR.BackColor = Color.FromArgb(70, 70, 70); };
                btnR.MouseLeave += (s, ev) => { btnR.BackColor = Color.FromArgb(50, 50, 50); };

                btnR.Click += (s, ev) => {
                    pauseForm.Close();
                    productionStopwatch.Stop();
                    UpdateSessionStatus("In Pausa", r);
                    btnPause.Text = "RIPRENDI\n(" + r + ")";
                    btnPause.BackColor = Color.FromArgb(46, 204, 113); 
                };
                flp.Controls.Add(btnR);
            }

            Button btnCancel = new Button();
            btnCancel.Text = "ANNULLA E TORNA A LAVORO";
            btnCancel.Dock = DockStyle.Bottom;
            btnCancel.Height = 70;
            btnCancel.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.BackColor = Color.FromArgb(231, 76, 60);
            btnCancel.ForeColor = Color.White;
            btnCancel.Cursor = Cursors.Hand;
            
            btnCancel.MouseEnter += (s, ev) => { btnCancel.BackColor = Color.FromArgb(192, 57, 43); };
            btnCancel.MouseLeave += (s, ev) => { btnCancel.BackColor = Color.FromArgb(231, 76, 60); };

            btnCancel.Click += (s, ev) => { pauseForm.Close(); };
            pauseForm.Controls.Add(btnCancel);

            // Per un tocco di eleganza, un bordino
            Panel borderPanel = new Panel();
            borderPanel.Dock = DockStyle.Fill;
            borderPanel.Padding = new Padding(2);
            borderPanel.BackColor = Color.FromArgb(241, 196, 15);
            
            pauseForm.Controls.Add(borderPanel);
            
            // Move components inside borderPanel
            borderPanel.Controls.Add(flp);
            borderPanel.Controls.Add(lblTitle);
            borderPanel.Controls.Add(btnCancel);

            pauseForm.ShowDialog();
        }

        private void btnStop_Click(object? sender, EventArgs e)
        {
            productionStopwatch.Stop();
            UpdateSessionStatus("Lavoro Terminato");
            DoLogout();
        }

        private void EnterMiniMode()
        {
            isMiniMode = true;
            this.TopMost = true;
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Normal;
            
            this.BackColor = Color.White;
            pnlContent.BackColor = Color.White;
            
            pnlHeader.Visible = false;
            btnStart.Visible = false;
            btnLogout.Visible = false;
            lblOperatorName.Visible = false;
            lblStation.Visible = false;
            lblClock.Visible = false;
            lblStatus.Visible = false;

            btnPause.FlatStyle = FlatStyle.Flat;
            btnPause.FlatAppearance.BorderSize = 0;
            btnPause.Font = new Font("Segoe UI Semibold", 10f);

            if (btnStop != null) btnStop.Visible = true;

            SetupMiniModeControls();
            UpdateMiniModeLayout();
            
            if (_hookID != IntPtr.Zero) UnhookWindowsHookEx(_hookID);
            _hookID = IntPtr.Zero;
        }

        private void SetupMiniModeControls()
        {
            if (btnToggleOrientation == null)
            {
                btnToggleOrientation = CreateControlBtn("🔄");
                btnToggleOrientation.Click += (s, e) => { isVertical = !isVertical; UpdateMiniModeLayout(); };
                pnlContent.Controls.Add(btnToggleOrientation);

                btnEnlarge = CreateControlBtn("+");
                btnEnlarge.Click += (s, e) => { currentScale += 0.1f; UpdateMiniModeLayout(); };
                pnlContent.Controls.Add(btnEnlarge);

                btnShrink = CreateControlBtn("-");
                btnShrink.Click += (s, e) => { if (currentScale > 0.4f) currentScale -= 0.1f; UpdateMiniModeLayout(); };
                pnlContent.Controls.Add(btnShrink);
            }
        }

        private Button CreateControlBtn(string text)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Color.FromArgb(245, 245, 245);
            btn.ForeColor = Color.DimGray;
            btn.Font = new Font("Segoe UI", 9f);
            btn.BringToFront();
            return btn;
        }

        private void UpdateMiniModeLayout()
        {
            int baseW = isVertical ? 110 : 480;
            int baseH = isVertical ? 380 : 90; // Ancora più spazio
            this.Size = new Size((int)(baseW * currentScale), (int)(baseH * currentScale));

            pnlContent.Size = this.Size;
            pnlContent.Location = new Point(0, 0);

            int margin = (int)(4 * currentScale);
            int ctrlS = (int)(32 * currentScale);
            float fontSize = Math.Max(8f, 10f * currentScale);
            
            btnPause.Font = new Font("Segoe UI Semibold", fontSize);
            if (btnStop != null) btnStop.Font = new Font("Segoe UI Semibold", fontSize);

            if (isVertical)
            {
                int availableH = this.Height - ctrlS - margin * 4;
                int btnH = availableH / 2;
                
                btnPause.SetBounds(margin, margin, this.Width - margin * 2, btnH);
                if (btnStop != null) btnStop.SetBounds(margin, btnPause.Bottom + margin, this.Width - margin * 2, btnH);
                
                btnToggleOrientation?.SetBounds(margin, (btnStop?.Bottom ?? 0) + margin, ctrlS, ctrlS);
                btnShrink?.SetBounds(margin + ctrlS + 2, (btnStop?.Bottom ?? 0) + margin, ctrlS, ctrlS);
                btnEnlarge?.SetBounds(this.Width - ctrlS - margin, (btnStop?.Bottom ?? 0) + margin, ctrlS, ctrlS);
            }
            else
            {
                int workAreaW = this.Width - (ctrlS + margin) * 3 - margin * 4;
                btnPause.SetBounds(margin, margin, workAreaW / 2, this.Height - margin * 2);
                if (btnStop != null) btnStop.SetBounds(btnPause.Right + margin, margin, workAreaW / 2, this.Height - margin * 2);
                
                btnToggleOrientation?.SetBounds(this.Width - ctrlS * 3 - margin * 3, (this.Height - ctrlS) / 2, ctrlS, ctrlS);
                btnShrink?.SetBounds(this.Width - ctrlS * 2 - margin * 2, (this.Height - ctrlS) / 2, ctrlS, ctrlS);
                btnEnlarge?.SetBounds(this.Width - ctrlS - margin, (this.Height - ctrlS) / 2, ctrlS, ctrlS);
            }

            btnToggleOrientation?.BringToFront();
            btnShrink?.BringToFront();
            btnEnlarge?.BringToFront();

            GraphicsPath path = new GraphicsPath();
            int r = (int)(12 * currentScale);
            path.AddArc(0, 0, r, r, 180, 90);
            path.AddArc(this.Width - r, 0, r, r, 270, 90);
            path.AddArc(this.Width - r, this.Height - r, r, r, 0, 90);
            path.AddArc(0, this.Height - r, r, r, 90, 90);
            this.Region = new Region(path);

            if (!dragging)
                this.Location = new Point(Screen.PrimaryScreen.WorkingArea.Width - this.Width - 10, Screen.PrimaryScreen.WorkingArea.Height - this.Height - 10);
        }

        private void DoLogout()
        {
            if (isLoggingOut) return;
            isLoggingOut = true;
            CloseSession("Fine Turno");
            idleTimer.Stop();
            Application.RemoveMessageFilter(this);
            canClose = true;
            this.Close();
        }

        private void MainForm_Resize(object? sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Normal && !isMiniMode && _hookID == IntPtr.Zero)
            {
                try { _hookID = SetHook(_proc); } catch { }
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!canClose && e.CloseReason == CloseReason.UserClosing) 
            {
                e.Cancel = true;
                return;
            }
            
            // Se stiamo chiudendo davvero, assicuriamoci di chiudere la sessione
            if (currentSessionId != 0 && !isLoggingOut)
            {
                CloseSession("Chiusura Applicazione");
            }

            if (_hookID != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(_hookID); } catch { }
                _hookID = IntPtr.Zero;
            }
        }

        private void ShutterTimer_Tick(object? sender, EventArgs e) { }
    }
}