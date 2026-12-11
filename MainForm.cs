using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Data;
using System.Windows.Forms.DataVisualization.Charting;
using System.Drawing.Drawing2D;

namespace StudyZoneApp
{
    public class MainForm : Form
    {
        // --- الحاويات والعناصر الأساسية ---
        private Panel? sidebar;
        private Panel? mainContent;
        private FlowLayoutPanel? cardsPanel;
        private FlowLayoutPanel? seatsPanel;

        // --- متغيرات التنبيه التلقائي والأنظمة الجديدة ---
        private readonly System.Windows.Forms.Timer autoCancelTimer;
        private readonly System.Windows.Forms.Timer alertTimer;
        private readonly System.Windows.Forms.Timer animationTimer;
        private double maxSessionHours = 0;

        // --- الألوان (الهوية البصرية الداكنة) ---
        // الخلفية الأساسية (كحلي عميق جداً)
        private Color darkBg = Color.FromArgb(10, 25, 47);

        // خلفية البطاقات (كحلي ملكي أفتح قليلاً)
        private Color cardBg = Color.FromArgb(23, 42, 69);

        // اللون الأساسي - الكحلي المضيء (للأزرار الرئيسية)
        private Color accentColor = Color.FromArgb(0, 51, 102);

        // اللون الذهبي (للإبراز والتنبيهات الهامة واللمسات الجمالية)
        private Color goldColor = Color.FromArgb(196, 160, 82);

        // النجاح (أخضر زمردي مائل للزرقة ليتماشى مع الكحلي)
        private Color successColor = Color.FromArgb(34, 139, 115);

        // التنبيه/الخطر (أحمر نبيذي فخم بدلاً من الأحمر الفاقع)
        private Color dangerColor = Color.FromArgb(153, 0, 51);

        // التحذير (ذهبي فاتح)
        private Color warningColor = Color.FromArgb(218, 165, 32);

        // المحجوز (بنفسجي ملكي عميق أو نحاسي)
        private Color reservedColor = Color.FromArgb(139, 101, 8);

        public MainForm()
        {
            // 1. إعدادات الرسم المتقدمة لمنع الوميض (Flicker Free)
            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.UserPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw, true);

            this.DoubleBuffered = true;

            // 2. إعدادات التايمر الخاص بالإلغاء التلقائي (Auto Cancel)
            autoCancelTimer = new System.Windows.Forms.Timer();
            autoCancelTimer.Interval = 60000; // ينفذ كل دقيقة
            autoCancelTimer.Tick += AutoCancelTimer_Tick;
            autoCancelTimer.Start();

            // 3. إعدادات المظهر العام للنافذة
            this.Paint += MainForm_Paint;
            this.Text = "Study Zone | نظام الإدارة المتكامل";
            this.Size = new Size(1300, 850);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = darkBg;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            this.Font = new Font("Segoe UI Semibold", 10, FontStyle.Regular);

            // 4. تهيئة قاعدة البيانات والواجهات
            DatabaseManager.Initialize();
            EnsureDatabaseReady();
            UpdateDatabaseSchema();
            LoadMaxHoursSetting();
            InitializeLayout();
            ShowDashboard();

            // 5. تشغيل فحص الاشتراكات فور ظهور النافذة
            this.Shown += (s, e) =>
            {
                CheckSubscriptionsAndNotify();
            };

            // 6. إعدادات التايمرز الإضافية (التنبيهات والتحريك)
            alertTimer = new System.Windows.Forms.Timer { Interval = 60000 };
            alertTimer.Tick += AlertTimer_Tick;
            alertTimer.Start();

            animationTimer = new System.Windows.Forms.Timer { Interval = 20 };
        }

        private void AutoCancelTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();

                string currentDate = DateTime.Now.ToString("yyyy-MM-dd");
                string currentTime = DateTime.Now.ToString("HH:mm");

