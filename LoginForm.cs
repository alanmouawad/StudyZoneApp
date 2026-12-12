using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public partial class LoginForm : Form
    {
        private Panel pnlHeader = default!;
        private PictureBox picLogo = default!;
        private TextBox txtUsername = default!;
        private TextBox txtPassword = default!;
        private Button btnLogin = default!;
        private Button btnExit = default!;
        private Label lblError = default!;

        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        public LoginForm()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        private void InitializeComponent()
        {
            this.pnlHeader = new Panel();
            this.picLogo = new PictureBox();
            this.txtUsername = new TextBox();
            this.txtPassword = new TextBox();
            this.btnLogin = new Button();
            this.btnExit = new Button();
            this.lblError = new Label();

            this.Size = new Size(350, 480);
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.White;
            this.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 25, 25));

            pnlHeader.BackColor = Color.FromArgb(23, 42, 69);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 130;

            picLogo.Size = new Size(150, 150);
            picLogo.Location = new Point((350 - picLogo.Width) / 2, 10);
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picLogo.BackColor = Color.Transparent;

            try
            {
                if (System.IO.File.Exists("logo.png"))
                {
                    picLogo.Image = Image.FromFile("logo.png");
                }
            }
            catch { }

            pnlHeader.Controls.Add(picLogo);

            txtUsername.Size = new Size(260, 35);
            txtUsername.Location = new Point(45, 170);
            txtUsername.Font = new Font("Segoe UI", 11);
            txtUsername.PlaceholderText = "المستخدم";

            txtPassword.Size = new Size(260, 35);
            txtPassword.Location = new Point(45, 230);
            txtPassword.Font = new Font("Segoe UI", 11);
            txtPassword.PlaceholderText = "كلمة المرور";
            txtPassword.UseSystemPasswordChar = true;

            lblError.Size = new Size(260, 25);
            lblError.Location = new Point(45, 275);
            lblError.ForeColor = Color.Red;
            lblError.Font = new Font("Segoe UI", 9);
            lblError.TextAlign = ContentAlignment.MiddleCenter;
            lblError.Visible = false;

            btnLogin.Size = new Size(260, 45);
            btnLogin.Location = new Point(45, 320);
            btnLogin.BackColor = Color.FromArgb(23, 42, 69);
            btnLogin.ForeColor = Color.White;
            btnLogin.Text = "دخول";
            btnLogin.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            btnLogin.FlatStyle = FlatStyle.Flat;
            btnLogin.Cursor = Cursors.Hand;
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += BtnLogin_Click;

            btnExit.Size = new Size(260, 40);
            btnExit.Location = new Point(45, 380);
            btnExit.Text = "إغلاق";
            btnExit.FlatStyle = FlatStyle.Flat;
            btnExit.FlatAppearance.BorderColor = Color.FromArgb(23, 42, 69);
            btnExit.Cursor = Cursors.Hand;
            btnExit.Click += (s, e) => Application.Exit();

            this.Controls.Add(pnlHeader);
            this.Controls.Add(txtUsername);
            this.Controls.Add(txtPassword);
            this.Controls.Add(lblError);
            this.Controls.Add(btnLogin);
            this.Controls.Add(btnExit);
        }

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Text;

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                lblError.Text = "يرجى إدخال اسم المستخدم وكلمة المرور";
                lblError.Visible = true;
                return;
            }

            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                string sql = "SELECT id, password FROM users WHERE username = @u LIMIT 1";
                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@u", user);

                int? userId = null;
                string? storedValue = null;

                using (var rdr = cmd.ExecuteReader())
                {
                    if (rdr.Read())
                    {
                        userId = rdr.GetInt32(0);
                        storedValue = rdr.IsDBNull(1) ? null : rdr.GetString(1);
                    }
                }

                if (userId == null || string.IsNullOrEmpty(storedValue))
                {
                    lblError.Text = "اسم المستخدم أو كلمة المرور غير صحيحة";
                    lblError.Visible = true;
                    return;
                }

                bool isHashedFormat = storedValue.Split('.').Length == 3;
                bool isValid = isHashedFormat
                    ? PasswordHasher.VerifyPassword(pass, storedValue)
                    : storedValue == pass;

                if (isValid)
                {
                    // Upgrade legacy plaintext password to PBKDF2 hash in place
                    if (!isHashedFormat)
                    {
                        string upgradedHash = PasswordHasher.HashPassword(pass);
                        using var updateCmd = new SqliteCommand("UPDATE users SET password = @p WHERE id = @id", conn);
                        updateCmd.Parameters.AddWithValue("@p", upgradedHash);
                        updateCmd.Parameters.AddWithValue("@id", userId.Value);
                        updateCmd.ExecuteNonQuery();
                    }

                    lblError.Visible = false;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    lblError.Text = "اسم المستخدم أو كلمة المرور غير صحيحة";
                    lblError.Visible = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Technical Error: " + ex.Message);
            }
        }
    }
}