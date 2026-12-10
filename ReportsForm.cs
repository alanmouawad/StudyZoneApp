using System;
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
        private readonly string dbPath = DatabaseManager.ConnectionString;
        private DataGridView? gridReports;
        private Label? lblTotalRevenue;
        private Label? lblTotalHours;
        private Label? lblTotalVisits;
        private DateTimePicker? dtpFrom;
        private DateTimePicker? dtpTo;

        private Color navyDeep = Color.FromArgb(10, 25, 45);
        private Color navyPanel = Color.FromArgb(15, 35, 65);
        private Color goldAccent = Color.FromArgb(212, 175, 55);
        private Color inputBg = Color.FromArgb(25, 50, 85);
        private Color successColor = Color.FromArgb(46, 204, 113);

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000;
                return cp;
            }
        }

        public ReportsForm()
        {
            this.Text = "📊 التقارير التحليلية| Study Zone";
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
            Panel headerPanel = new Panel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(20) };
            headerPanel.Paint += (s, e) =>
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(headerPanel.ClientRectangle, navyDeep, navyPanel, LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(brush, headerPanel.ClientRectangle);

                int lw = (int)(headerPanel.Width * 0.8);
                Rectangle lineRect = new Rectangle((headerPanel.Width - lw) / 2, headerPanel.Height - 2, lw, 2);
                using (LinearGradientBrush lineBrush = new LinearGradientBrush(lineRect, Color.Transparent, goldAccent, 0f))
                {
                    ColorBlend cb = new ColorBlend
                    {
                        Colors = new Color[] { Color.Transparent, goldAccent, Color.Transparent },
                        Positions = new float[] { 0f, 0.5f, 1f }
                    };
                    lineBrush.InterpolationColors = cb;
                    e.Graphics.FillRectangle(lineBrush, lineRect);
                }
            };

            Label lblTitle = new Label
            {
                Text = "تقارير النشاط المالي والزمني",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 20, FontStyle.Bold),
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            headerPanel.Controls.Add(lblTitle);

            Panel filterPanel = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Color.Transparent };

            dtpFrom = CreateStyledDTP("من تاريخ:");
            dtpFrom.Width = 180;
            dtpFrom.Value = DateTime.Now.AddDays(-7);

            dtpTo = CreateStyledDTP("إلى تاريخ:");
            dtpTo.Width = 180;

            Button btnFilter = new Button
            {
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

            filterPanel.Controls.AddRange(new Control[] { dtpFrom, dtpTo, btnFilter });

            Action centerControls = () =>
            {
                int spacing = 20;
                int totalWidth = dtpFrom.Width + dtpTo.Width + btnFilter.Width + (spacing * 2);
                int startX = (filterPanel.Width - totalWidth) / 2;
                int yPos = 35;

                dtpFrom.Location = new Point(startX + totalWidth - dtpFrom.Width, yPos);
                dtpTo.Location = new Point(dtpFrom.Left - dtpTo.Width - spacing, yPos);
                btnFilter.Location = new Point(dtpTo.Left - btnFilter.Width - spacing, yPos - 2);
            };

            filterPanel.SizeChanged += (s, e) => centerControls();
            this.Load += (s, e) => centerControls();

            TableLayoutPanel statsLayout = new TableLayoutPanel { Dock = DockStyle.Top, Height = 130, ColumnCount = 3, Padding = new Padding(15) };
            statsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            statsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            statsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));

            lblTotalRevenue = CreateStatCard(statsLayout, "إجمالي الدخل", "0 ل. س", goldAccent, 0);
            lblTotalVisits = CreateStatCard(statsLayout, "إجمالي الزيارات", "0", Color.White, 1);
            lblTotalHours = CreateStatCard(statsLayout, "ساعات الاستهلاك", "0", successColor, 2);

            Panel gridContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(25, 10, 25, 25) };
            Panel goldBorderPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(1),
                BackColor = goldAccent
            };

            gridReports = new DataGridView
            {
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
            DateTimePicker dtp = new DateTimePicker
            {
                Width = 200,
                Format = DateTimePickerFormat.Short,
                BackColor = inputBg,
                ForeColor = Color.White
            };
            dtp.Enter += (s, e) => SendMessage(dtp.Handle, 0x0104, 0x28, 0);
            return dtp;
        }

        private Label CreateStatCard(TableLayoutPanel layout, string title, string value, Color theme, int col)
        {
            Panel p = new Panel { Dock = DockStyle.Fill, BackColor = navyPanel, Margin = new Padding(8), BorderStyle = BorderStyle.None };
            p.Paint += (s, e) =>
            {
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

            gridReports.DefaultCellStyle.BackColor = navyPanel;
            gridReports.DefaultCellStyle.ForeColor = Color.White;
            gridReports.DefaultCellStyle.SelectionBackColor = Color.FromArgb(60, 50, 20);
            gridReports.DefaultCellStyle.SelectionForeColor = goldAccent;

            gridReports.ColumnHeadersDefaultCellStyle.BackColor = navyDeep;
            gridReports.ColumnHeadersDefaultCellStyle.ForeColor = goldAccent;
            gridReports.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold);
            gridReports.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            gridReports.ColumnHeadersDefaultCellStyle.SelectionBackColor = navyDeep;
            gridReports.ColumnHeadersDefaultCellStyle.SelectionForeColor = goldAccent;

            gridReports.ColumnHeadersHeight = 50;
            gridReports.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            gridReports.CellPainting += (s, e) =>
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

            gridReports.DataBindingComplete += (s, e) =>
            {
                foreach (DataGridViewColumn col in gridReports.Columns)
                {
                    col.SortMode = DataGridViewColumnSortMode.NotSortable;
                }
            };
        }

        private void LoadReportData()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();

                string dateFrom = dtpFrom!.Value.Date.ToString("yyyy-MM-dd");
                string dateTo = dtpTo!.Value.Date.ToString("yyyy-MM-dd");

                string sql = @"
                    SELECT
                        v.id as 'رقم العملية',
                        m.full_name as 'اسم المنتسب',
                        strftime('%Y-%m-%d', v.entry_time) as 'التاريخ',
                        CASE
                            WHEN v.seat_number = '0' THEN '---'
                            ELSE strftime('%H:%M', v.entry_time)
                        END as 'دخول',
                        CASE
                            WHEN v.seat_number = '0' THEN 'تجديد اشتراك'
                            ELSE strftime('%H:%M', v.exit_time)
                        END as 'خروج',
                        CASE
                            WHEN v.seat_number = '0' THEN 0
                            ELSE ROUND(COALESCE(v.duration_minutes, 0), 1)
                        END as 'المدة (د)',
                        COALESCE(v.cost, 0) as 'المبلغ'
                    FROM visits v
                    JOIN members m ON v.member_id = m.id
                    WHERE v.exit_time IS NOT NULL
                      AND date(v.entry_time) BETWEEN @from AND @to
                    ORDER BY v.entry_time DESC";

                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@from", dateFrom);
                cmd.Parameters.AddWithValue("@to", dateTo);

                DataTable dt = new DataTable();
                using var rdr = cmd.ExecuteReader();
                dt.Load(rdr);

                gridReports!.DataSource = dt;
                gridReports.ClearSelection();
                if (gridReports.CurrentCell != null) gridReports.CurrentCell = null;

                decimal totalRevenue = 0m;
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