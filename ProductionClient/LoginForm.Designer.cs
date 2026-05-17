namespace ProductionClient
{
    partial class LoginForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.pnlCenter = new System.Windows.Forms.Panel();
            this.pnlChangePassword = new System.Windows.Forms.Panel();
            this.lblChangePwdTitle = new System.Windows.Forms.Label();
            this.lblChangePwdDesc = new System.Windows.Forms.Label();
            this.pnlNewPwd = new System.Windows.Forms.Panel();
            this.txtNewPwd = new System.Windows.Forms.TextBox();
            this.btnConfirmPwd = new System.Windows.Forms.Button();
            this.btnCancelPwd = new System.Windows.Forms.Button();
            
            this.lblError = new System.Windows.Forms.Label();
            this.btnLogin = new System.Windows.Forms.Button();
            this.pnlPassword = new System.Windows.Forms.Panel();
            this.txtPassword = new System.Windows.Forms.TextBox();
            this.lblPassword = new System.Windows.Forms.Label();
            this.pnlUsername = new System.Windows.Forms.Panel();
            this.txtUsername = new System.Windows.Forms.TextBox();
            this.lblUsername = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblVersionStatus = new System.Windows.Forms.Label();
            
            this.pnlCenter.SuspendLayout();
            this.pnlChangePassword.SuspendLayout();
            this.pnlNewPwd.SuspendLayout();
            this.pnlPassword.SuspendLayout();
            this.pnlUsername.SuspendLayout();
            this.SuspendLayout();
            
            this.pnlCenter.Controls.Add(this.lblVersionStatus);
            this.pnlCenter.Controls.Add(this.pnlChangePassword);
            this.pnlCenter.Controls.Add(this.lblError);
            this.pnlCenter.Controls.Add(this.btnLogin);
            this.pnlCenter.Controls.Add(this.pnlPassword);
            this.pnlCenter.Controls.Add(this.lblPassword);
            this.pnlCenter.Controls.Add(this.pnlUsername);
            this.pnlCenter.Controls.Add(this.lblUsername);
            this.pnlCenter.Controls.Add(this.lblTitle);
            this.pnlCenter.Location = new System.Drawing.Point(200, 50);
            this.pnlCenter.Name = "pnlCenter";
            this.pnlCenter.Size = new System.Drawing.Size(500, 600);
            this.pnlCenter.TabIndex = 0;
            this.pnlCenter.TabStop = false;

            // pnlChangePassword
            this.pnlChangePassword.BackColor = System.Drawing.Color.FromArgb(25, 25, 25);
            this.pnlChangePassword.Controls.Add(this.lblChangePwdTitle);
            this.pnlChangePassword.Controls.Add(this.lblChangePwdDesc);
            this.pnlChangePassword.Controls.Add(this.pnlNewPwd);
            this.pnlChangePassword.Controls.Add(this.btnConfirmPwd);
            this.pnlChangePassword.Controls.Add(this.btnCancelPwd);
            this.pnlChangePassword.Location = new System.Drawing.Point(0, 0);
            this.pnlChangePassword.Name = "pnlChangePassword";
            this.pnlChangePassword.Size = new System.Drawing.Size(500, 600);
            this.pnlChangePassword.TabIndex = 10;
            this.pnlChangePassword.Visible = false;

            // lblChangePwdTitle
            this.lblChangePwdTitle.AutoSize = true;
            this.lblChangePwdTitle.Font = new System.Drawing.Font("Segoe UI", 20F, System.Drawing.FontStyle.Bold);
            this.lblChangePwdTitle.ForeColor = System.Drawing.Color.White;
            this.lblChangePwdTitle.Location = new System.Drawing.Point(40, 60);
            this.lblChangePwdTitle.Text = "Cambio Password";

            // lblChangePwdDesc
            this.lblChangePwdDesc.AutoSize = true;
            this.lblChangePwdDesc.Font = new System.Drawing.Font("Segoe UI", 12F);
            this.lblChangePwdDesc.ForeColor = System.Drawing.Color.Gray;
            this.lblChangePwdDesc.Location = new System.Drawing.Point(42, 110);
            this.lblChangePwdDesc.Text = "Inserisci una nuova password.";

            // pnlNewPwd
            this.pnlNewPwd.BackColor = System.Drawing.Color.FromArgb(35, 35, 35);
            this.pnlNewPwd.Controls.Add(this.txtNewPwd);
            this.pnlNewPwd.Location = new System.Drawing.Point(45, 180);
            this.pnlNewPwd.Size = new System.Drawing.Size(400, 60);

            // txtNewPwd
            this.txtNewPwd.BackColor = System.Drawing.Color.FromArgb(35, 35, 35);
            this.txtNewPwd.ForeColor = System.Drawing.Color.White;
            this.txtNewPwd.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtNewPwd.Font = new System.Drawing.Font("Segoe UI", 18F);
            this.txtNewPwd.Location = new System.Drawing.Point(10, 10);
            this.txtNewPwd.PasswordChar = '•';
            this.txtNewPwd.Size = new System.Drawing.Size(380, 40);

            // btnConfirmPwd
            this.btnConfirmPwd.BackColor = System.Drawing.Color.FromArgb(0, 122, 204);
            this.btnConfirmPwd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnConfirmPwd.ForeColor = System.Drawing.Color.White;
            this.btnConfirmPwd.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold);
            this.btnConfirmPwd.Location = new System.Drawing.Point(45, 260);
            this.btnConfirmPwd.Size = new System.Drawing.Size(400, 60);
            this.btnConfirmPwd.Text = "CONFERMA";
            this.btnConfirmPwd.Click += new System.EventHandler(this.btnConfirmPwd_Click);

            // btnCancelPwd
            this.btnCancelPwd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCancelPwd.ForeColor = System.Drawing.Color.Gray;
            this.btnCancelPwd.Font = new System.Drawing.Font("Segoe UI", 12F);
            this.btnCancelPwd.Location = new System.Drawing.Point(45, 330);
            this.btnCancelPwd.Size = new System.Drawing.Size(400, 40);
            this.btnCancelPwd.Text = "Annulla";
            this.btnCancelPwd.Click += new System.EventHandler(this.btnCancelPwd_Click);

            // lblTitle
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 26F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(0, 122, 204);
            this.lblTitle.Location = new System.Drawing.Point(50, 40);
            this.lblTitle.Text = "ACCESSO MES";

            // lblUsername
            this.lblUsername.AutoSize = true;
            this.lblUsername.Font = new System.Drawing.Font("Segoe UI", 14F);
            this.lblUsername.ForeColor = System.Drawing.Color.Gray;
            this.lblUsername.Location = new System.Drawing.Point(50, 130);
            this.lblUsername.Text = "Codice Badge / User";

            // pnlUsername
            this.pnlUsername.BackColor = System.Drawing.Color.FromArgb(35, 35, 35);
            this.pnlUsername.Controls.Add(this.txtUsername);
            this.pnlUsername.Location = new System.Drawing.Point(50, 170);
            this.pnlUsername.Size = new System.Drawing.Size(400, 60);
            this.pnlUsername.TabIndex = 1;
            this.pnlUsername.TabStop = false;

            // txtUsername
            this.txtUsername.BackColor = System.Drawing.Color.FromArgb(35, 35, 35);
            this.txtUsername.ForeColor = System.Drawing.Color.White;
            this.txtUsername.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtUsername.Font = new System.Drawing.Font("Segoe UI", 18F);
            this.txtUsername.Location = new System.Drawing.Point(10, 10);
            this.txtUsername.Size = new System.Drawing.Size(380, 40);
            this.txtUsername.TabIndex = 0;
            this.txtUsername.TabStop = true;
            this.txtUsername.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txt_KeyDown);

            // lblPassword
            this.lblPassword.AutoSize = true;
            this.lblPassword.Font = new System.Drawing.Font("Segoe UI", 14F);
            this.lblPassword.ForeColor = System.Drawing.Color.Gray;
            this.lblPassword.Location = new System.Drawing.Point(50, 260);
            this.lblPassword.Text = "Password";

            // pnlPassword
            this.pnlPassword.BackColor = System.Drawing.Color.FromArgb(35, 35, 35);
            this.pnlPassword.Controls.Add(this.txtPassword);
            this.pnlPassword.Location = new System.Drawing.Point(50, 300);
            this.pnlPassword.Size = new System.Drawing.Size(400, 60);
            this.pnlPassword.TabIndex = 2;
            this.pnlPassword.TabStop = false;

            // txtPassword
            this.txtPassword.BackColor = System.Drawing.Color.FromArgb(35, 35, 35);
            this.txtPassword.ForeColor = System.Drawing.Color.White;
            this.txtPassword.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtPassword.Font = new System.Drawing.Font("Segoe UI", 18F);
            this.txtPassword.Location = new System.Drawing.Point(10, 10);
            this.txtPassword.PasswordChar = '•';
            this.txtPassword.Size = new System.Drawing.Size(380, 40);
            this.txtPassword.TabIndex = 1;
            this.txtPassword.TabStop = true;
            this.txtPassword.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txt_KeyDown);

            // btnLogin
            this.btnLogin.BackColor = System.Drawing.Color.FromArgb(0, 122, 204);
            this.btnLogin.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLogin.ForeColor = System.Drawing.Color.White;
            this.btnLogin.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold);
            this.btnLogin.Location = new System.Drawing.Point(50, 420);
            this.btnLogin.Size = new System.Drawing.Size(400, 70);
            this.btnLogin.TabIndex = 3;
            this.btnLogin.TabStop = true;
            this.btnLogin.Text = "ACCEDI";
            this.btnLogin.Click += new System.EventHandler(this.btnLogin_Click);

            // lblError
            this.lblError.AutoSize = true;
            this.lblError.Font = new System.Drawing.Font("Segoe UI", 12F);
            this.lblError.ForeColor = System.Drawing.Color.IndianRed;
            this.lblError.Location = new System.Drawing.Point(50, 370);
            this.lblError.Text = "Credenziali non valide";
            // lblVersionStatus
            this.lblVersionStatus.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular);
            this.lblVersionStatus.ForeColor = System.Drawing.Color.Gray;
            this.lblVersionStatus.Location = new System.Drawing.Point(50, 510);
            this.lblVersionStatus.Size = new System.Drawing.Size(400, 40);
            this.lblVersionStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblVersionStatus.Text = "Verifica stato applicazione...";

            // LoginForm
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(15, 15, 15);
            this.ClientSize = new System.Drawing.Size(900, 700);
            this.Controls.Add(this.pnlCenter);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "LoginForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Login MES";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Load += new System.EventHandler(this.LoginForm_Load);
            this.pnlCenter.ResumeLayout(false);
            this.pnlCenter.PerformLayout();
            this.pnlChangePassword.ResumeLayout(false);
            this.pnlChangePassword.PerformLayout();
            this.pnlNewPwd.ResumeLayout(false);
            this.pnlNewPwd.PerformLayout();
            this.pnlPassword.ResumeLayout(false);
            this.pnlPassword.PerformLayout();
            this.pnlUsername.ResumeLayout(false);
            this.pnlUsername.PerformLayout();
            this.ResumeLayout(false);
        }

        private System.Windows.Forms.Panel pnlCenter;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Panel pnlUsername;
        private System.Windows.Forms.TextBox txtUsername;
        private System.Windows.Forms.Label lblUsername;
        private System.Windows.Forms.Panel pnlPassword;
        private System.Windows.Forms.TextBox txtPassword;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.Button btnLogin;
        private System.Windows.Forms.Label lblError;
        
        private System.Windows.Forms.Panel pnlChangePassword;
        private System.Windows.Forms.Label lblChangePwdTitle;
        private System.Windows.Forms.Label lblChangePwdDesc;
        private System.Windows.Forms.Panel pnlNewPwd;
        private System.Windows.Forms.TextBox txtNewPwd;
        private System.Windows.Forms.Button btnConfirmPwd;
        private System.Windows.Forms.Button btnCancelPwd;
        private System.Windows.Forms.Label lblVersionStatus;
    }
}
