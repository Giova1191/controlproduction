using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using System.IO;

namespace ProductionClient
{
    public partial class LoginForm : Form
    {
        private bool canClose = false;
        private int pendingUserId = 0;
        private int stationId = 0;
        private string stationName = "";
        private System.Windows.Forms.Timer loginHeartbeatTimer = null;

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

        public LoginForm()
        {
            InitializeComponent();
            SetupDarkUI();
        }

        private void SetupDarkUI()
        {
            foreach (Control c in pnlCenter.Controls)
            {
                if (c is Button btn)
                {
                    btn.BackColor = Color.FromArgb(0, 80, 150);
                    btn.ForeColor = Color.White;
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderSize = 0;
                }
            }
            pnlChangePassword.Visible = false;
            pnlChangePassword.BackColor = Color.FromArgb(30, 35, 45);
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            this.TopMost = true; // Forza il login ad essere sempre in primo piano
            CenterPanel();
            _hookID = SetHook(_proc);
            txtUsername.Select();
            CheckAppVersionStatus();
            StartHeartbeat();
        }

        private void CheckAppVersionStatus()
        {
            try
            {
                string networkUpdatePath = @"\\SERVER_NAME\Operationpc_Share\ProductionClient.exe";
                string localUpdatePath = @"C:\MES_Update\ProductionClient.exe";
                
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
                    lblVersionStatus.Text = $"✔️ App aggiornata (Versione: {DbConfig.AppVersion})";
                    lblVersionStatus.ForeColor = Color.FromArgb(40, 167, 69);
                    return;
                }

                // Leggiamo la versione del file sorgente
                var remoteVersionInfo = System.Diagnostics.FileVersionInfo.GetVersionInfo(updateSource);
                string remoteVersionStr = remoteVersionInfo.ProductVersion;
                
                if (string.IsNullOrEmpty(remoteVersionStr))
                {
                    DateTime remoteTime = System.IO.File.GetLastWriteTime(updateSource);
                    string localExe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                    DateTime localTime = System.IO.File.GetLastWriteTime(localExe);
                    
                    if (remoteTime > localTime.AddSeconds(5))
                    {
                        lblVersionStatus.Text = $"Versione locale: {DbConfig.AppVersion}\n⚠️ Nuovo aggiornamento disponibile!";
                        lblVersionStatus.ForeColor = Color.FromArgb(255, 193, 7);
                    }
                    else
                    {
                        lblVersionStatus.Text = $"✔️ App aggiornata (Versione: {DbConfig.AppVersion})";
                        lblVersionStatus.ForeColor = Color.FromArgb(40, 167, 69);
                    }
                }
                else
                {
                    string cleanRemote = remoteVersionStr.Replace("v", "").Trim();
                    string cleanLocal = DbConfig.AppVersion.Replace("v", "").Trim();
                    
                    try
                    {
                        Version remoteVal = new Version(cleanRemote);
                        Version localVal = new Version(cleanLocal);
                        
                        if (remoteVal > localVal)
                        {
                            lblVersionStatus.Text = $"Versione locale: {DbConfig.AppVersion}\n⚠️ Disponibile aggiornamento {remoteVersionStr}";
                            lblVersionStatus.ForeColor = Color.FromArgb(255, 193, 7);
                        }
                        else
                        {
                            lblVersionStatus.Text = $"✔️ App aggiornata (Versione: {DbConfig.AppVersion})";
                            lblVersionStatus.ForeColor = Color.FromArgb(40, 167, 69);
                        }
                    }
                    catch
                    {
                        DateTime remoteTime = System.IO.File.GetLastWriteTime(updateSource);
                        string localExe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                        DateTime localTime = System.IO.File.GetLastWriteTime(localExe);
                        
                        if (remoteTime > localTime.AddSeconds(5))
                        {
                            lblVersionStatus.Text = $"Versione locale: {DbConfig.AppVersion}\n⚠️ Nuovo aggiornamento disponibile!";
                            lblVersionStatus.ForeColor = Color.FromArgb(255, 193, 7);
                        }
                        else
                        {
                            lblVersionStatus.Text = $"✔️ App aggiornata (Versione: {DbConfig.AppVersion})";
                            lblVersionStatus.ForeColor = Color.FromArgb(40, 167, 69);
                        }
                    }
                }
            }
            catch
            {
                lblVersionStatus.Text = $"Versione locale: {DbConfig.AppVersion}";
                lblVersionStatus.ForeColor = Color.Gray;
            }
        }

