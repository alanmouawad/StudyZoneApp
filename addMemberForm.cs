using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public class AddMemberForm : Form
    {
        private Color primaryBg = Color.FromArgb(20, 30, 50);
        private Color goldColor = Color.FromArgb(255, 215, 0);
        private Color inputBg = Color.FromArgb(30, 40, 60);
        private Color successColor = Color.FromArgb(40, 167, 69);
        private Color textColor = Color.White;

        private TextBox txtFullName, txtPhone, txtNationalId, txtAddress;
        private DateTimePicker dtpBirth;
        private ComboBox cbMemberType;
        private CheckBox chkPaySubscription; // الزر الجديد للتحقق من دفع الاشتراك

        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private extern static void ReleaseCapture();
        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private extern static void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int lParam);

        public AddMemberForm()
        {
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Size = new Size(460, 720); // زيادة الارتفاع قليلاً للـ CheckBox
            this.BackColor = primaryBg;
            this.FormBorderStyle = FormBorderStyle.None;

            // رسم الإطار الذهبي
            this.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(goldColor, 3f))
                {
                    p.Alignment = PenAlignment.Inset;
                    e.Graphics.DrawRectangle(p, 0, 0, this.Width - 1, this.Height - 1);
                }
            };

            this.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    ReleaseCapture();
                    SendMessage(this.Handle, 0x112, 0xf012, 0);
                }
            };

            // العنوان العلوي

            Label lblHeader = new Label

            {

                Text = "إضافة منتسب جديد",

                Font = new Font("Segoe UI Semibold", 18, FontStyle.Bold),

                ForeColor = goldColor,

                Size = new Size(460, 50),

                Location = new Point(0, 25),

                TextAlign = ContentAlignment.MiddleCenter,

                BackColor = Color.Transparent

            };

            this.Controls.Add(lblHeader);

            int startY = 85;
            int spacing = 75;
            int fieldX = 40;

            txtFullName = CreateStyledField(":الاسم الثلاثي", startY, fieldX);

            txtPhone = CreateStyledField(":موبايل", startY + spacing, fieldX);
            txtPhone.Text = "963";
            txtPhone.MaxLength = 12;
            txtPhone.KeyPress += OnlyNumbers_KeyPress;
            txtPhone.TextChanged += TxtPhone_ProtectPrefix;
            txtPhone.KeyDown += TxtPhone_PreventBackspacingPrefix;

            CreateLabel(":تاريخ الميلاد", startY + (spacing * 2), fieldX);
            dtpBirth = new DateTimePicker
            {
                Size = new Size(380, 35),
                Location = new Point(fieldX, startY + (spacing * 2) + 25),
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI Semibold", 12)
            };
            this.Controls.Add(dtpBirth);

            txtNationalId = CreateStyledField(":الرقم الوطني", startY + (spacing * 3), fieldX);
            txtNationalId.MaxLength = 11;
            txtNationalId.KeyPress += OnlyNumbers_KeyPress;

            txtAddress = CreateStyledField(":العنوان", startY + (spacing * 4), fieldX);

            CreateLabel(":التصنيف", startY + (spacing * 5), fieldX);
            cbMemberType = new ComboBox
            {
                Size = new Size(380, 35),
                Location = new Point(fieldX, startY + (spacing * 5) + 25),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = inputBg,
                ForeColor = textColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11)
            };
            cbMemberType.Items.AddRange(new string[] { "طالب مدرسة", "طالب جامعة", "عامل أونلاين", "غير ذلك" });
            cbMemberType.SelectedIndex = 0;
            this.Controls.Add(cbMemberType);

            // --- إضافة زر الـ CheckBox لدفع الاشتراك ---
            chkPaySubscription = new CheckBox
            {
                Text = "تم دفع رسم الاشتراك الشهري (Cash)",
                Size = new Size(380, 30),
                Location = new Point(fieldX, startY + (spacing * 6) + 10),
                ForeColor = goldColor,
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
                RightToLeft = RightToLeft.Yes,
                Checked = true // افتراضياً مدفوع عند التسجيل الأول
            };
            this.Controls.Add(chkPaySubscription);

            AddActionButtons();
        }

        private void CreateLabel(string text, int y, int x)
        {
            Label lbl = new Label
            {
                Text = text,
                Size = new Size(380, 20),
                Location = new Point(x, y),
                TextAlign = ContentAlignment.TopRight,
                ForeColor = Color.LightGray,
                Font = new Font("Segoe UI Semibold", 9)
            };
            this.Controls.Add(lbl);
        }

        private TextBox CreateStyledField(string labelText, int y, int x)
        {
            CreateLabel(labelText, y, x);
            TextBox txt = new TextBox
            {
                Size = new Size(380, 35),
                Location = new Point(x, y + 25),
                BackColor = inputBg,
                ForeColor = textColor,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI Semibold", 12),
                TextAlign = HorizontalAlignment.Right
            };
            this.Controls.Add(txt);
            return txt;
        }

        private void OnlyNumbers_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        private void TxtPhone_ProtectPrefix(object sender, EventArgs e)
        {
            if (!txtPhone.Text.StartsWith("963"))
            {
                txtPhone.Text = "963";
                txtPhone.SelectionStart = txtPhone.Text.Length;
            }
        }

        private void TxtPhone_PreventBackspacingPrefix(object sender, KeyEventArgs e)
        {
            if (txtPhone.SelectionStart <= 3 && (e.KeyCode == Keys.Back || e.KeyCode == Keys.Delete)) e.SuppressKeyPress = true;
        }

        private void AddActionButtons()
        {
            Button btnSave = new Button

            {

                Text = "موافق",

                Size = new Size(120, 42),

                Location = new Point(240, 605),

                BackColor = successColor,

                ForeColor = Color.White,

                FlatStyle = FlatStyle.Flat,

                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),

                Cursor = Cursors.Hand

            };

            btnSave.Click += BtnSave_Click;



            Button btnCancel = new Button

            {

                Text = "إلغاء",

                Size = new Size(120, 42),

                Location = new Point(100, 605),

                BackColor = Color.FromArgb(80, 80, 90),

                ForeColor = Color.White,

                FlatStyle = FlatStyle.Flat,

                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),

                Cursor = Cursors.Hand

            };

            btnCancel.Click += (s, e) => {

                this.DialogResult = DialogResult.Cancel;

                this.Close();

            };



            this.Controls.Add(btnSave);

            this.Controls.Add(btnCancel);

        
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text) || txtPhone.Text.Trim() == "963" || string.IsNullOrWhiteSpace(txtNationalId.Text))
            {
                RoyalAlert.Show("يرجى إكمال البيانات الأساسية!", "تنبيه");
                return;
            }

            string nationalId = txtNationalId.Text.Trim();
            if (nationalId.Length != 11)
            {
                RoyalAlert.Show("الرقم الوطني يجب أن يكون 11 خانة!", "خطأ");
                return;
            }

            try
            {
                using (var conn = new SqliteConnection("Data Source=studyzone.db"))
                {
                    conn.Open();

                    // 1. التحقق من التكرار
                    string checkSql = "SELECT COUNT(*) FROM members WHERE national_id = @nid";
                    using (var checkCmd = new SqliteCommand(checkSql, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@nid", nationalId);
                        if ((long)checkCmd.ExecuteScalar() > 0)
                        {
                            RoyalAlert.Show("هذا الرقم الوطني مسجل مسبقاً!", "تكرار");
                            return;
                        }
                    }

                    // بدء Transaction لضمان حفظ العضو والاشتراك معاً أو لا شيء
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // 2. جلب قيمة الاشتراك من الإعدادات
                            double subFee = 0;
                            string settingsSql = "SELECT value FROM settings where key = 'min_charge'";
                            using (var setCmd = new SqliteCommand(settingsSql, conn, transaction))
                            {
                                var result = setCmd.ExecuteScalar();
                                if (result != null) subFee = Convert.ToDouble(result);
                            }

                            // 3. إدخال العضو
                            string memberSql = @"INSERT INTO members (member_code, full_name, birth_date, national_id, phone, address, member_type) 
                                               VALUES (@code, @name, @birth, @nid, @phone, @addr, @type);
                                               SELECT last_insert_rowid();";

                            long newMemberId;
                            using (var cmd = new SqliteCommand(memberSql, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@code", "SZ-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper());
                                cmd.Parameters.AddWithValue("@name", txtFullName.Text.Trim());
                                cmd.Parameters.AddWithValue("@birth", dtpBirth.Value.ToString("yyyy-MM-dd"));
                                cmd.Parameters.AddWithValue("@nid", nationalId);
                                cmd.Parameters.AddWithValue("@phone", txtPhone.Text.Trim());
                                cmd.Parameters.AddWithValue("@addr", txtAddress.Text.Trim());
                                cmd.Parameters.AddWithValue("@type", cbMemberType.SelectedItem?.ToString() ?? "غير ذلك");

                                newMemberId = (long)cmd.ExecuteScalar();
                            }

                            // 4. إذا تم اختيار دفع الاشتراك، سجل في جدول subscriptions
                            if (chkPaySubscription.Checked)
                            {
                                string subSql = @"INSERT INTO subscriptions (member_id, sub_type, start_date, end_date, price_paid, is_active) 
                                                VALUES (@mid, 'Cash', @start, @end, @price, 1)";

                                using (var subCmd = new SqliteCommand(subSql, conn, transaction))
                                {
                                    subCmd.Parameters.AddWithValue("@mid", newMemberId);
                                    subCmd.Parameters.AddWithValue("@start", DateTime.Now.ToString("yyyy-MM-dd"));
                                    subCmd.Parameters.AddWithValue("@end", DateTime.Now.AddMonths(1).ToString("yyyy-MM-dd"));
                                    subCmd.Parameters.AddWithValue("@price", subFee);
                                    subCmd.ExecuteNonQuery();
                                }
                            }

                            transaction.Commit();
                            this.DialogResult = DialogResult.OK;
                            this.Close();
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            throw ex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                RoyalAlert.Show("خطأ: " + ex.Message, "خطأ تقني");
            }
        }
    }
}