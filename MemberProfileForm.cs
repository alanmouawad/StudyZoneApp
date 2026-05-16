using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Data;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public class MemberProfileForm : Form
    {
        private int _memberId;
        private string dbPath = "Data Source=studyzone.db";

        // ---  الألوان  ---
        private Color navyDeep = Color.FromArgb(10, 25, 45);
        private Color navyPanel = Color.FromArgb(15, 35, 65);
        private Color goldAccent = Color.FromArgb(212, 175, 55);
        private Color goldDark = Color.FromArgb(160, 130, 40);
        private Color whiteSoft = Color.FromArgb(245, 245, 245);
        private Color inputBg = Color.FromArgb(25, 50, 85);

        private TextBox txtName, txtPhone, txtNationalId, txtAddress;
        private DateTimePicker dtpBirthDate;
        private NumericUpDown numRechargeAmount;
        private ComboBox cbMemberType;
        private Label lblPoints, lblWalletBalance, lblHeaderName;
        private DataGridView gridVisits;

        // لاستدعاء فتح الروزنامة برمجياً
        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int VK_DOWN = 0x28;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000;
                return cp;
            }
        }

        public MemberProfileForm(int memberId)
        {
            this._memberId = memberId;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);
            this.DoubleBuffered = true;

            InitializeComponent();
            LoadMemberData();
            LoadVisitHistory();
            CheckAndRenewSubscription();
        }

        private void InitializeComponent()
        {
            this.Text = "بروفايل المنتسب | Study Zone";
            this.Size = new Size(1300, 900);
            this.BackColor = navyDeep;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            this.Font = new Font("Segoe UI Semibold", 10);
            this.StartPosition = FormStartPosition.CenterScreen;

            // --- 1. الهيدر العلوي ---
            Panel headerPanel = new Panel { Dock = DockStyle.Top, Height = 110, Padding = new Padding(0) };

            lblHeaderName = new Label
            {
                Text = "جاري التحميل... / ID: 0000",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 22, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };

            headerPanel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int lineWidth = (int)(headerPanel.Width * 0.6);
                int startX = (headerPanel.Width - lineWidth) / 2;
                Rectangle gradRect = new Rectangle(startX, headerPanel.Height - 15, lineWidth, 3);
                using (LinearGradientBrush brush = new LinearGradientBrush(gradRect, Color.Transparent, goldAccent, 180f))
                {
                    ColorBlend blend = new ColorBlend();
                    blend.Colors = new Color[] { Color.Transparent, goldAccent, Color.Transparent };
                    blend.Positions = new float[] { 0.0f, 0.5f, 1.0f };
                    brush.InterpolationColors = blend;
                    e.Graphics.FillRectangle(brush, gradRect);
                }
                
            };
            headerPanel.Controls.Add(lblHeaderName);

            // --- 2. اللوحة الجانبية ---
            Panel sidePanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 380,
                BackColor = navyPanel,
                Padding = new Padding(20, 15, 20, 15)
            };

            // تم عكس ترتيب الإضافة هنا ليظهر في الواجهة من الأعلى للأسفل:
            // الاسم -> الموبايل -> الميلاد -> القومية -> العنوان -> التصنيف -> الزر

            Button btnUpdate = CreateStyledButton("حفظ التغييرات في البروفايل", goldAccent, navyDeep);
            btnUpdate.Dock = DockStyle.Top;
            btnUpdate.Height = 50;
            btnUpdate.Click += BtnUpdate_Click;

            Panel btnSpacer = new Panel { Dock = DockStyle.Top, Height = 20 };
            // إضافة الزر والمساحة بعد الحقول (لأنها Dock.Top ستظهر تحتها)
            sidePanel.Controls.Add(btnSpacer);
            sidePanel.Controls.Add(btnUpdate);

            cbMemberType = CreateRoyalCombo(sidePanel, "تصنيف المنتسب:");
            txtAddress = CreateRoyalInput(sidePanel, "العنوان:");
            txtNationalId = CreateRoyalInput(sidePanel, "الرقم الوطني:");
            txtNationalId.MaxLength = 11;
            txtNationalId.KeyPress += NumericOnly_KeyPress;
            dtpBirthDate = CreateRoyalDateInput(sidePanel, "تاريخ الميلاد:");
            txtPhone = CreateRoyalInput(sidePanel, "رقم الموبايل:");
            txtPhone.KeyPress += NumericOnly_KeyPress;
            txtName = CreateRoyalInput(sidePanel, "الاسم الثلاثي:");



            // --- 3. اللوحة الرئيسية (الجدول) ---
            Panel mainContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 20) };
            GroupBox groupGrid = new GroupBox
            {
                Text = " سجل النشاطات والزيارات ",
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            gridVisits = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = navyDeep,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(40, 60, 90),
                RowTemplate = { Height = 40 }
            };
            SetupGridStyle();
            groupGrid.Controls.Add(gridVisits);

            // --- 4. الجزء السفلي ---
            Panel bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 140, Padding = new Padding(0, 15, 0, 0) };
            TableLayoutPanel bottomLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));

            Panel pnlWallet = CreateStatBox("الرصيد المتاح", "0 S.P", Color.White, out lblWalletBalance);
            Panel pnlPoints = CreateStatBox("نقاط الولاء", "0", goldAccent, out lblPoints);
            Panel pnlRecharge = CreateRechargePanel();

            bottomLayout.Controls.Add(pnlWallet, 0, 0);
            bottomLayout.Controls.Add(pnlPoints, 1, 0);
            bottomLayout.Controls.Add(pnlRecharge, 2, 0);
            bottomPanel.Controls.Add(bottomLayout);

            mainContainer.Controls.Add(groupGrid);
            mainContainer.Controls.Add(bottomPanel);

            this.Controls.Add(mainContainer);
            this.Controls.Add(sidePanel);
            this.Controls.Add(headerPanel);
            
            
        }

        private Panel CreateRechargePanel()
        {
            Panel pnl = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(20, 40, 70), Margin = new Padding(5), BorderStyle = BorderStyle.FixedSingle };
            Label lbl = new Label { Text = "شحن سريع للمحفظة", ForeColor = goldAccent, Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleCenter, Height = 30 };
            numRechargeAmount = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                BackColor = inputBg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold),
                BorderStyle = BorderStyle.None,
                Maximum = 1000000,
                TextAlign = HorizontalAlignment.Center
            };
            Button btn = CreateStyledButton("تأكيد الشحن", goldAccent, navyDeep);
            btn.Dock = DockStyle.Bottom; btn.Height = 40;
            btn.Click += BtnRecharge_Click;
            pnl.Controls.Add(numRechargeAmount); pnl.Controls.Add(lbl); pnl.Controls.Add(btn);
            return pnl;
        }

        private TextBox CreateRoyalInput(Panel parent, string labelText)
        {
            Panel container = new Panel { Dock = DockStyle.Top, Height = 75, Padding = new Padding(0, 5, 0, 5) };
            Label lbl = new Label { Text = labelText, ForeColor = Color.Silver, Dock = DockStyle.Top, Height = 25, Font = new Font("Segoe UI Semibold", 9) };
            TextBox txt = new TextBox
            {
                Dock = DockStyle.Top,
                BackColor = inputBg,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI Semibold", 11)
            };
            container.Controls.Add(txt); container.Controls.Add(lbl);
            parent.Controls.Add(container);
            return txt;
        }

        private DateTimePicker CreateRoyalDateInput(Panel parent, string labelText)
        {
            Panel container = new Panel { Dock = DockStyle.Top, Height = 75, Padding = new Padding(0, 5, 0, 5) };
            Label lbl = new Label { Text = labelText, ForeColor = Color.Silver, Dock = DockStyle.Top, Height = 25, Font = new Font("Segoe UI Semibold", 9) };
            DateTimePicker dtp = new DateTimePicker
            {
                Dock = DockStyle.Top,
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI Semibold", 11),
                BackColor = inputBg,
                CalendarForeColor = Color.White
            };

            // فتح الروزنامة عند الضغط
            dtp.MouseDown += (s, e) =>
            {
                SendMessage(dtp.Handle, WM_SYSKEYDOWN, VK_DOWN, 0);
            };

            container.Controls.Add(dtp); container.Controls.Add(lbl);
            parent.Controls.Add(container);
            return dtp;
        }

        private ComboBox CreateRoyalCombo(Panel parent, string labelText)
        {
            Panel container = new Panel { Dock = DockStyle.Top, Height = 75, Padding = new Padding(0, 5, 0, 5) };
            Label lbl = new Label { Text = labelText, ForeColor = Color.Silver, Dock = DockStyle.Top, Height = 25, Font = new Font("Segoe UI Semibold", 9) };
            ComboBox cb = new ComboBox
            {
                Dock = DockStyle.Top,
                BackColor = inputBg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI Semibold", 11)
            };
            cb.Items.AddRange(new string[] { "طالب مدرسة", "طالب جامعة", "عامل أونلاين", "غير ذلك" });
            container.Controls.Add(cb); container.Controls.Add(lbl);
            parent.Controls.Add(container);
            return cb;
        }

        private void SetupGridStyle()

        {

            gridVisits.DefaultCellStyle.BackColor = navyPanel;

            gridVisits.DefaultCellStyle.ForeColor = Color.White;

            gridVisits.DefaultCellStyle.SelectionBackColor = goldAccent;

            gridVisits.DefaultCellStyle.SelectionForeColor = navyDeep;



            // الهيدر - موحد لكل الأعمدة (بما فيها الدخول)

            gridVisits.ColumnHeadersDefaultCellStyle.BackColor = navyDeep;

            gridVisits.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;

            gridVisits.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold);

            gridVisits.ColumnHeadersDefaultCellStyle.SelectionBackColor = navyDeep; // لمنع تغير اللون عند الضغط

            gridVisits.ColumnHeadersHeight = 45;

            gridVisits.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;

        }



        private Panel CreateStatBox(string title, string value, Color valColor, out Label valueLabel)
        {
            Panel card = new Panel { Dock = DockStyle.Fill, Margin = new Padding(5), BackColor = Color.FromArgb(25, 50, 90), BorderStyle = BorderStyle.FixedSingle };
            valueLabel = new Label { Text = value, ForeColor = valColor, Font = new Font("Segoe UI Semibold", 16, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            Label lblT = new Label { Text = title, ForeColor = Color.Silver, Dock = DockStyle.Top, Height = 25, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Semibold", 9) };
            card.Controls.Add(valueLabel); card.Controls.Add(lblT);
            return card;
        }

        private Button CreateStyledButton(string text, Color bg, Color fg)
        {
            return new Button { Text = text, BackColor = bg, ForeColor = fg, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold) };
        }

        private void NumericOnly_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        private void LoadMemberData()
        {
            try
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    using (var cmd = new SqliteCommand("SELECT * FROM members WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", _memberId);
                        using (var rdr = cmd.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                string fullName = rdr["full_name"].ToString();
                                lblHeaderName.Text = $"{fullName} / {rdr["member_code"]}";
                                txtName.Text = fullName;
                                txtPhone.Text = rdr["phone"].ToString();
                                txtNationalId.Text = rdr["national_id"].ToString();
                                txtAddress.Text = rdr["address"].ToString();
                                cbMemberType.SelectedItem = rdr["member_type"].ToString();
                                lblPoints.Text = rdr["total_points"].ToString();
                                decimal.TryParse(rdr["wallet_balance"]?.ToString(), out decimal bal);
                                lblWalletBalance.Text = bal.ToString("N0") + " ل.س";

                                if (DateTime.TryParse(rdr["birth_date"]?.ToString(), out DateTime dob))
                                    dtpBirthDate.Value = dob;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void LoadVisitHistory()
        {
            DataTable dt = new DataTable();
            try
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    string sql = @"SELECT 
                                    strftime('%Y-%m-%d', entry_time) as 'اليوم', 
                                    CASE 
                                        WHEN entry_time = exit_time AND (seat_number = 0 OR seat_number IS NULL) 
                                        THEN '---' 
                                        ELSE strftime('%H:%M', entry_time) 
                                    END as 'ساعة الدخول',
                                    CASE 
                                        WHEN entry_time = exit_time AND (seat_number = 0 OR seat_number IS NULL) 
                                        THEN 'تجديد اشتراك' 
                                        ELSE COALESCE(strftime('%H:%M', exit_time), 'قيد الجلسة') 
                                    END as 'ساعة الخروج', 
                                    CASE 
                                        WHEN seat_number = 0 OR seat_number IS NULL THEN 'إدارة' 
                                        ELSE CAST(seat_number AS TEXT) 
                                    END as 'رقم المقعد', 
                                    COALESCE(cost, 0) as 'التكلفة' 
                                FROM visits 
                                WHERE member_id = @id 
                                ORDER BY id DESC";
                    using (var cmd = new SqliteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", _memberId);
                        dt.Load(cmd.ExecuteReader());
                    }
                }
                gridVisits.DataSource = dt;
                // التأكد من تطبيق التنسيق بعد تحميل البيانات
                gridVisits.ColumnHeadersDefaultCellStyle.BackColor = navyDeep;
                gridVisits.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            }
            catch { }
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text)) return;
            try
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    string sql = @"UPDATE members SET full_name=@name, phone=@phone, national_id=@nid, address=@addr, member_type=@type, birth_date=@dob WHERE id=@id";
                    using (var cmd = new SqliteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@phone", txtPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@nid", txtNationalId.Text.Trim());
                        cmd.Parameters.AddWithValue("@addr", txtAddress.Text.Trim());
                        cmd.Parameters.AddWithValue("@dob", dtpBirthDate.Value.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@type", cbMemberType.SelectedItem?.ToString() ?? "");
                        cmd.Parameters.AddWithValue("@id", _memberId);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadMemberData();
                System.Media.SystemSounds.Question.Play();
                RoyalAlert.Show("تم تحديث البروفايل بنجاح");
            }
            catch (Exception ex)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show("فشل: " + ex.Message);
            }
        }

        private void BtnRecharge_Click(object sender, EventArgs e)
        {
            if (numRechargeAmount.Value <= 0) return;
            System.Media.SystemSounds.Question.Play();
            if (RoyalAlert.Show($"تأكيد شحن {numRechargeAmount.Value:N0} ل.س؟", "تأكيد", true) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = new SqliteConnection(dbPath))
                    {
                        conn.Open();
                        string sql = "UPDATE members SET wallet_balance = wallet_balance + @amt WHERE id = @id";
                        using (var cmd = new SqliteCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@amt", numRechargeAmount.Value);
                            cmd.Parameters.AddWithValue("@id", _memberId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    numRechargeAmount.Value = 0; LoadMemberData();
                }
                catch (Exception ex)
                {
                    System.Media.SystemSounds.Hand.Play();
                    RoyalAlert.Show("خطأ: " + ex.Message);
                }
            }
        }
        // --- معالجة آخر تابعين باستخدام _memberId ---

        // --- حل مشكلة القفل والتعليق نهائياً ---

        private void CheckAndRenewSubscription()
        {
            // متغيرات لتخزين القيم المسترجعة لغلق الاتصال بسرعة
            string name = ""; double wallet = 0; double fee = 0;
            int currentSubId = 0; DateTime oldEnd = DateTime.Today;
            bool foundSubscription = false;

            try
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    // 1. جلب البيانات الأساسية (نستعمل القارئ ونغلقه فوراً)
                    using (var cmd = new SqliteCommand("SELECT full_name, wallet_balance FROM members WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", _memberId);
                        using (var rdr = cmd.ExecuteReader()) { if (rdr.Read()) { name = rdr.GetString(0); wallet = rdr.GetDouble(1); } }
                    }

                    // 2. جلب سعر التجديد
                    using (var cmd = new SqliteCommand("SELECT value FROM settings WHERE key = 'min_charge' LIMIT 1", conn))
                    {
                        var val = cmd.ExecuteScalar(); fee = val != null ? Convert.ToDouble(val) : 0;
                    }

                    // 3. فحص الاشتراك
                    string sqlSub = "SELECT sub_id, end_date FROM subscriptions WHERE member_id = @id AND is_active = 1 ORDER BY end_date DESC LIMIT 1";
                    using (var cmd = new SqliteCommand(sqlSub, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", _memberId);
                        using (var rdr = cmd.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                currentSubId = rdr.GetInt32(0);
                                oldEnd = DateTime.Parse(rdr.GetString(1));
                                foundSubscription = true;
                            }
                        }
                    }
                } // هنا تم إغلاق الاتصال وتحرير القاعدة تماماً

                if (foundSubscription)
                {
                    int days = (oldEnd - DateTime.Today).Days;
                    if (days <= 2)
                    {
                        string msg = days < 0 ? "منتهي" : $"ينتهي خلال {days} يوم";
                        if (RoyalAlert.Show($"{name}\nاشتراكك {msg}.\nتجديد الآن بخصم {fee:N0} ل.س؟", "نظام الاشتراكات", true) == DialogResult.Yes)
                        {
                            if (wallet >= fee) ProcessInstantRenewal(_memberId, currentSubId, fee, oldEnd);
                            else RoyalAlert.Show("الرصيد غير كافٍ!");
                        }
                    }
                }
            }
            catch (Exception ex) { Console.WriteLine("Check Error: " + ex.Message); }
        }

        private void ProcessInstantRenewal(int memberId, int oldSubId, double amount, DateTime oldEndDate)
        {
            try
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    // تعيين مهلة انتظار لمنع خطأ Busy
                    //  using (var cmdBusy = new SqliteCommand("PRAGMA busy_timeout = 10000;", conn)) { cmdBusy.ExecuteNonQuery(); }

                    using (var trans = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. خصم المحفظة
                            using (var cmd = new SqliteCommand("UPDATE members SET wallet_balance = wallet_balance - @a WHERE id = @id", conn, trans))
                            { cmd.Parameters.AddWithValue("@a", (decimal)amount); cmd.Parameters.AddWithValue("@id", memberId); cmd.ExecuteNonQuery(); }

                            // 2. إيقاف القديم
                            using (var cmd = new SqliteCommand("UPDATE subscriptions SET is_active = 0 WHERE sub_id = @sid", conn, trans))
                            { cmd.Parameters.AddWithValue("@sid", oldSubId); cmd.ExecuteNonQuery(); }

                            // 3. إضافة الجديد
                            DateTime start = oldEndDate > DateTime.Today ? oldEndDate : DateTime.Today;
                            DateTime end = start.AddMonths(1);
                            string ins = "INSERT INTO subscriptions (member_id, sub_type, start_date, end_date, price_paid, is_active) VALUES (@m, 'Wallet', @s, @e, @p, 1)";
                            using (var cmd = new SqliteCommand(ins, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@m", memberId); cmd.Parameters.AddWithValue("@s", start.ToString("yyyy-MM-dd"));
                                cmd.Parameters.AddWithValue("@e", end.ToString("yyyy-MM-dd")); cmd.Parameters.AddWithValue("@p", amount);
                                cmd.ExecuteNonQuery();
                            }
                            // 3. من أجل أن يظهر في السجل المالي 
                            string in4 = "INSERT INTO visits (member_id, seat_number, entry_time, exit_time, duration_minutes, cost) VALUES (@m, '0', @s, @e, 0, @a)";
                            using (var cmd = new SqliteCommand(in4, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@m", memberId); cmd.Parameters.AddWithValue("@s", DateTime.Today.ToString("yyyy-MM-dd"));
                                cmd.Parameters.AddWithValue("@e", DateTime.Today.ToString("yyyy-MM-dd")); cmd.Parameters.AddWithValue("@a", amount);
                                cmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                            RoyalAlert.Show("تم التجديد بنجاح.");
                            LoadMemberData(); // تحديث الواجهة
                        }
                        catch { trans.Rollback(); throw; }
                    }
                }
            }
            catch (Exception ex) { RoyalAlert.Show("خطأ في التجديد: " + ex.Message); }
        }
    }
}