                string sql = @"UPDATE bookings
                               SET status = 'CANCELLED'
                               WHERE status = 'PENDING'
                                 AND (
                                     booking_date < @today
                                     OR
                                     (booking_date = @today AND end_time IS NOT NULL AND end_time < @now)
                                 )";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@today", currentDate);
                cmd.Parameters.AddWithValue("@now", currentTime);

                int updatedCount = cmd.ExecuteNonQuery();

                if (updatedCount > 0)
                {
                    if (this.IsHandleCreated && !this.IsDisposed)
                    {
                        this.BeginInvoke((MethodInvoker)delegate
                        {
                            ShowDashboard();
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Timer Error: " + ex.Message);
            }
        }

        private void EnsureDatabaseReady()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();

                string sqlMembers = @"CREATE TABLE IF NOT EXISTS members (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    full_name TEXT NOT NULL,
                    phone TEXT,
                    member_code TEXT,
                    wallet_balance DECIMAL(10,2) DEFAULT 0,
                    total_points INTEGER DEFAULT 0
                );";
                using var cmdMem = new SqliteCommand(sqlMembers, conn);
                cmdMem.ExecuteNonQuery();

                try
                {
                    using var cmd = new SqliteCommand("ALTER TABLE members ADD COLUMN wallet_balance DECIMAL(10,2) DEFAULT 0;", conn);
                    cmd.ExecuteNonQuery();
                }
                catch { }

                string sqlVisits = @"CREATE TABLE IF NOT EXISTS visits (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    member_id INTEGER,
                    seat_number TEXT,
                    entry_time TEXT,
                    exit_time TEXT,
                    cost REAL DEFAULT 0,
                    duration_minutes INTEGER DEFAULT 0,
                    FOREIGN KEY(member_id) REFERENCES members(id)
                );";
                using var cmdVisits = new SqliteCommand(sqlVisits, conn);
                cmdVisits.ExecuteNonQuery();

                string sqlSettings = @"CREATE TABLE IF NOT EXISTS settings (
                    key TEXT PRIMARY KEY,
                    value TEXT
                );";
                using var cmdSettings = new SqliteCommand(sqlSettings, conn);
                cmdSettings.ExecuteNonQuery();

                string sqlBookings = @"CREATE TABLE IF NOT EXISTS bookings (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    member_id INTEGER,
                    seat_number TEXT,
                    booking_date TEXT,
                    start_time TEXT,
                    end_time TEXT,
                    duration_hours INTEGER DEFAULT 1,
                    status TEXT DEFAULT 'PENDING',
                    FOREIGN KEY(member_id) REFERENCES members(id)
                );";
                using var cmdBook = new SqliteCommand(sqlBookings, conn);
                cmdBook.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show("خطأ في تهيئة قاعدة البيانات: " + ex.Message);
            }
        }

        private void LoadMemberCards(string term)
        {
            if (cardsPanel == null) return;
            cardsPanel.Controls.Clear();
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand(
                    "SELECT id, full_name, phone, wallet_balance FROM members WHERE full_name LIKE @s OR member_code LIKE @s",
                    conn
                );
                cmd.Parameters.AddWithValue("@s", "%" + term + "%");
                using var rdr = cmd.ExecuteReader();
                int delay = 0;
                while (rdr.Read())
                {
                    var card = CreateMemberCard(
                        rdr.GetInt32(0),
                        rdr.GetString(1),
                        rdr.IsDBNull(2) ? "" : rdr.GetString(2),
                        rdr.IsDBNull(3) ? 0m : rdr.GetDecimal(3)
                    );
                    cardsPanel.Controls.Add(card);
                    AnimateCardEntrance(card, delay);
                    delay += 40;
                }
            }
            catch (Exception ex)
            {
                RoyalAlert.Show("تعذر تحميل قائمة الأعضاء: " + ex.Message, "خطأ قاعدة البيانات");
            }
        }

        private void InitializeLayout()
        {
            // 1. إنشاء الـ sidebar مع إعدادات التصميم الأساسية
            sidebar = new Panel
            {
                Width = 260,
                Dock = DockStyle.Right,
                BackColor = Color.FromArgb(20, 30, 50),
                ForeColor = Color.White,
                Padding = new Padding(5, 25, 5, 25)
            };
            sidebar.Paint += (s, e) =>
            {
                if (sidebar.Height > 0)
                {
                    DrawVerticalGradientLine(e.Graphics, sidebar.Width, sidebar.Height);
                }
            };

            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, sidebar, new object[] { true });

            // 2. إنشاء حاوية اللوجو (PictureBox)
            PictureBox logo = new PictureBox
            {
                Size = new Size(260, 180),
                SizeMode = PictureBoxSizeMode.Zoom,
                Dock = DockStyle.Top,
                Padding = new Padding(20, 15, 20, 15),
                Cursor = Cursors.Hand
            };

            try
            {
                logo.Image = Image.FromFile("logo.png");
            }
            catch
            {
                Label lblFallback = new Label
                {
                    Text = "STUDY ZONE",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI Semibold", 18)
                };
                logo.Controls.Add(lblFallback);
            }

            // 3. إنشاء حاوية التذيل (Footer Panel)
            Panel footerPanel = new Panel
            {
                Height = 130,
                Dock = DockStyle.Bottom,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 0, 0, 15)
            };

            Label lblFrom = new Label
            {
                Text = "From",
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI Semibold", 8, FontStyle.Regular),
                TextAlign = ContentAlignment.BottomCenter,
                Dock = DockStyle.Top,
                Height = 20
            };

            PictureBox companyLogo = new PictureBox
            {
                Size = new Size(footerPanel.Width, 50),
                SizeMode = PictureBoxSizeMode.Zoom,
                Dock = DockStyle.Top,
                Cursor = Cursors.Hand,
                Padding = new Padding(0, 2, 0, 0)
            };
            try
            {
                if (System.IO.File.Exists("OfficalLogo.png"))
                {
                    companyLogo.Image = Image.FromFile("OfficalLogo.png");
                }
            }
            catch { }

            footerPanel.Controls.Add(companyLogo);
            footerPanel.Controls.Add(lblFrom);

            // 4. إضافة العناصر للـ sidebar
            sidebar.Controls.Add(footerPanel);
            sidebar.Controls.Add(CreateMenuButton("⚙️ الإعدادات", (s, e) => OpenSettings()));
            sidebar.Controls.Add(CreateMenuButton("📊 التقارير", (s, e) => OpenReports()));
            sidebar.Controls.Add(CreateMenuButton("📅 الحجوزات", (s, e) => ShowBookingsManager()));
            sidebar.Controls.Add(CreateMenuButton("👥 الأعضاء", (s, e) => ShowMembersList("")));
            sidebar.Controls.Add(CreateMenuButton("🏠 لوحة التحكم", (s, e) => ShowDashboard()));
            sidebar.Controls.Add(logo);

            // 5. إنشاء منطقة المحتوى الرئيسية
            mainContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = darkBg,
                AutoScroll = true
            };

            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, mainContent, new object[] { true });

            this.Controls.Add(mainContent);
            this.Controls.Add(sidebar);

            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.UpdateStyles();
        }

        private void AlertTimer_Tick(object? sender, EventArgs e)
        {
            if (maxSessionHours <= 0) return;
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                string sql = "SELECT seat_number, entry_time FROM visits WHERE exit_time IS NULL";
                using var cmd = new SqliteCommand(sql, conn);
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    string sNum = rdr["seat_number"]?.ToString() ?? "";
                    string? entryStr = rdr["entry_time"]?.ToString();
                    if (!string.IsNullOrEmpty(entryStr) && DateTime.TryParse(entryStr, out DateTime entry))
                    {
                        if ((DateTime.Now - entry).TotalHours >= maxSessionHours)
                        {
                            System.Media.SystemSounds.Beep.Play();
                            TriggerSeatFlash(sNum);
                        }
                    }
                }
            }
            catch { }
        }

        private void TriggerSeatFlash(string seatNum)
        {
            Control[] btns = this.Controls.Find("btnSeat" + seatNum, true);
            if (btns.Length > 0 && btns[0] is Button btn)
            {
                btn.BackColor = (btn.BackColor == dangerColor) ? warningColor : dangerColor;
                if (!btn.Text.Contains("⚠️")) btn.Text += " ⚠️";
            }
        }

        public void ShowDashboard()
        {
            if (mainContent == null) return;

            mainContent.SuspendLayout();
            mainContent.Controls.Clear();
            EnableDoubleBuffer(mainContent);
            this.DoubleBuffered = true;

            // 1. قسم الإحصائيات
            Panel topSection = new Panel
            {
                Dock = DockStyle.Top,
                Height = 150,
                Padding = new Padding(20, 5, 20, 5),
                BackColor = Color.Transparent
            };

            topSection.Paint += (s, e) => DrawGradientLine(e.Graphics, topSection.Width, topSection.Height - 1);

            TableLayoutPanel statsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                BackColor = Color.Transparent
            };
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));

            int total = GetTotalSeatsFromDB();
            var occupied = GetOccupiedSeatsInfo();

            statsTable.Controls.Add(CreateStatCard("المقاعد الكلية", total.ToString(), Color.White), 0, 0);
            statsTable.Controls.Add(CreateStatCard("مشغول حالياً", occupied.Count.ToString(), goldColor), 1, 0);
            statsTable.Controls.Add(CreateStatCard("متاح الآن", (total - occupied.Count).ToString(), successColor), 2, 0);

            topSection.Controls.Add(statsTable);

            // 2. قسم الرسوم البيانية
            Panel bottomSection = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 380,
                Padding = new Padding(20, 10, 20, 10),
                BackColor = Color.Transparent
            };

            bottomSection.Paint += (s, e) => DrawGradientLine(e.Graphics, bottomSection.Width, 0);

            TableLayoutPanel chartsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                BackColor = Color.Transparent
            };
            chartsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            chartsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            chartsTable.Controls.Add(BuildBarChart("أكثر المقاعد طلباً", "SELECT seat_number, COUNT(*) as c FROM visits GROUP BY seat_number ORDER BY c DESC LIMIT 5"), 0, 0);
            chartsTable.Controls.Add(BuildLineChart("ساعات الذروة", "SELECT strftime('%H', entry_time) as hr, COUNT(*) FROM visits GROUP BY hr"), 1, 0);

            bottomSection.Controls.Add(chartsTable);

            // 3. قسم الخريطة
            Panel centerSection = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 5, 20, 5),
                BackColor = Color.Transparent
            };

            Label lblMapTitle = new Label
            {
                Text = "خريطة الصالة التفاعلية",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 30,
                TextAlign = ContentAlignment.MiddleCenter
            };

            seatsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.Transparent
            };
            seatsPanel.DoubleBuffered(true);

            for (int i = 1; i <= total; i++)
            {
                string currentSeatNum = i.ToString();
                bool isOcc = occupied.ContainsKey(currentSeatNum);
                var currentBooking = GetBookingDetails(currentSeatNum);
                bool isRes = (currentBooking != null);

                string buttonDisplaySystemText;
                string resNote = "";

                if (isOcc)
                {
                    buttonDisplaySystemText = $"{currentSeatNum}\n{occupied[currentSeatNum]}";
                }
                else if (isRes && currentBooking != null)
                {
                    buttonDisplaySystemText = $"{currentSeatNum}\nمحجوز";
                    resNote = $"{currentBooking.MemberName} ({currentBooking.StartTime})";
                }
                else
                {
                    buttonDisplaySystemText = currentSeatNum;
                }

                var seatControl = CreateSeatButton(
                    buttonDisplaySystemText,
                    currentSeatNum,
                    isOcc,
                    isRes,
                    resNote
                );

                seatsPanel.Controls.Add(seatControl);
            }

            centerSection.Controls.Add(seatsPanel);
            centerSection.Controls.Add(lblMapTitle);

            mainContent.Controls.Add(centerSection);
            mainContent.Controls.Add(topSection);
            mainContent.Controls.Add(bottomSection);
            mainContent.ResumeLayout(true);
        }

        public void ShowMembersList(string search)
        {
            if (mainContent == null) return;

            mainContent.SuspendLayout();
            mainContent.Controls.Clear();
            EnableDoubleBuffer(mainContent);
            mainContent.BackColor = Color.Transparent;

            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 120,
                Padding = new Padding(30, 20, 30, 20)
            };

            EnableDoubleBuffer(header);

            header.Paint += (s, e) =>
            {
                if (header.Width > 0 && header.Height > 0)
                {
                    DrawGradientLine(e.Graphics, header.Width, header.Height - 1);
                }
            };

            Panel rightPanel = new Panel { Dock = DockStyle.Right, Width = 200, BackColor = Color.Transparent };
            EnableDoubleBuffer(rightPanel);

            Button btnAdd = new Button
            {
                Text = "+ إضافة عضو جديد",
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = Color.FromArgb(40, successColor),
                ForeColor = successColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11),
                Cursor = Cursors.Hand
            };
            btnAdd.FlatAppearance.BorderSize = 1;
            btnAdd.FlatAppearance.BorderColor = successColor;
            btnAdd.Click += (s, e) =>
            {
                using (var addForm = new AddMemberForm())
                {
                    if (addForm.ShowDialog() == DialogResult.OK)
                    {
                        LoadMemberCards("");
                    }
                }
            };
            rightPanel.Controls.Add(btnAdd);

            Panel searchPanel = new Panel { Dock = DockStyle.Left, Width = 450, BackColor = Color.Transparent };
            EnableDoubleBuffer(searchPanel);

            Label lblSearch = new Label
            {
                Text = "🔍 ابحث بالاسم أو الكود الشخصي..",
                ForeColor = Color.Gray,
                Dock = DockStyle.Top,
                Height = 25,
                Font = new Font("Segoe UI Semibold", 9)
            };

            TextBox txtSearch = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 45,
                PlaceholderText = "🔍 ابحث بالاسم أو الكود الشخصي...",
                Font = new Font("Segoe UI Semibold", 12),
                BackColor = Color.FromArgb(30, 30, 35),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtSearch.TextChanged += (s, e) => LoadMemberCards(txtSearch.Text);

            searchPanel.Controls.Add(txtSearch);
            searchPanel.Controls.Add(lblSearch);

            header.Controls.Add(searchPanel);
            header.Controls.Add(rightPanel);

            cardsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(25),
                BackColor = Color.Transparent
            };
            EnableDoubleBuffer(cardsPanel);

            mainContent.Controls.Add(cardsPanel);
            mainContent.Controls.Add(header);

            mainContent.ResumeLayout(true);
            LoadMemberCards(search);
        }

        private Panel CreateMemberCard(int id, string name, string phone, decimal bal)
        {
            Panel p = new Panel
            {
                Size = new Size(300, 220),
                BackColor = Color.FromArgb(25, 255, 255, 255),
                Margin = new Padding(15),
                Padding = new Padding(20),
                Visible = false
            };

            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, p, new object[] { true });

            p.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(goldColor, 1))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };

            Label lblName = new Label
            {
                Text = name,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 15, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 45,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblPhone = new Label
            {
                Text = "📱 " + phone,
                ForeColor = Color.FromArgb(180, 255, 255, 255),
                Dock = DockStyle.Top,
                Height = 35,
                Font = new Font("Segoe UI Semibold", 10)
            };

            Label lblBal = new Label
            {
                Text = $"{bal:N0} ل.س",
                ForeColor = goldColor,
                Dock = DockStyle.Top,
                Height = 40,
                Font = new Font("Segoe UI Semibold", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            Button btnProfile = new Button
            {
                Text = "استعراض الملف الشخصي",
                Dock = DockStyle.Bottom,
                Height = 45,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(50, 255, 255, 255),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 10)
            };
            btnProfile.FlatAppearance.BorderSize = 0;
            btnProfile.Click += (s, e) => ShowMemberProfile(id);

            p.Controls.Add(lblBal);
            p.Controls.Add(lblPhone);
            p.Controls.Add(lblName);
            p.Controls.Add(btnProfile);

            return p;
        }

        public void ShowMemberProfile(int memberId)
        {
            if (mainContent == null) return;
            mainContent.Controls.Clear();
            MemberProfileForm profileForm = new MemberProfileForm(memberId);
            profileForm.TopLevel = false;
            profileForm.FormBorderStyle = FormBorderStyle.None;
            profileForm.Dock = DockStyle.Fill;
            mainContent.Controls.Add(profileForm);
            profileForm.Show();
        }

        public void ShowBookingsManager()
        {
            if (mainContent == null) return;
            mainContent.Controls.Clear();

            Color navyDeep = Color.FromArgb(10, 25, 45);
            Color navyPanel = Color.FromArgb(15, 35, 65);
            Color goldAccent = Color.FromArgb(212, 175, 55);

            Panel header = new Panel { Dock = DockStyle.Top, Height = 80 };
            header.Paint += (s, e) =>
            {
                using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(header.ClientRectangle, navyDeep, navyPanel, 90f))
                    e.Graphics.FillRectangle(brush, header.ClientRectangle);
            };

            Label title = new Label
            {
                Text = "إدارة الحجوزات المسبقة",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 15, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.Transparent,
                Location = new Point(header.Width - 150, 20)
            };

            Button btnAdd = new Button
            {
                Text = "+ حجز جديد",
                Size = new Size(130, 40),
                Location = new Point(20, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = goldAccent,
                ForeColor = navyDeep,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAdd.FlatAppearance.BorderSize = 0;
            btnAdd.Click += (s, e) => { OpenAddBookingDialog(); };

            header.Controls.AddRange(new Control[] { title, btnAdd });

            Panel gridContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = navyDeep,
                Padding = new Padding(25, 80, 25, 25)
            };

            Panel goldBorder = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(2),
            };

            DataGridView grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = navyDeep,
                BorderStyle = BorderStyle.None,
                ForeColor = Color.White,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowTemplate = { Height = 45 },
                AllowUserToAddRows = false,
                ReadOnly = false,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 50,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                GridColor = Color.FromArgb(40, 60, 90),
                RightToLeft = RightToLeft.Yes,
            };

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(25, 45, 80);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = goldAccent;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 11);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            grid.DefaultCellStyle.BackColor = navyPanel;
            grid.DefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(60, 50, 20);
            grid.DefaultCellStyle.SelectionForeColor = goldAccent;
            grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = grid.ColumnHeadersDefaultCellStyle.ForeColor;

            grid.CellPainting += (s, e) =>
            {
                if (e.RowIndex == -1)
                {
                    e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.SelectionBackground);
                    e.Handled = true;
                }

                if (e.RowIndex >= 0 && (e.PaintParts & DataGridViewPaintParts.Focus) != 0)
                {
                    e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.Focus);
                    e.Handled = true;
                }
            };

            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            DataGridViewButtonColumn btnCancel = new DataGridViewButtonColumn
            {
                Name = "cancel_col",
                Text = "إلغاء",
                UseColumnTextForButtonValue = true,
                HeaderText = "الإجراء",
                FlatStyle = FlatStyle.Flat,
                Width = 80
            };
            btnCancel.DefaultCellStyle.BackColor = Color.FromArgb(180, 50, 50);
            btnCancel.DefaultCellStyle.ForeColor = Color.White;
            grid.Columns.Add(btnCancel);

            grid.CellContentClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && grid.Columns[e.ColumnIndex].Name == "cancel_col")
                {
                    var cellValue = grid.Rows[e.RowIndex].Cells["رقم العملية"].Value;
                    if (cellValue != DBNull.Value && cellValue != null)
                    {
                        int bookingId = Convert.ToInt32(cellValue);
                        System.Media.SystemSounds.Asterisk.Play();
                        DialogResult dr = RoyalAlert.Show("هل أنت متأكد من إلغاء هذا الحجز؟", "تأكيد", true);
                        if (dr == DialogResult.Yes)
                        {
                            CancelBooking(bookingId, confirmFirst: false);
                            ShowBookingsManager();
                        }
                    }
                }
            };

            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                string sql = @"SELECT b.id as 'رقم العملية', m.full_name as 'الاسم',
                               b.seat_number as 'رقم المقعد', b.booking_date as 'التاريخ',
                               b.start_time as 'ساعة الحجز', b.duration_hours as 'المدة'
                               FROM bookings b JOIN members m ON b.member_id = m.id
                               WHERE b.status='PENDING' ORDER BY b.booking_date ASC";

                DataTable dt = new DataTable();
                using var cmd = new SqliteCommand(sql, conn);
                using var reader = cmd.ExecuteReader();
                dt.Load(reader);
                grid.DataSource = dt;

                foreach (DataGridViewColumn col in grid.Columns)
                {
                    if (col.Name != "cancel_col") col.ReadOnly = true;
                }

                grid.Columns["cancel_col"].DisplayIndex = grid.ColumnCount - 1;
            }
            catch (Exception ex)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show("خطأ: " + ex.Message);
            }

            goldBorder.Controls.Add(grid);
            gridContainer.Controls.Add(goldBorder);
            mainContent.Controls.Add(gridContainer);
            mainContent.Controls.Add(header);
            header.BringToFront();
        }

        private void OpenAddBookingDialog()
        {
            using var f = new AddBookingForm();
            if (f.ShowDialog() == DialogResult.OK)
            {
                int mid = f.SelectedMemberId;
                string sNum = f.SelectedSeat;
                string bDate = f.SelectedDate.ToString("yyyy-MM-dd");

                DateTime startT = f.SelectedHour;
                DateTime endT = startT.AddHours(f.SelectedDuration);

                if (IsBookingConflict(mid, sNum, bDate, startT, endT))
                {
                    System.Media.SystemSounds.Hand.Play();
                    RoyalAlert.Show("خطأ: يوجد تضارب! هذا المقعد محجوز في هذه الفترة الزمنية.", "تضارب مواعيد");
                }
                else
                {
                    SaveBooking(mid, sNum, bDate, startT, f.SelectedDuration);
                    ShowBookingsManager();
                }
            }
        }

        private bool IsBookingConflict(int memberId, string seatNum, string date, DateTime newStart, DateTime newEnd)
        {
            using var conn = DatabaseManager.CreateOpenConnection();

            string sql = @"
                SELECT start_time, end_time FROM bookings
                WHERE seat_number = @sn
                  AND booking_date = @date
                  AND status NOT IN ('CANCELLED', 'COMPLETED')";

            using var cmd = new SqliteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@sn", seatNum);
            cmd.Parameters.AddWithValue("@date", date);

            TimeSpan requestStart = newStart.TimeOfDay;
            TimeSpan requestEnd = newEnd.TimeOfDay;

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (reader.IsDBNull(0) || reader.IsDBNull(1)) continue;

                if (TimeSpan.TryParse(reader.GetString(0), out TimeSpan existingStart) &&
                    TimeSpan.TryParse(reader.GetString(1), out TimeSpan existingEnd))
                {
                    if (requestStart < existingEnd && requestEnd > existingStart)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void SaveBooking(int mid, string sNum, string bDate, DateTime startT, int duration)
        {
            using var conn = DatabaseManager.CreateOpenConnection();

            DateTime endT = startT.AddHours(duration);

            string sql = @"INSERT INTO bookings (member_id, seat_number, booking_date, start_time, end_time, duration_hours, status)
                           VALUES (@mid, @sn, @date, @st, @et, @dur, 'PENDING')";

            using var cmd = new SqliteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@mid", mid);
            cmd.Parameters.AddWithValue("@sn", sNum);
            cmd.Parameters.AddWithValue("@date", bDate);
            cmd.Parameters.AddWithValue("@st", startT.ToString("HH:mm"));
            cmd.Parameters.AddWithValue("@et", endT.ToString("HH:mm"));
            cmd.Parameters.AddWithValue("@dur", duration);

            cmd.ExecuteNonQuery();
        }

        private void CancelBooking(int bookingId, bool confirmFirst = true)
        {
            if (confirmFirst && RoyalAlert.Show("إلغاء الحجز؟", "تأكيد", true) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand("UPDATE bookings SET status='CANCELLED' WHERE id=@id", conn);
                cmd.Parameters.AddWithValue("@id", bookingId);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show("خطأ في إلغاء الحجز: " + ex.Message);
            }
        }

        private int? GetPendingBookingIdBySeat(string seatNum, string date)
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                string sql = @"SELECT id FROM bookings
                               WHERE seat_number = @sn
                                 AND booking_date = @date
                                 AND status = 'PENDING'
                               ORDER BY start_time ASC
                               LIMIT 1";
                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@sn", seatNum);
                cmd.Parameters.AddWithValue("@date", date);
                object? result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    return Convert.ToInt32(result);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("GetPendingBookingIdBySeat error: " + ex.Message);
            }
            return null;
        }

        private void EndVisit(int visitId)
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();

                DateTime entryTime;
                int memberId;

                using (var cmd = new SqliteCommand("SELECT entry_time, member_id FROM visits WHERE id=@id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", visitId);
                    using var rdr = cmd.ExecuteReader();
                    if (!rdr.Read()) return;

                    entryTime = DateTime.Parse(rdr["entry_time"]?.ToString() ?? DateTime.Now.ToString());
                    memberId = rdr.GetInt32(1);
                }

                double hourlyRate = 5000;
                using (var rateCmd = new SqliteCommand("SELECT value FROM settings WHERE key='hourly_rate' LIMIT 1", conn))
                {
                    var rateObj = rateCmd.ExecuteScalar();
                    if (rateObj != null) double.TryParse(rateObj.ToString(), out hourlyRate);
                }

                TimeSpan duration = DateTime.Now - entryTime;
                double currentVisitHours = Math.Max(0.5, duration.TotalHours);
                double totalCost = currentVisitHours * hourlyRate;

                decimal walletBalance = 0;
                using (var balanceObj = new SqliteCommand("SELECT wallet_balance FROM members WHERE id=@mid", conn))
                {
                    balanceObj.Parameters.AddWithValue("@mid", memberId);
                    var result = balanceObj.ExecuteScalar();
                    if (result != null && result != DBNull.Value) walletBalance = Convert.ToDecimal(result);
                }

                string msg = $"الوقت: {duration.Hours} س، {duration.Minutes} د\n" +
                             $"التكلفة: {totalCost:N0} ل.س\n";

                if (walletBalance >= (decimal)totalCost)
                {
                    using var updateMember = new SqliteCommand("UPDATE members SET wallet_balance = wallet_balance - @cost WHERE id=@mid", conn);
                    updateMember.Parameters.AddWithValue("@cost", (decimal)totalCost);
                    updateMember.Parameters.AddWithValue("@mid", memberId);
                    updateMember.ExecuteNonQuery();
                    msg += "✅ تم الخصم من الرصيد.\n";
                }
                else
                {
                    msg += "⚠️ رصيد غير كافٍ للخصم التلقائي.\n";
                }

                using (var updateVisit = new SqliteCommand("UPDATE visits SET exit_time=@exit, cost=@cost, duration_minutes=@dur WHERE id=@id", conn))
                {
                    updateVisit.Parameters.AddWithValue("@exit", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    updateVisit.Parameters.AddWithValue("@cost", totalCost);
                    updateVisit.Parameters.AddWithValue("@dur", (int)duration.TotalMinutes);
                    updateVisit.Parameters.AddWithValue("@id", visitId);
                    updateVisit.ExecuteNonQuery();
                }

                string pointSql = @"
                    UPDATE members
                    SET total_points = (
                        SELECT IFNULL(SUM(IFNULL(duration_minutes, 0)), 0) / 300
                        FROM visits
                        WHERE member_id = @mid AND exit_time IS NOT NULL
                    )
                    WHERE id = @mid";

                using (var updatePoints = new SqliteCommand(pointSql, conn))
                {
                    updatePoints.Parameters.AddWithValue("@mid", memberId);
                    updatePoints.ExecuteNonQuery();
                }

                System.Media.SystemSounds.Asterisk.Play();
                RoyalAlert.Show(msg + "✨ تم تحديث رصيد النقاط التراكمي.", "إنهاء الزيارة");
                ShowDashboard();
            }
            catch (Exception ex)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show("خطأ: " + ex.Message);
            }
        }

        private Chart BuildBarChart(string title, string sql)
        {
            Chart chart = new Chart { Dock = DockStyle.Fill };

            chart.BackColor = Color.FromArgb(10, 25, 47);
            chart.BackGradientStyle = GradientStyle.DiagonalLeft;
            chart.BackSecondaryColor = Color.FromArgb(20, 45, 85);

            ChartArea area = new ChartArea { BackColor = Color.Transparent };

            area.AxisX.LabelStyle.ForeColor = Color.FromArgb(200, 180, 120);
            area.AxisY.LabelStyle.ForeColor = Color.FromArgb(200, 180, 120);
            area.AxisX.LineColor = Color.FromArgb(100, 196, 160, 82);
            area.AxisY.LineColor = Color.FromArgb(100, 196, 160, 82);

            area.AxisX.MajorGrid.LineColor = Color.FromArgb(30, 255, 255, 255);
            area.AxisY.MajorGrid.LineColor = Color.FromArgb(30, 255, 255, 255);

            chart.ChartAreas.Add(area);

            Series s = new Series
            {
                ChartType = SeriesChartType.Column,
                Color = goldColor,
                BackGradientStyle = GradientStyle.TopBottom,
                BackSecondaryColor = Color.FromArgb(255, 215, 0),
                IsValueShownAsLabel = true,
                LabelForeColor = Color.White
            };
            s["PointWidth"] = "0.6";

            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand(sql, conn);
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read()) s.Points.AddXY(rdr[0]?.ToString(), rdr.GetInt32(1));
            }
            catch { }

            chart.Series.Add(s);
            chart.Titles.Add(new Title(title, Docking.Top, new Font("Segoe UI Semibold", 14, FontStyle.Bold), goldColor));

            return chart;
        }

        private Chart BuildLineChart(string title, string sql)
        {
            Chart chart = new Chart { Dock = DockStyle.Fill };

            chart.BackColor = Color.FromArgb(15, 15, 25);
            chart.BackGradientStyle = GradientStyle.TopBottom;
            chart.BackSecondaryColor = Color.FromArgb(10, 25, 47);

            ChartArea area = new ChartArea { BackColor = Color.Transparent };

            area.AxisX.LabelStyle.ForeColor = Color.LightGray;
            area.AxisY.LabelStyle.ForeColor = Color.LightGray;
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineColor = Color.FromArgb(20, 255, 255, 255);

            chart.ChartAreas.Add(area);

            Series s = new Series
            {
                ChartType = SeriesChartType.Spline,
                Color = goldColor,
                BorderWidth = 5,
                ShadowColor = Color.FromArgb(100, 0, 0, 0),
                ShadowOffset = 2,
                MarkerStyle = MarkerStyle.Circle,
                MarkerSize = 10,
                MarkerColor = Color.White
            };

            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand(sql, conn);
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read()) s.Points.AddXY(rdr[0]?.ToString() + ":00", rdr.GetInt32(1));
            }
            catch { }

            chart.Series.Add(s);
            chart.Titles.Add(new Title(title, Docking.Top, new Font("Segoe UI Semibold", 14, FontStyle.Bold), goldColor));

            return chart;
        }

        private Button CreateMenuButton(string text, EventHandler onClick)
        {
            Button btn = new Button
            {
                Text = text,
                Size = new Size(sidebar!.Width, 50),
                Dock = DockStyle.Top,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 11),
                TextAlign = ContentAlignment.MiddleLeft,
                ImageAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(20, 0, 0, 0),
                Cursor = Cursors.Hand
            };

            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 60, 90);
            btn.Click += onClick;

            return btn;
        }

        private Panel CreateStatCard(string title, string value, Color iconColor)
        {
            Panel cardBorder = new Panel
            {
                Size = new Size(220, 110),
                BackColor = Color.Transparent,
                Margin = new Padding(0, 20, 0, 10)
            };

            Panel cardMain = new Panel
            {
                Size = new Size(200, 100),
                Location = new Point(5, 5),
                BackColor = goldColor,
                Padding = new Padding(1)
            };

            Panel cardInner = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = cardBg,
                Padding = new Padding(15)
            };

            Label lblTitle = new Label
            {
                Text = title,
                ForeColor = Color.FromArgb(200, 200, 200),
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Regular),
                Dock = DockStyle.Top,
                AutoSize = true,
                BackColor = Color.Transparent
            };

            Label lblValue = new Label
            {
                Text = value,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 24, FontStyle.Bold),
                Dock = DockStyle.Bottom,
                AutoSize = true,
                BackColor = Color.Transparent
            };

            Panel accentStrip = new Panel
            {
                Size = new Size(4, 40),
                BackColor = iconColor,
                Location = new Point(cardMain.Width - 10, 30),
                Anchor = AnchorStyles.Right
            };

            cardInner.Controls.Add(lblTitle);
            cardInner.Controls.Add(lblValue);
            cardInner.Controls.Add(accentStrip);

            cardMain.Controls.Add(cardInner);
            cardBorder.Controls.Add(cardMain);

            cardBorder.Paint += (sender, e) =>
            {
                int shadowOffset = 4;
                int shadowBlur = 6;
                Color shadowColor = Color.FromArgb(60, 0, 0, 0);

                for (int i = 1; i <= shadowBlur; i++)
                {
                    using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(shadowColor.A / i, shadowColor)))
                    {
                        e.Graphics.FillRectangle(shadowBrush,
                            cardMain.Location.X + shadowOffset - (i / 2),
                            cardMain.Location.Y + shadowOffset - (i / 2),
                            cardMain.Width + i,
                            cardMain.Height + i);
                    }
                }
            };

            cardBorder.DoubleBuffered(true);
            cardMain.DoubleBuffered(true);
            cardInner.DoubleBuffered(true);

            return cardBorder;
        }

        private Control CreateSeatButton(string text, string tag, bool isOcc, bool isRes = false, string resText = "")
        {
            Panel cardBorder = new Panel
            {
                Name = "panSeatCont" + tag,
                Size = new Size(110, 110),
                BackColor = Color.Transparent,
                Margin = new Padding(3),
                Cursor = Cursors.Hand
            };

            Button btnSeat = new Button
            {
                Name = "btnSeat" + tag,
                Text = text,
                Size = new Size(75, 75),
                Location = new Point(10, 10),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                Font = new Font("Segoe UI Semibold", 9, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            ToolTip seatInfoTip = new ToolTip
            {
                IsBalloon = true,
                ToolTipIcon = ToolTipIcon.Info,
                ToolTipTitle = "تفاصيل المقعد " + tag,
                InitialDelay = 400,
                ReshowDelay = 100
            };

            string infoMessage = isOcc ? "هذا المقعد مشغول حالياً بزيارة نشطة." :
                                isRes ? $"هذا المقعد لديه حجز مسبق: {resText}" : "المقعد متاح حالياً.";
            seatInfoTip.SetToolTip(btnSeat, infoMessage);

            btnSeat.Tag = new { SeatNumber = tag, IsOccupied = isOcc, IsReserved = isRes };
            btnSeat.FlatAppearance.BorderSize = 0;
            btnSeat.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnSeat.FlatAppearance.MouseDownBackColor = Color.Transparent;

            if (isOcc)
            {
                btnSeat.BackColor = Color.FromArgb(153, 0, 51);
                btnSeat.ForeColor = Color.White;
            }
            else if (isRes)
            {
                btnSeat.BackColor = Color.FromArgb(196, 160, 82);
                btnSeat.ForeColor = Color.FromArgb(10, 25, 47);
            }
            else
            {
                btnSeat.BackColor = Color.White;
                btnSeat.ForeColor = Color.FromArgb(10, 25, 47);
            }

            btnSeat.MouseEnter += (s, e) =>
            {
                if (!isRes && !isOcc)
                {
                    btnSeat.Location = new Point(10, 5);
                    btnSeat.ForeColor = Color.White;
                    cardBorder.Invalidate();
                }
                else if (isRes)
                {
                    btnSeat.Location = new Point(10, 10);
                    btnSeat.ForeColor = Color.White;
                    cardBorder.Invalidate();
                }
            };
            btnSeat.MouseLeave += (s, e) =>
            {
                if (!isRes && !isOcc)
                {
                    btnSeat.Location = new Point(10, 10);
                    btnSeat.ForeColor = Color.FromArgb(10, 25, 47);
                    cardBorder.Invalidate();
                }
            };

            cardBorder.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                int shadowOffset = btnSeat.Location.Y == 5 ? 8 : 4;
                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
                    e.Graphics.FillRectangle(shadowBrush, btnSeat.Location.X + shadowOffset, btnSeat.Location.Y + shadowOffset, btnSeat.Width, btnSeat.Height);
            };

            btnSeat.Click += (s, e) =>
            {
                if (isOcc)
                {
                    if (RoyalAlert.Show("هل أنت متأكد من رغبتك في إنهاء هذه الزيارة؟", "إنهاء الزيارة", true) == DialogResult.Yes)
                    {
                        EndVisitBySeat(tag);
                        btnSeat.Location = new Point(10, 10);
                        btnSeat.ForeColor = Color.FromArgb(10, 25, 47);
                        cardBorder.Invalidate();
                        RoyalAlert.Show($"تم إنهاء الزيارة للمقعد {tag} بنجاح.", "تم الإجراء");
                    }
                }
                else if (isRes)
                {
                    DialogResult startRes = RoyalAlert.Show($"المقعد {tag} محجوز لـ: {resText}\nهل تريد بدء الجلسة الآن؟", "تأكيد الحجز", true);

                    if (startRes == DialogResult.Yes)
                    {
                        int memberId = GetMemberIdFromBooking(tag);
                        if (memberId != -1)
                        {
                            StartVisit(memberId, tag);
                        }
                        else
                        {
                            RoyalAlert.Show("تعذر العثور على بيانات العضو المرتبطة.");
                        }
                    }
                    else
                    {
                        DialogResult cancelRes = RoyalAlert.Show("هل تريد إلغاء الحجز المسبق لهذا المقعد وإعادته متاحاً؟", "إلغاء الحجز", true);

                        if (cancelRes == DialogResult.Yes)
                        {
                            int? bookingId = GetPendingBookingIdBySeat(tag, DateTime.Now.ToString("yyyy-MM-dd"));
                            if (bookingId.HasValue)
                            {
                                CancelBooking(bookingId.Value, confirmFirst: false);
                                ShowDashboard();
                            }
                            else
                            {
                                RoyalAlert.Show("تعذر العثور على حجز نشط لهذا المقعد اليوم.", "تنبيه");
                            }
                        }
                    }
                }
                else
                {
                    using (var memberForm = new QuickMemberSelectForm())
                    {
                        if (memberForm.ShowDialog() == DialogResult.OK)
                        {
                            StartVisit(memberForm.SelectedMemberId, tag);
                            ShowDashboard();
                        }
                    }
                }
            };

            cardBorder.Controls.Add(btnSeat);
            return cardBorder;
        }

        private int GetMemberIdFromBooking(string seatNum)
        {
            int memberId = -1;
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                string sql = @"SELECT member_id FROM bookings
                               WHERE seat_number = @sn
                                 AND booking_date = @date
                                 AND status = 'PENDING'
                               ORDER BY start_time ASC
                               LIMIT 1";
                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@sn", seatNum);
                cmd.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd"));
                object? result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value) memberId = Convert.ToInt32(result);
            }
            catch (Exception ex) { Console.WriteLine(ex.Message); }
            return memberId;
        }

        private void StartVisit(int mid, string sn)
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var trans = conn.BeginTransaction();

                string sqlVisit = @"INSERT INTO visits (member_id, seat_number, entry_time)
                                   VALUES (@mid, @sn, @entry)";
                using (var cmdVisit = new SqliteCommand(sqlVisit, conn, trans))
                {
                    cmdVisit.Parameters.AddWithValue("@mid", mid);
                    cmdVisit.Parameters.AddWithValue("@sn", sn);
                    cmdVisit.Parameters.AddWithValue("@entry", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmdVisit.ExecuteNonQuery();
                }

                string sqlUpdateBooking = @"UPDATE bookings
                                            SET status = 'COMPLETED'
                                            WHERE member_id = @mid
                                              AND seat_number = @sn
                                              AND booking_date = @today
                                              AND status = 'PENDING'";

                using (var cmdBook = new SqliteCommand(sqlUpdateBooking, conn, trans))
                {
                    cmdBook.Parameters.AddWithValue("@mid", mid);
                    cmdBook.Parameters.AddWithValue("@sn", sn);
                    cmdBook.Parameters.AddWithValue("@today", DateTime.Now.ToString("yyyy-MM-dd"));
                    cmdBook.ExecuteNonQuery();
                }

                trans.Commit();
                ShowDashboard();
            }
            catch (Exception ex)
            {
                RoyalAlert.Show("خطأ أثناء بدء الجلسة: " + ex.Message);
            }
        }

        private void EndVisitBySeat(string sn)
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand("SELECT id FROM visits WHERE seat_number=@sn AND exit_time IS NULL LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@sn", sn);
                object? vid = cmd.ExecuteScalar();
                if (vid != null && vid != DBNull.Value) EndVisit(Convert.ToInt32(vid));
            }
            catch { }
        }

        private void LoadMaxHoursSetting()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand("SELECT value FROM settings WHERE key='max_session_hours' LIMIT 1", conn);
                var val = cmd.ExecuteScalar();
                if (val != null && double.TryParse(val.ToString(), out double parsed))
                {
                    maxSessionHours = parsed;
                }
            }
            catch { }
        }

        private void AnimateCardEntrance(Panel p, int delay)
        {
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = Math.Max(1, delay) };
            t.Tick += (s, e) =>
            {
                if (!p.IsDisposed) p.Visible = true;
                t.Stop();
                t.Dispose();
            };
            t.Start();
        }

        private Dictionary<string, string> GetOccupiedSeatsInfo()
        {
            var d = new Dictionary<string, string>();
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand(
                    "SELECT v.seat_number, m.full_name FROM visits v JOIN members m ON v.member_id=m.id WHERE v.exit_time IS NULL",
                    conn
                );
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read()) d[rdr[0]?.ToString() ?? ""] = rdr[1]?.ToString() ?? "";
            }
            catch { }
            return d;
        }

        private void OpenSettings() { using var f = new SettingsForm(); f.ShowDialog(); LoadMaxHoursSetting(); ShowDashboard(); }
        private void OpenReports() { using var f = new ReportsForm(); f.ShowDialog(); }

        private int GetTotalSeatsFromDB()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand("SELECT value FROM settings WHERE key='total_seats' LIMIT 1", conn);
                var result = cmd.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : 50;
            }
            catch { return 50; }
        }

        private dynamic? GetBookingDetails(string sn)
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();

                string currentTime = DateTime.Now.ToString("HH:mm");
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                string maxStartTime = DateTime.Now.AddMinutes(75).ToString("HH:mm");

                string sql = @"SELECT m.full_name, b.start_time, b.end_time
                               FROM bookings b
                               JOIN members m ON b.member_id = m.id
                               WHERE b.seat_number = @sn
                                 AND b.booking_date = @date
                                 AND b.status = 'PENDING'
                                 AND b.start_time >= @now
                                 AND b.start_time <= @limit
                               ORDER BY b.start_time ASC
                               LIMIT 1";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@sn", sn);
                cmd.Parameters.AddWithValue("@date", today);
                cmd.Parameters.AddWithValue("@now", currentTime);
                cmd.Parameters.AddWithValue("@limit", maxStartTime);

                using var rdr = cmd.ExecuteReader();
                if (rdr.Read())
                {
                    string startTimeStr = rdr.GetString(1);
                    string endTimeStr = rdr.IsDBNull(2) ? startTimeStr : rdr.GetString(2);

                    TimeSpan end = TimeSpan.Parse(endTimeStr);
                    TimeSpan remaining = end - TimeSpan.Parse(currentTime);

                    return new
                    {
                        MemberName = rdr.GetString(0),
                        StartTime = startTimeStr,
                        EndTime = endTimeStr,
                        RemainingMinutes = (int)remaining.TotalMinutes
                    };
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error in GetBookingDetails: " + ex.Message);
            }
            return null;
        }

        private void CheckSubscriptionsAndNotify()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();

                string lastCheckDate = "";
                string getCheckSql = "SELECT value FROM settings WHERE [key] = 'last_subs_check' LIMIT 1";
                using (var checkCmd = new SqliteCommand(getCheckSql, conn))
                {
                    var result = checkCmd.ExecuteScalar();
                    lastCheckDate = result != null && result != DBNull.Value ? result.ToString() ?? "" : "";
                }

                string today = DateTime.Now.ToString("yyyy-MM-dd");
                if (lastCheckDate == today)
                {
                    return;
                }

                string sql = @"SELECT s.sub_id, m.full_name, m.phone, s.end_date
                               FROM subscriptions s
                               JOIN members m ON s.member_id = m.id
                               WHERE s.is_active = 1
                                 AND s.end_date = date('now', '+2 days')";

                using var cmd = new SqliteCommand(sql, conn);
                using var rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {
                    string name = rdr.GetString(1);
                    string phone = rdr.IsDBNull(2) ? "" : rdr.GetString(2);
                    string endDate = rdr.IsDBNull(3) ? "" : rdr.GetString(3);

                    SendSubscriptionAlert(phone, name, endDate);
                }

                string updateSql = "INSERT OR REPLACE INTO settings ([key], [value]) VALUES ('last_subs_check', @today)";
                using (var updateCmd = new SqliteCommand(updateSql, conn))
                {
                    updateCmd.Parameters.AddWithValue("@today", today);
                    updateCmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Subscription Check Error: " + ex.Message);
            }
        }

        private void SendSubscriptionAlert(string phone, string name, string endDate)
        {
            DialogResult dr = RoyalAlert.Show(
                $"المشترك: {name}\nينتهي اشتراكه بتاريخ: {endDate}\nهل تريد إرسال تذكير واتساب الآن؟",
                "تذكير تجديد اشتراك",
                true
            );

            if (dr == DialogResult.Yes)
            {
                try
                {
                    string cleanPhone = phone.Replace(" ", "").Replace("+", "");
                    if (!cleanPhone.StartsWith("963")) cleanPhone = "963" + cleanPhone;

                    string message = $"مرحباً {name}، نود تذكيرك بأن اشتراكك في Study Zone ينتهي قريباً بتاريخ ({endDate}). بانتظار تشريفك لنا لتجديده!";
                    string url = $"https://api.whatsapp.com/send?phone={cleanPhone}&text={Uri.EscapeDataString(message)}";

                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    RoyalAlert.Show("خطأ في فتح واتساب: " + ex.Message);
                }
            }
        }

        private void MainForm_Paint(object? sender, PaintEventArgs e)
        {
            Color colorDark = Color.FromArgb(10, 25, 47);
            Color colorLight = Color.FromArgb(20, 45, 85);

            using (LinearGradientBrush brush = new LinearGradientBrush(
                this.ClientRectangle,
                colorDark,
                colorLight,
                45F))
            {
                e.Graphics.FillRectangle(brush, this.ClientRectangle);
            }
        }

        private void DrawGradientLine(Graphics g, int width, int yPosition)
        {
            if (width <= 0) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new LinearGradientBrush(new Point(0, 0), new Point(width, 0), Color.Transparent, Color.Transparent))
            {
                var cb = new ColorBlend
                {
                    Positions = new[] { 0f, 0.5f, 1f },
                    Colors = new[] { Color.Transparent, Color.FromArgb(120, goldColor), Color.Transparent }
                };
                brush.InterpolationColors = cb;
                using (Pen p = new Pen(brush, 1.5f))
                {
                    g.DrawLine(p, 60, yPosition, width - 60, yPosition);
                }
            }
        }

        private void EnableDoubleBuffer(Control c)
        {
            var property = typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            property?.SetValue(c, true, null);
        }

        private void btnAddMember_Click(object? sender, EventArgs e)
        {
            using (AddMemberForm addForm = new AddMemberForm())
            {
                this.Refresh();

                if (addForm.ShowDialog() == DialogResult.OK)
                {
                    LoadMemberCards("");
                }
            }
            this.Refresh();
        }

        protected override void OnResizeBegin(EventArgs e)
        {
            this.SuspendLayout();
            base.OnResizeBegin(e);
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            this.ResumeLayout(true);
            this.Invalidate(true);
            base.OnResizeEnd(e);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000;
                return cp;
            }
        }

        private void DrawVerticalGradientLine(Graphics g, int width, int height)
        {
            if (width <= 0 || height <= 0) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;

            ColorBlend cb = new ColorBlend
            {
                Positions = new[] { 0f, 0.5f, 1f },
                Colors = new[] { Color.Transparent, Color.FromArgb(180, goldColor), Color.Transparent }
            };

            using (LinearGradientBrush vBrush = new LinearGradientBrush(new Point(0, 0), new Point(0, height), Color.Transparent, Color.Transparent))
            {
                vBrush.InterpolationColors = cb;
                using (Pen p = new Pen(vBrush, 1.5f))
                {
                    g.DrawLine(p, 0, 0, 0, height);
                    g.DrawLine(p, width - 1, 0, width - 1, height);
                }
            }

            using (LinearGradientBrush hBrush = new LinearGradientBrush(new Point(0, 0), new Point(width, 0), Color.Transparent, Color.Transparent))
            {
                hBrush.InterpolationColors = cb;
                using (Pen p = new Pen(hBrush, 1.5f))
                {
                    g.DrawLine(p, 0, 0, width, 0);
                    g.DrawLine(p, 0, height - 1, width, height - 1);
                }
            }
        }

        private void UpdateDatabaseSchema()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();

                string checkKeySql = "SELECT COUNT(*) FROM settings WHERE [key] = 'last_subs_check'";
                int count = 0;

                using (var cmd = new SqliteCommand(checkKeySql, conn))
                {
                    object? result = cmd.ExecuteScalar();
                    count = (result != null && result != DBNull.Value) ? Convert.ToInt32(result) : 0;
                }

                if (count == 0)
                {
                    string insertSql = "INSERT INTO settings ([key], [value]) VALUES ('last_subs_check', '2001-01-01')";
                    using (var insertCmd = new SqliteCommand(insertSql, conn))
                    {
                        insertCmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                RoyalAlert.Show("تفاصيل الخطأ: " + ex.Message, "خطأ في قاعدة البيانات");
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                autoCancelTimer.Stop();
                autoCancelTimer.Dispose();
                alertTimer.Stop();
                alertTimer.Dispose();
                animationTimer.Stop();
                animationTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public static class ExtensionMethods
    {
        public static void DoubleBuffered(this Control control, bool setting)
        {
            var property = typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);
            property?.SetValue(control, setting, null);
        }
    }
}