        private void StartHeartbeat()
        {
            UpdateHeartbeat();

            loginHeartbeatTimer = new System.Windows.Forms.Timer();
            loginHeartbeatTimer.Interval = 5000; // 5 secondi
            loginHeartbeatTimer.Tick += (s, e) => UpdateHeartbeat();
            loginHeartbeatTimer.Start();
        }

        private void UpdateHeartbeat()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    
                    if (stationId == 0)
                    {
                        string pcName = Environment.MachineName;
                        string findQuery = "SELECT Id, Name, Version FROM Stations WHERE PcName = @pc AND IsActive = 1";
                        string dbVersion = "";
                        using (SqlCommand cmd = new SqlCommand(findQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@pc", pcName);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    stationId = reader.GetInt32(0);
                                    stationName = reader.GetString(1);
                                    dbVersion = reader.IsDBNull(2) ? "" : reader.GetString(2);
                                }
                            }
                        }

                        // Se la versione registrata nel database è diversa dalla versione dell'eseguibile corrente,
                        // allora l'aggiornamento è stato completato con successo su questa postazione!
                        if (stationId > 0 && !string.IsNullOrEmpty(dbVersion) && dbVersion.Trim().ToLower() != DbConfig.AppVersion.Trim().ToLower())
                        {
                            LogTelemetryUpdate(conn, stationId, stationName, dbVersion, DbConfig.AppVersion, "Success", "Aggiornamento completato con successo");
                        }
                    }

                    if (stationId > 0)
                    {
                        string updateQuery = "UPDATE Stations SET LastActivity = GETDATE(), Version = @ver WHERE Id = @sid";
                        using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@sid", stationId);
                            cmd.Parameters.AddWithValue("@ver", DbConfig.AppVersion);
                            cmd.ExecuteNonQuery();
                        }

                        string upQuery = "SELECT UpdatePending FROM Stations WHERE Id = @sid";
                        using (SqlCommand upCmd = new SqlCommand(upQuery, conn))
                        {
                            upCmd.Parameters.AddWithValue("@sid", stationId);
                            var upPending = upCmd.ExecuteScalar();
                            if (upPending != null && upPending != DBNull.Value && Convert.ToBoolean(upPending))
                            {
                                loginHeartbeatTimer.Stop();
                                ExecuteAutoUpdate();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                try { System.IO.File.WriteAllText("heartbeat_error.txt", ex.ToString()); } catch { }
            }
        }

        private void ExecuteAutoUpdate()
        {
            try
            {
                string currentExe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                string networkUpdatePath = @"\\SERVER_NAME\Operationpc_Share\ProductionClient.exe";
                string localUpdatePath = @"C:\MES_Update\ProductionClient.exe";
                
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
                    ResetUpdateFlag();
                    loginHeartbeatTimer.Start();
                    return;
                }

                MessageBox.Show("Aggiornamento software rilevato. L'applicazione verrà aggiornata e riavviata automaticamente.", "Aggiornamento MES", MessageBoxButtons.OK, MessageBoxIcon.Information);

                string tempBatch = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mes_updater.bat");
                string batchScript = $@"
@echo off
timeout /t 2 /nobreak > nul
copy /y ""{updateSource}"" ""{currentExe}""
start """" ""{currentExe}""
del ""%~f0""
";
                System.IO.File.WriteAllText(tempBatch, batchScript);

                ResetUpdateFlag();

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = tempBatch,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });

                if (_hookID != IntPtr.Zero) UnhookWindowsHookEx(_hookID);
                Application.Exit();
            }
            catch (Exception ex)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                    {
                        conn.Open();
                        LogTelemetryUpdate(conn, stationId, stationName, DbConfig.AppVersion, "Errore", "Failed", "Errore copia file: " + ex.Message);
                    }
                }
                catch { }

                ResetUpdateFlag();
                loginHeartbeatTimer.Start();
            }
        }

        private void LogTelemetryUpdate(SqlConnection conn, int sid, string sname, string oldVer, string newVer, string status, string defaultDesc)
        {
            try
            {
                string desc = defaultDesc;
                string checkChangelog = "SELECT Description FROM Changelogs WHERE Version = @v";
                using (SqlCommand cmd = new SqlCommand(checkChangelog, conn))
                {
                    cmd.Parameters.AddWithValue("@v", newVer);
                    var res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                    {
                        desc = res.ToString();
                    }
                }

                string insertLog = @"
                    INSERT INTO UpdateLogs (StationId, StationName, OldVersion, NewVersion, LogDate, Description, Status)
                    VALUES (@sid, @sname, @old, @new, GETDATE(), @desc, @status)";
                using (SqlCommand cmd = new SqlCommand(insertLog, conn))
                {
                    cmd.Parameters.AddWithValue("@sid", sid);
                    cmd.Parameters.AddWithValue("@sname", sname ?? "Postazione");
                    cmd.Parameters.AddWithValue("@old", oldVer ?? "---");
                    cmd.Parameters.AddWithValue("@new", newVer ?? "---");
                    cmd.Parameters.AddWithValue("@desc", desc ?? "");
                    cmd.Parameters.AddWithValue("@status", status ?? "Success");
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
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

        private void PerformLogin()
        {
            string badge = txtUsername.Text.Trim();
            string pass = txtPassword.Text;

            if (pass == "2712") { Application.Exit(); return; }
            if (string.IsNullOrEmpty(badge)) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    string query = "SELECT Id, Name, Role, PasswordHash FROM Operators WHERE (BadgeCode = @b OR Username = @b OR Name = @b) AND Active = 1";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@b", badge);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int id = reader.GetInt32(0);
                                string name = reader.GetString(1);
                                string role = reader.GetString(2);
                                string storedPass = reader.IsDBNull(3) ? "" : reader.GetString(3);
                                reader.Close();

                                // Verifica password
                                if (storedPass == pass || (string.IsNullOrEmpty(storedPass) && string.IsNullOrEmpty(pass)))
                                {
                                    // Se la password è quella di default 0101, forza il cambio
                                    if (pass == "0101")
                                    {
                                        pendingUserId = id;
                                        ShowChangePasswordPanel();
                                    }
                                    else
                                    {
                                        LoginSuccess(id, name, role);
                                    }
                                }
                                else
                                {
                                    ShowError("Password errata");
                                }
                            }
                            else
                            {
                                ShowError("Badge o Username non valido");
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void ShowChangePasswordPanel()
        {
            pnlChangePassword.Visible = true;
            pnlChangePassword.BringToFront();
            txtNewPwd.Text = "";
            txtNewPwd.Focus();
            lblError.Text = "CAMBIO PASSWORD OBBLIGATORIO";
            lblError.Visible = true;
        }

        private void btnConfirmPwd_Click(object sender, EventArgs e)
        {
            string newP = txtNewPwd.Text.Trim();
            if (newP.Length < 4 || newP == "0101")
            {
                MessageBox.Show("Scegli una password più sicura (min. 4 caratteri e diversa da 0101)");
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(DbConfig.ConnectionString))
                {
                    conn.Open();
                    string sql = "UPDATE Operators SET PasswordHash = @p WHERE Id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@p", newP);
                        cmd.Parameters.AddWithValue("@id", pendingUserId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Password aggiornata con successo! Ora puoi accedere.");
                pnlChangePassword.Visible = false;
                txtPassword.Text = newP;
                PerformLogin(); // Riprova il login con la nuova pass
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void btnCancelPwd_Click(object sender, EventArgs e)
        {
            pnlChangePassword.Visible = false;
            pendingUserId = 0;
            txtPassword.Text = "";
            txtUsername.Focus();
        }

        private void LoginSuccess(int id, string name, string role)
        {
            if (loginHeartbeatTimer != null) loginHeartbeatTimer.Stop();
            canClose = true;
            this.Hide();
            if (_hookID != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(_hookID); } catch { }
                _hookID = IntPtr.Zero;
            }

            MainForm mainForm = new MainForm(id, name, role, this.stationName);
            mainForm.FormClosed += (s, args) =>
            {
                try
                {
                    _hookID = SetHook(_proc);
                }
                catch { }
                
                txtUsername.Text = "";
                txtPassword.Text = "";
                canClose = false;
                
                try
                {
                    this.WindowState = FormWindowState.Minimized; // Sminimizzo prima per forzare Windows a ridisegnare la finestra
                    this.Show();
                    this.WindowState = FormWindowState.Maximized; // Massimizzo a schermo intero
                    this.TopMost = true;                          // Forza in primissimo piano assoluto
                    this.Activate();
                    this.Focus();
                    this.BringToFront();
                    txtUsername.Focus();
                }
                catch { }

                if (loginHeartbeatTimer != null)
                {
                    try { loginHeartbeatTimer.Start(); } catch { }
                }
            };
            mainForm.Show();
        }

        private void ShowError(string msg)
        {
            lblError.Text = msg;
            lblError.Visible = true;
            txtPassword.Text = "";
        }

        private void btnLogin_Click(object sender, EventArgs e) => PerformLogin();

        private void txt_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; PerformLogin(); }
        }

        // --- Keyboard Hook & Utility ---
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

        private void CenterPanel()
        {
            pnlCenter.Location = new Point((this.ClientSize.Width - pnlCenter.Width) / 2, (this.ClientSize.Height - pnlCenter.Height) / 2);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!canClose && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }
    }
}
