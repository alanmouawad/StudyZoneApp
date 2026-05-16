using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Data;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public class ReportsForm : Form
    {
        private string dbPath = "Data Source=studyzone.db";
        private DataGridView? gridReports;
        private Label? lblTotalRevenue;
        private Label? lblTotalHours;
        private Label? lblTotalVisits;
        private DateTimePicker? dtpFrom;
        private DateTimePicker? dtpTo;

        // --- الألوان
        private Color navyDeep = Color.FromArgb(10, 25, 45);    
        private Color navyPanel = Color.FromArgb(15, 35, 65);   
        private Color goldAccent = Color.FromArgb(212, 175, 55); 
        private Color inputBg = Color.FromArgb(25, 50, 85);    
        private Color successColor = Color.FromArgb(46, 204, 113);

        // لفتح الروزنامة برمجياً
        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000; // تحسين سلاسة الرسم ومنع الوميض
                return cp;
            }
        }

        public ReportsForm()
        {
            this.Text = "📊 التقارير التحليلية الملكية | Study Zone";
            this.Size = new Size(1100, 800);
            this.BackColor = navyDeep;
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Font = new Font("Segoe UI Semibold", 10);

            InitializeUI();
            LoadReportData();
        }

        private void InitializeUI()
        {
            // 1. الهيدر العلوي مع تدرج ذهبي بسيط
            Panel headerPanel = new Panel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(20) };
            headerPanel.Paint += (s, e) => {
                using (LinearGradientBrush brush = new LinearGradientBrush(headerPanel.ClientRectangle, navyDeep, navyPanel, LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(brush, headerPanel.ClientRectangle);
                
                // خط ذهبي سفلي متدرج
                int lw = (int)(headerPanel.Width * 0.8);
                Rectangle lineRect = new Rectangle((headerPanel.Width - lw) / 2, headerPanel.Height - 2, lw, 2);
                using (LinearGradientBrush lineBrush = new LinearGradientBrush(lineRect, Color.Transparent, goldAccent, 0f)) {
                    ColorBlend cb = new ColorBlend {
                        Colors = new Color[] { Color.Transparent, goldAccent, Color.Transparent },
                        Positions = new float[] { 0f, 0.5f, 1f }
                    };
                    lineBrush.InterpolationColors = cb;
                    e.Graphics.FillRectangle(lineBrush, lineRect);
                }
            };

            Label lblTitle = new Label { 
    Text = "تقارير النشاط المالي والزمني", 
    ForeColor = Color.White, 
    Font = new Font("Segoe UI Semibold", 20, FontStyle.Bold), 
    BackColor = Color.Transparent, // بدون لون خلفية (شفاف)
    Dock = DockStyle.Fill,        // ملء الهيدر لضمان التمركز
    TextAlign = ContentAlignment.MiddleCenter // التمركز في المنتصف تماماً (أفقياً وعمودياً)
};
headerPanel.Controls.Add(lblTitle);

            // 2. لوحة الفلاتر (التاريخ)
Panel filterPanel = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Color.Transparent };

// إعداد العناصر (بدون تحديد Location هنا)
dtpFrom = CreateStyledDTP("من تاريخ:");
dtpFrom.Width = 180;
dtpFrom.Value = DateTime.Now.AddDays(-7);

dtpTo = CreateStyledDTP("إلى تاريخ:");
dtpTo.Width = 180;

Button btnFilter = new Button {
    Text = "تحديث البيانات",
    Size = new Size(150, 35),
    BackColor = goldAccent,
    ForeColor = navyDeep,
    FlatStyle = FlatStyle.Flat,
    Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
    Cursor = Cursors.Hand
};
btnFilter.FlatAppearance.BorderSize = 0;
btnFilter.Click += (s, e) => LoadReportData();

// إضافة العناصر للوحة
filterPanel.Controls.AddRange(new Control[] { dtpFrom, dtpTo, btnFilter });

// دالة لجعل التموضع في الوسط (Responsive)
Action centerControls = () => {
    int spacing = 20; // المسافة بين العناصر
    int totalWidth = dtpFrom.Width + dtpTo.Width + btnFilter.Width + (spacing * 2);
    
    // نقطة البداية لتوسيط الكتلة كاملة
    int startX = (filterPanel.Width - totalWidth) / 2;
    int yPos = 35; // الارتفاع من الأعلى

    // الترتيب من اليمين لليسار (التواريخ ثم الزر)
    dtpFrom.Location = new Point(startX + totalWidth - dtpFrom.Width, yPos);
    dtpTo.Location = new Point(dtpFrom.Left - dtpTo.Width - spacing, yPos);
    btnFilter.Location = new Point(dtpTo.Left - btnFilter.Width - spacing, yPos - 2); // تعديل بسيط لارتفاع الزر
};

// تشغيل التوسيط عند تحميل النافذة وعند تغيير حجمها
filterPanel.SizeChanged += (s, e) => centerControls();
this.Load += (s, e) => centerControls();
            // 3. لوحة الإحصائيات (Stat Boxes)
            TableLayoutPanel statsLayout = new TableLayoutPanel { Dock = DockStyle.Top, Height = 130, ColumnCount = 3, Padding = new Padding(15) };
            statsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            statsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            statsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));

            lblTotalRevenue = CreateStatCard(statsLayout, "إجمالي الدخل", "0 ل. س", goldAccent, 0);
            lblTotalVisits = CreateStatCard(statsLayout, "إجمالي الزيارات", "0", Color.White, 1);
            lblTotalHours = CreateStatCard(statsLayout, "ساعات الاستهلاك", "0", successColor, 2);

            // 4. الحاوية المركزية للجدول مع حواف ذهبية
            Panel gridContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(25, 10, 25, 25) };
            Panel goldBorderPanel = new Panel { 
                Dock = DockStyle.Fill, 
                Padding = new Padding(1), // سمك الحافة الذهبية
                BackColor = goldAccent 
            };

            gridReports = new DataGridView {
                Dock = DockStyle.Fill,
                BackgroundColor = navyDeep,
                BorderStyle = BorderStyle.None,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AllowUserToAddRows = false,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(40, 60, 90),
                RowTemplate = { Height = 40 }
            };
            
            SetupGridStyle();

            goldBorderPanel.Controls.Add(gridReports);
            gridContainer.Controls.Add(goldBorderPanel);

            this.Controls.Add(gridContainer);
            this.Controls.Add(statsLayout);
            this.Controls.Add(filterPanel);
            this.Controls.Add(headerPanel);
        }

        private DateTimePicker CreateStyledDTP(string labelText)
        {
            Label lbl = new Label { Text = labelText, ForeColor = Color.Silver, AutoSize = true, Font = new Font("Segoe UI Semibold", 9) };
            DateTimePicker dtp = new DateTimePicker { 
                Width = 200, 
                Format = DateTimePickerFormat.Short,
                BackColor = inputBg,
                ForeColor = Color.White
            };
            // فتح الروزنامة عند النقر
            dtp.Enter += (s, e) => SendMessage(dtp.Handle, 0x0104, 0x28, 0);
            
            return dtp;
        }

        private Label CreateStatCard(TableLayoutPanel layout, string title, string value, Color theme, int col)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = navyPanel, Margin = new Padding(8), BorderStyle = BorderStyle.None };
            p.Paint += (s, e) => {
                ControlPaint.DrawBorder(e.Graphics, p.ClientRectangle, Color.FromArgb(40, 60, 90), ButtonBorderStyle.Solid);
            };

            Label lblTitle = new Label { Text = title, Dock = DockStyle.Top, Height = 35, ForeColor = Color.Silver, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Semibold", 10) };
            Label lblVal = new Label { Text = value, Dock = DockStyle.Fill, ForeColor = theme, Font = new Font("Segoe UI Semibold", 20, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
            
            p.Controls.Add(lblVal);
            p.Controls.Add(lblTitle);
            layout.Controls.Add(p, col, 0);
            return lblVal;
        }

        private void SetupGridStyle()
{
    if (gridReports == null) return;

    // 1. الألوان الأساسية
    gridReports.DefaultCellStyle.BackColor = navyPanel;
    gridReports.DefaultCellStyle.ForeColor = Color.White;
    gridReports.DefaultCellStyle.SelectionBackColor = Color.FromArgb(60, 50, 20); 
    gridReports.DefaultCellStyle.SelectionForeColor = goldAccent;
    
    // 2. تنسيق رؤوس الأعمدة (العناوين)
    gridReports.ColumnHeadersDefaultCellStyle.BackColor = navyDeep;
    gridReports.ColumnHeadersDefaultCellStyle.ForeColor = goldAccent;
    gridReports.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold);
    gridReports.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
    
    // --- منع تغيير لون العناوين عند النقر أو التحديد ---
    gridReports.ColumnHeadersDefaultCellStyle.SelectionBackColor = navyDeep;
    gridReports.ColumnHeadersDefaultCellStyle.SelectionForeColor = goldAccent;
    
    gridReports.ColumnHeadersHeight = 50;
    gridReports.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

    // 3. الرسم اليدوي لمنع إطار التركيز وتثبيت شكل العناوين
    gridReports.CellPainting += (s, e) => {
        // إذا كنا نرسم العناوين (RowIndex == -1)
        if (e.RowIndex == -1) {
            // رسم المحتوى الافتراضي مع استثناء خلفية التحديد (SelectionBackground)
            e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.SelectionBackground);
            e.Handled = true;
        }
        
        // منع رسم مستطيل التركيز الأزرق (Focus Rectangle)
        if (e.RowIndex >= 0 && (e.PaintParts & DataGridViewPaintParts.Focus) != 0) {
            e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.Focus);
            e.Handled = true;
        }
    };

    // 4. تعطيل الترتيب (Sorting) لمنع تغيير حالة العناوين البصرية عند النقر
    gridReports.DataBindingComplete += (s, e) => {
        foreach (DataGridViewColumn col in gridReports.Columns) {
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
        }
    };
}

        private void LoadReportData()
{
    try
    {
        using var conn = new SqliteConnection(dbPath);
        conn.Open();

        string dateFrom = dtpFrom!.Value.ToString("yyyy-MM-dd") + " 00:00:00";
        string dateTo = dtpTo!.Value.ToString("yyyy-MM-dd") + " 23:59:59";

        // الاستعلام المعدل لفصل التاريخ والساعات
        string sql = @"
            SELECT 
    v.id as 'رقم العملية',
    m.full_name as 'اسم المنتسب',
    strftime('%Y-%m-%d', v.entry_time) as 'التاريخ',
    CASE 
        WHEN v.seat_number = 0 THEN '---' 
        ELSE strftime('%H:%M', v.entry_time) 
    END as 'دخول',
    CASE 
        WHEN v.seat_number = 0 THEN 'تجديد اشتراك' 
        ELSE strftime('%H:%M', v.exit_time) 
    END as 'خروج',
    CASE 
        WHEN v.seat_number = 0 THEN 0 
        ELSE ROUND(v.duration_minutes, 1) 
    END as 'المدة (د)',
    v.cost as 'المبلغ'
FROM visits v
JOIN members m ON v.member_id = m.id
WHERE v.exit_time IS NOT NULL 
AND v.entry_time BETWEEN @from AND @to
ORDER BY v.entry_time DESC";

        using var cmd = new SqliteCommand(sql, conn);
        cmd.Parameters.AddWithValue("@from", dateFrom);
        cmd.Parameters.AddWithValue("@to", dateTo);

        DataTable dt = new DataTable();
        using var rdr = cmd.ExecuteReader();
        dt.Load(rdr);
        
        gridReports!.DataSource = dt;
        
        // منع التحديد التلقائي للخلية الأولى باللون الأزرق
        gridReports.ClearSelection();
        if (gridReports.CurrentCell != null) gridReports.CurrentCell = null;

        decimal totalRevenue = 0;
        double totalMinutes = 0;
        
        foreach (DataRow row in dt.Rows)
        {
            totalRevenue += Convert.ToDecimal(row["المبلغ"]);
            totalMinutes += Convert.ToDouble(row["المدة (د)"]);
        }

        lblTotalRevenue!.Text = totalRevenue.ToString("N0") + " ل. س";
        lblTotalVisits!.Text = dt.Rows.Count.ToString();
        lblTotalHours!.Text = Math.Round(totalMinutes / 60, 1).ToString();
    }
    catch (Exception ex)
    {
        System.Media.SystemSounds.Hand.Play();
        RoyalAlert.Show("خطأ في تحميل التقارير: " + ex.Message);
    }
}
    }
}