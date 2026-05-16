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
            CenterPanel();
            _hookID = SetHook(_proc);
            txtUsername.Select();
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
            canClose = true;
            this.Hide();
            if (_hookID != IntPtr.Zero) UnhookWindowsHookEx(_hookID);

            MainForm mainForm = new MainForm(id, name, role);
            mainForm.FormClosed += (s, args) =>
            {
                _hookID = SetHook(_proc);
                txtUsername.Text = "";
                txtPassword.Text = "";
                canClose = false;
                this.Show();
                txtUsername.Focus();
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
