using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ProductionClient
{
    public partial class LoginForm : Form
    {
        private bool canClose = false;
        private string pendingUser = "";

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

        public LoginForm()
        {
            InitializeComponent();
            // ... resto dei controlli
            foreach (Control c in pnlCenter.Controls)
            {
                if (c is Button btn)
                {
                    btn.BackColor = Color.FromArgb(0, 51, 102); // Navy
                    btn.ForeColor = Color.White;
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderSize = 0;
                    btn.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                }
                else if (c is TextBox txt)
                {
                    txt.Font = new Font("Segoe UI", 12);
                    txt.Height = 30;
                }
            }
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            CenterPanel();
            txtUsername.Select();
            _hookID = SetHook(_proc);
        }
        
        private void CenterPanel()
        {
            pnlCenter.Location = new Point(
                (this.ClientSize.Width - pnlCenter.Width) / 2,
                (this.ClientSize.Height - pnlCenter.Height) / 2
            );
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


        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (LinearGradientBrush brush = new LinearGradientBrush(this.ClientRectangle, 
                Color.FromArgb(15, 15, 15), Color.FromArgb(20, 20, 20), 45F))
            {
                e.Graphics.FillRectangle(brush, this.ClientRectangle);
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern Int32 SendMessage(IntPtr hWnd, int msg, int wParam, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string lParam);

        private void SetPlaceholder(TextBox txt, string placeholder)
        {
            SendMessage(txt.Handle, 0x1501, 0, placeholder);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            CenterPanel();
            this.Invalidate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!canClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
            }
            base.OnFormClosing(e);
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            PerformLogin();
        }

        private void txt_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                PerformLogin();
            }
        }

        private void PerformLogin()
        {
            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Text;

            // Uscita segreta per il titolare
            if (pass == "2712")
            {
                Application.Exit();
                return;
            }

            // Controllo "Primo Accesso" (Password di default)
            if (pass == "0101")
            {
                pendingUser = user;
                pnlChangePassword.Visible = true;
                pnlChangePassword.BringToFront();
                txtNewPwd.Focus();
                return;
            }

            // LOGICA TAG/BADGE: Se la password è vuota e l'utente ha inserito un codice (badge)
            if (string.IsNullOrEmpty(pass) && !string.IsNullOrEmpty(user))
            {
                // MOCK: Accettiamo codici badge numerici o lunghi (es. tag RFID)
                if (user.Length >= 4) 
                {
                    LoginSuccess();
                    return;
                }
            }

            // MOCK LOGIN LOGIC STANDARD
            if (user == "admin" && pass == "admin")
            {
                LoginSuccess();
            }
            else
            {
                lblError.Visible = true;
                txtPassword.Text = "";
                txtUsername.Focus();
                txtUsername.SelectAll();
            }
        }

        private void btnConfirmPwd_Click(object sender, EventArgs e)
        {
            string newPass = txtNewPwd.Text;
            if (string.IsNullOrWhiteSpace(newPass) || newPass.Length < 4)
            {
                MessageBox.Show("La nuova password deve essere di almeno 4 caratteri.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // MOCK: Simuliamo che la password sia stata cambiata nel DB e procediamo
            MessageBox.Show("Password aggiornata con successo!", "Successo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            pnlChangePassword.Visible = false;
            LoginSuccess();
        }

        private void btnCancelPwd_Click(object sender, EventArgs e)
        {
            pnlChangePassword.Visible = false;
            txtNewPwd.Text = "";
            txtPassword.Text = "";
            txtPassword.Focus();
            pendingUser = "";
        }

        private void LoginSuccess()
        {
            lblError.Visible = false;
            canClose = true; 
            this.Hide();

            if (_hookID != IntPtr.Zero) UnhookWindowsHookEx(_hookID);
            MainForm mainForm = new MainForm();
            mainForm.FormClosed += (s, args) => 
            {
                _hookID = SetHook(_proc);
                txtUsername.Text = "";
                txtPassword.Text = "";
                txtNewPwd.Text = "";
                pnlChangePassword.Visible = false;
                canClose = false;
                this.Show();
                txtUsername.Select();
            };
            mainForm.Show();
        }
    }
}
