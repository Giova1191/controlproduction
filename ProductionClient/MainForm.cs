using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ProductionClient
{
    public partial class MainForm : Form, IMessageFilter
    {
        private System.Windows.Forms.Timer idleTimer;
        private System.Windows.Forms.Timer runtimeTimer;
        private System.Diagnostics.Stopwatch productionStopwatch;
        private int idleTimeoutSeconds = 300; // Impostato a 5 minuti (300 secondi)
        private int currentIdleTime = 0;
        private bool isLoggingOut = false;
        private bool canClose = false;
        private bool isMiniMode = false;
        private bool isVertical = true; // Default verticale
        private bool isProducingState = false;
        private Size originalSize;
        private Point originalLocation;
        private Button btnToggleOrientation;
        private Button btnEnlarge;
        private Button btnShrink;
        private float currentScale = 1.0f;
        private Panel pnlShutter; // La nostra "tapparella"
        private System.Windows.Forms.Timer shutterTimer;
        private int shutterTargetY = -500;

        // Logica per trascinamento finestra senza bordi
        private bool dragging = false;
        private Point dragCursorPoint;
        private Point dragFormPoint;

        // Hook per blocco tasti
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

        private static LowLevelKeyboardProc _proc = HookCallback;
        private static IntPtr _hookID = IntPtr.Zero;
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;

        public MainForm()
        {
            InitializeComponent();
            Application.AddMessageFilter(this);
            
            idleTimer = new System.Windows.Forms.Timer();
            idleTimer.Interval = 1000;
            idleTimer.Tick += IdleTimer_Tick;

            runtimeTimer = new System.Windows.Forms.Timer();
            runtimeTimer.Interval = 50; // Update ogni 50ms per fluidità
            runtimeTimer.Tick += RuntimeTimer_Tick;
            productionStopwatch = new System.Diagnostics.Stopwatch();
        }

        private void RuntimeTimer_Tick(object? sender, EventArgs e)
        {
            if (productionStopwatch.IsRunning || !isProducingState)
            {
                TimeSpan ts = productionStopwatch.Elapsed;
                // Mostra i secondi solo se richiesto (es. in pausa)
                lblStatus.Text = string.Format("{0:00}:{1:00}:{2:00}", 
                    (int)ts.TotalHours, ts.Minutes, ts.Seconds);
            }
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            lblClock.Text = DateTime.Now.ToString("HH:mm");
            idleTimer.Start();
            _hookID = SetHook(_proc);
        }

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (System.Diagnostics.Process curProcess = System.Diagnostics.Process.GetCurrentProcess())
            using (System.Diagnostics.ProcessModule curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                int vkCode = System.Runtime.InteropServices.Marshal.ReadInt32(lParam);
                Keys key = (Keys)vkCode;

                // Blocca Tasto Windows, Alt+Tab, Alt+Esc, Ctrl+Esc
                if (key == Keys.LWin || key == Keys.RWin || 
                    (Control.ModifierKeys == Keys.Alt && key == Keys.Tab) ||
                    (Control.ModifierKeys == Keys.Alt && key == Keys.Escape) ||
                    (Control.ModifierKeys == Keys.Control && key == Keys.Escape))
                {
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private void tmrClock_Tick(object sender, EventArgs e)
        {
            // Anche l'orologio di sistema in HH:mm
            lblClock.Text = DateTime.Now.ToString("HH:mm");
        }

        // Intercetta i messaggi di Windows a livello applicazione per rilevare inattività
        public bool PreFilterMessage(ref Message m)
        {
            // WM_MOUSEMOVE = 0x0200, WM_LBUTTONDOWN = 0x0201, WM_KEYDOWN = 0x0100
            if (m.Msg == 0x0200 || m.Msg == 0x0201 || m.Msg == 0x0204 || m.Msg == 0x0100)
            {
                ResetIdleTime();
            }
            return false;
        }

        private void ResetIdleTime()
        {
            currentIdleTime = 0;
            if (lblIdleWarning.Visible)
            {
                lblIdleWarning.Visible = false;
            }
        }

        private void IdleTimer_Tick(object? sender, EventArgs e)
        {
            if (isLoggingOut) return;

            currentIdleTime++;
            
            if (currentIdleTime >= idleTimeoutSeconds - 3 && currentIdleTime < idleTimeoutSeconds)
            {
                lblIdleWarning.Visible = true;
                lblIdleWarning.Text = $"Logout automatico per inattività tra {idleTimeoutSeconds - currentIdleTime} secondi...";
            }
            else if (currentIdleTime >= idleTimeoutSeconds)
            {
                DoLogout();
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            DoLogout();
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            if (!isMiniMode)
            {
                EnterMiniMode();
            }

            // Alza la tapparella!
            shutterTargetY = -this.Height;
            shutterTimer?.Start();
            
            productionStopwatch.Start();
            runtimeTimer.Start();
            
            // Disabilita il timeout di inattività mentre si produce
            idleTimer.Stop();
            lblIdleWarning.Visible = false;
            
            UpdateProductionButtonsState(true);

            // Rimuovi temporaneamente il blocco tasti per permettere l'uso del PC
            UnhookWindowsHookEx(_hookID);
            _hookID = IntPtr.Zero;
        }

        private void ShutterTimer_Tick(object? sender, EventArgs e)
        {
            if (pnlShutter != null && pnlShutter.Top > shutterTargetY)
            {
                pnlShutter.Top -= 25; // Più veloce e fluido
            }
            else if (pnlShutter != null)
            {
                shutterTimer.Stop();
                pnlShutter.Visible = false;
            }
        }

        private void UpdateProductionButtonsState(bool isProducing)
        {
            isProducingState = isProducing;
            if (isProducing)
            {
                // Stato: OPERATIVO
                btnStart.Enabled = false;
                btnStart.Text = "OPERATIVO";
                btnStart.BackColor = Color.FromArgb(15, 30, 15);
                btnStart.ForeColor = Color.FromArgb(40, 40, 40);
                
                btnPause.Enabled = true;
                btnPause.Text = "PAUSA";
                btnPause.BackColor = Color.FromArgb(204, 153, 0);
                btnPause.ForeColor = Color.White;

                lblStatus.Visible = false; // Nascondi tempo in lavoro
                idleTimer.Stop(); // Niente standby in lavoro
            }
            else
            {
                // Stato: IN PAUSA
                btnStart.Enabled = true;
                btnStart.Text = "RIPRENDI";
                btnStart.BackColor = Color.SeaGreen;
                btnStart.ForeColor = Color.White;

                btnPause.Enabled = false;
                btnPause.Text = "IN PAUSA";
                btnPause.BackColor = Color.FromArgb(40, 30, 0);
                btnPause.ForeColor = Color.FromArgb(60, 60, 60);

                lblStatus.Visible = true; // Mostra tempo in pausa
                idleTimer.Start(); // Standby attivo in pausa!
            }
            ResetIdleTime();
        }

        private void EnterMiniMode()
        {
            isMiniMode = true;
            isVertical = true; // Parte verticale
            originalSize = this.Size;
            originalLocation = this.Location;

            this.TopMost = true;
            this.WindowState = FormWindowState.Normal;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.White; 
            
            pnlHeader.Visible = false;
            pnlContent.BackColor = Color.White;

            // Creazione Tapparella
            if (pnlShutter == null)
            {
                pnlShutter = new Panel();
                pnlShutter.BackColor = Color.FromArgb(240, 240, 240);
                pnlShutter.BorderStyle = BorderStyle.FixedSingle;
                this.Controls.Add(pnlShutter);
                pnlShutter.BringToFront();
                
                shutterTimer = new System.Windows.Forms.Timer();
                shutterTimer.Interval = 10;
                shutterTimer.Tick += ShutterTimer_Tick;
            }
            pnlShutter.Size = this.Size;
            pnlShutter.Location = new Point(0, 0);
            pnlShutter.Visible = true;

            // Inizializza i pulsanti... (resto invariato ma con colori adattati)
            if (btnToggleOrientation == null)
            {
                btnToggleOrientation = new Button();
                btnToggleOrientation.Text = "↻";
                btnToggleOrientation.FlatStyle = FlatStyle.Flat;
                btnToggleOrientation.FlatAppearance.BorderSize = 1;
                btnToggleOrientation.FlatAppearance.BorderColor = Color.LightGray;
                btnToggleOrientation.ForeColor = Color.Black;
                btnToggleOrientation.BackColor = Color.FromArgb(240, 240, 240);
                btnToggleOrientation.Click += (s, e) => { ToggleMiniModeOrientation(); ResetIdleTime(); };
                this.Controls.Add(btnToggleOrientation);
            }

            if (btnEnlarge == null)
            {
                btnEnlarge = new Button();
                btnEnlarge.Text = "+";
                btnEnlarge.FlatStyle = FlatStyle.Flat;
                btnEnlarge.FlatAppearance.BorderSize = 1;
                btnEnlarge.FlatAppearance.BorderColor = Color.LightGray;
                btnEnlarge.ForeColor = Color.Black;
                btnEnlarge.BackColor = Color.FromArgb(240, 240, 240);
                btnEnlarge.Click += (s, e) => { currentScale += 0.1f; UpdateMiniModeLayout(); ResetIdleTime(); };
                this.Controls.Add(btnEnlarge);
            }

            if (btnShrink == null)
            {
                btnShrink = new Button();
                btnShrink.Text = "-";
                btnShrink.FlatStyle = FlatStyle.Flat;
                btnShrink.FlatAppearance.BorderSize = 1;
                btnShrink.FlatAppearance.BorderColor = Color.LightGray;
                btnShrink.ForeColor = Color.Black;
                btnShrink.BackColor = Color.FromArgb(240, 240, 240);
                btnShrink.Click += (s, e) => { if (currentScale > 0.5f) currentScale -= 0.1f; UpdateMiniModeLayout(); ResetIdleTime(); };
                this.Controls.Add(btnShrink);
            }

            UpdateMiniModeLayout();

            // Posiziona in basso a destra (usando le dimensioni appena calcolate)
            this.Location = new Point(Screen.PrimaryScreen.WorkingArea.Width - this.Width - 20, 
                                     Screen.PrimaryScreen.WorkingArea.Height - this.Height - 20);

            btnToggleOrientation.BringToFront();
            btnEnlarge.BringToFront();
            btnShrink.BringToFront();

            // Abilita trascinamento sulla form e sul pannello contenuto
            this.MouseDown += Form_MouseDown;
            this.MouseMove += Form_MouseMove;
            this.MouseUp += Form_MouseUp;
            pnlContent.MouseDown += Form_MouseDown;
            pnlContent.MouseMove += Form_MouseMove;
            pnlContent.MouseUp += Form_MouseUp;
        }

        private void ToggleMiniModeOrientation()
        {
            isVertical = !isVertical;
            UpdateMiniModeLayout();
        }

        private void UpdateMiniModeLayout()
        {
            // Dimensioni base ottimizzate per stare bene sul bianco
            int baseW = isVertical ? 170 : 550;
            int baseH = isVertical ? 380 : 85;
            
            this.Size = new Size((int)(baseW * currentScale), (int)(baseH * currentScale));
            
            // Font adattivo e più stretto per far entrare le scritte
            float fontSize = (isVertical ? 15F : 17F) * currentScale;
            Font btnFont = new Font("Segoe UI", fontSize, FontStyle.Bold);
            
            btnStart.Font = btnFont;
            btnPause.Font = btnFont;
            btnLogout.Font = btnFont;

            lblStatus.Font = new Font("Segoe UI", (isVertical ? 20F : 22F) * currentScale, FontStyle.Bold);
            lblStatus.ForeColor = Color.OrangeRed;

            int btnW = (int)(150 * currentScale);
            int btnH = (int)(75 * currentScale);
            int centerX = (this.Width - btnW) / 2;

            btnStart.Size = new Size(btnW, btnH);
            btnPause.Size = new Size(btnW, btnH);
            btnLogout.Size = new Size(btnW, btnH);

            if (isVertical)
            {
                // Rimosso lo spazio vuoto in alto
                lblStatus.Location = new Point((this.Width - lblStatus.Width) / 2, 5);
                
                int startY = lblStatus.Visible ? (int)(50 * currentScale) : 10;
                btnStart.Location = new Point(centerX, startY);
                btnPause.Location = new Point(centerX, startY + (int)(85 * currentScale));
                btnLogout.Location = new Point(centerX, startY + (int)(170 * currentScale));
                
                int ctrlSize = (int)(40 * currentScale);
                int ctrlY = this.Height - ctrlSize - 10;
                btnToggleOrientation.Size = new Size(ctrlSize, ctrlSize);
                btnEnlarge.Size = new Size(ctrlSize, ctrlSize);
                btnShrink.Size = new Size(ctrlSize, ctrlSize);

                btnShrink.Location = new Point((this.Width / 2) - (int)(ctrlSize * 1.5), ctrlY);
                btnEnlarge.Location = new Point((this.Width / 2) - (ctrlSize / 2), ctrlY);
                btnToggleOrientation.Location = new Point((this.Width / 2) + (ctrlSize / 2), ctrlY);
            }
            else
            {
                lblStatus.Location = new Point(10, (this.Height - lblStatus.Height) / 2);
                btnStart.Location = new Point((int)(120 * currentScale), (this.Height - btnH) / 2);
                btnPause.Location = new Point((int)(280 * currentScale), (this.Height - btnH) / 2);
                btnLogout.Location = new Point((int)(440 * currentScale), (this.Height - btnH) / 2);
                
                int ctrlSize = (int)(35 * currentScale);
                btnToggleOrientation.Size = new Size(ctrlSize, ctrlSize);
                btnEnlarge.Size = new Size(ctrlSize, ctrlSize);
                btnShrink.Size = new Size(ctrlSize, ctrlSize);

                btnToggleOrientation.Location = new Point(this.Width - ctrlSize - 5, 5);
                btnEnlarge.Location = new Point(this.Width - ctrlSize - 5, 45);
            }
        }

        private void Form_MouseDown(object? sender, MouseEventArgs e)
        {
            if (!isMiniMode) return;
            dragging = true;
            dragCursorPoint = Cursor.Position;
            dragFormPoint = this.Location;
        }

        private void Form_MouseMove(object? sender, MouseEventArgs e)
        {
            if (dragging)
            {
                Point dif = Point.Subtract(Cursor.Position, new Size(dragCursorPoint));
                this.Location = Point.Add(dragFormPoint, new Size(dif));
            }
        }

        private void Form_MouseUp(object? sender, MouseEventArgs e)
        {
            dragging = false;
        }

        private void btnPause_Click(object? sender, EventArgs e)
        {
            productionStopwatch.Stop();
            lblStatus.ForeColor = Color.Orange;
            btnStart.Enabled = true;
            btnPause.Enabled = false;
        }

        private void MainForm_Resize(object? sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Normal)
            {
                // Se la finestra viene ripristinata, riattiva il blocco
                if (_hookID == IntPtr.Zero)
                {
                    _hookID = SetHook(_proc);
                }
            }
        }

        private void DoLogout()
        {
            if (isLoggingOut) return;
            isLoggingOut = true;
            idleTimer.Stop();
            Application.RemoveMessageFilter(this);
            canClose = true;
            this.Close(); // Torna al LoginForm
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            // Evita chiusura da Alt+F4 se non tramite logout
            if (!canClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }

            Application.RemoveMessageFilter(this);
            if (idleTimer != null) idleTimer.Stop();
            if (_hookID != IntPtr.Zero) UnhookWindowsHookEx(_hookID);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (this.ClientRectangle.Width > 0 && this.ClientRectangle.Height > 0)
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(this.ClientRectangle, 
                    Color.FromArgb(15, 15, 15), Color.FromArgb(22, 22, 22), 45F))
                {
                    e.Graphics.FillRectangle(brush, this.ClientRectangle);
                }
            }
        }
    }
}
