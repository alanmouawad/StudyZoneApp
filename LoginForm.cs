using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public partial class LoginForm : Form
    {
        // --- الحقول الخاصة بالعناصر (تعريف شامل لمنع أخطاء CS0103) ---
        private Panel pnlHeader = default!;
        private PictureBox picLogo = default!;
        private TextBox txtUsername = default!;
        private TextBox txtPassword = default!;
        private Button btnLogin = default!;
        private Button btnExit = default!;
        private Label lblError = default!;
        private string dbPath = "Data Source=studyzone.db";

        // استيراد دالة لعمل زوايا مستديرة للفورم
        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        public LoginForm()
        {
            InitializeComponent(); 
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        // --- دالة بناء الواجهة ---
        private void InitializeComponent()
        {
            this.pnlHeader = new Panel();
            this.picLogo = new PictureBox();
            this.txtUsername = new TextBox();
            this.txtPassword = new TextBox();
            this.btnLogin = new Button();
            this.btnExit = new Button();
            this.lblError = new Label();

            // إعدادات الفورم الأساسية
            this.Size = new Size(350, 480);
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.White;
            this.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 25, 25));

            // --- الجزء العلوي (Header) ---
            pnlHeader.BackColor = Color.FromArgb(23, 42, 69); // اللون الكحلي الداكن المتناسق مع تطبيقك
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 130; // زيادة الارتفاع ليعطي مساحة مريحة للوجو

            // --- إعدادات اللوغو (بدلاً من العنوان النصي) ---
            picLogo.Size = new Size(150, 150); 
            // وضع اللوغو في منتصف الـ Panel تماماً
            picLogo.Location = new Point((350 - picLogo.Width) / 2, 10); 
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picLogo.BackColor = Color.Transparent;
            
            try {
                // سيحاول البرنامج تحميل الصورة من مجلد البرنامج
                if (System.IO.File.Exists("logo.png")) {
                    picLogo.Image = Image.FromFile("logo.png");
                }
            } catch { /* يترك فارغاً إذا تعذر التحميل */ }

            pnlHeader.Controls.Add(picLogo);

            // --- حقل اسم المستخدم (Username) ---
            txtUsername.Size = new Size(260, 35);
            txtUsername.Location = new Point(45, 170); // إزاحة للأسفل قليلاً بعد الهيدر
            txtUsername.Font = new Font("Segoe UI", 11);
            txtUsername.PlaceholderText = "المستخدم";

            // --- حقل كلمة المرور (Password) ---
            txtPassword.Size = new Size(260, 35);
            txtPassword.Location = new Point(45, 230);
            txtPassword.Font = new Font("Segoe UI", 11);
            txtPassword.PlaceholderText = "كلمة المرور";
            txtPassword.UseSystemPasswordChar = true;

            // --- رسالة الخطأ ---
            lblError.Size = new Size(260, 25);
            lblError.Location = new Point(45, 275);
            lblError.ForeColor = Color.Red;
            lblError.Font = new Font("Segoe UI", 9);
            lblError.TextAlign = ContentAlignment.MiddleCenter;
            lblError.Visible = false;

            // --- زر الدخول (Log in) ---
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

            // --- زر الخروج (Cancel) ---
            btnExit.Size = new Size(260, 40);
            btnExit.Location = new Point(45, 380);
            btnExit.Text = "إغلاق";
            btnExit.FlatStyle = FlatStyle.Flat;
            btnExit.FlatAppearance.BorderColor = Color.FromArgb(23, 42, 69);
            btnExit.Cursor = Cursors.Hand;
            btnExit.Click += (s, e) => Application.Exit();

            // إضافة العناصر للفورم
            this.Controls.Add(pnlHeader);
            this.Controls.Add(txtUsername);
            this.Controls.Add(txtPassword);
            this.Controls.Add(lblError);
            this.Controls.Add(btnLogin);
            this.Controls.Add(btnExit);
        }

        // --- المنطق البرمجي للتحقق من البيانات ---
        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                lblError.Text = "Please fill all fields";
                lblError.Visible = true;
                return;
            }

            try
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    string sql = "SELECT COUNT(*) FROM users WHERE username = @u AND password = @p";
                    using (var cmd = new SqliteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@u", user);
                        cmd.Parameters.AddWithValue("@p", pass);
                        
                        int result = Convert.ToInt32(cmd.ExecuteScalar());

                        if (result > 0)
                        {
                            this.DialogResult = DialogResult.OK; 
                            this.Close();
                        }
                        else
                        {
                            lblError.Text = "Invalid username or password";
                            lblError.Visible = true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Technical Error: " + ex.Message);
            }
        }
    }
}