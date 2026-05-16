using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public class AddBookingForm : Form
    {
        // الخصائص المطلوبة لـ MainForm
        public int SelectedMemberId { get; private set; }
        public string SelectedSeat { get; private set; } = "";
        public DateTime SelectedDate { get; private set; }
        public DateTime SelectedHour { get; private set; }
        public int SelectedDuration { get; private set; }

        // الألوان
        private Color primaryBg = Color.FromArgb(20, 30, 50);
        private Color goldColor = Color.FromArgb(255, 215, 0);
        private Color inputBg = Color.FromArgb(30, 40, 60);
        private Color successColor = Color.FromArgb(40, 167, 69);
        private Color textColor = Color.White;

        private ComboBox comboMembers;
        private ComboBox comboSeats;
        private DateTimePicker datePicker;
        private DateTimePicker timePicker;
        private NumericUpDown numDuration;
        private string dbPath = "Data Source=studyzone.db";

        // استيراد دوال السحب
        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private extern static void ReleaseCapture();
        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private extern static void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int lParam);

        public AddBookingForm()
        {
            this.Size = new Size(460, 620);
            this.BackColor = primaryBg;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.DoubleBuffered = true;

            InitializeControls();
            LoadMembers();
            LoadSeats();
        }

        private void InitializeControls()
        {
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

            // تفعيل سحب النافذة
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
                Text = "إضافة حجز مسبق",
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

            // 1. اختيار المنتسب
            CreateLabel(":المنتسب المختار", startY, fieldX);
            comboMembers = new ComboBox
            {
                Size = new Size(380, 35),
                Location = new Point(fieldX, startY + 25),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = inputBg,
                ForeColor = textColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11)
            };
            this.Controls.Add(comboMembers);

            // 2. اختيار المقعد
            CreateLabel(":رقم المقعد", startY + spacing, fieldX);
            comboSeats = new ComboBox
            {
                Size = new Size(380, 35),
                Location = new Point(fieldX, startY + spacing + 25),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = inputBg,
                ForeColor = textColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11)
            };
            this.Controls.Add(comboSeats);

            // 3. تاريخ الحجز
            CreateLabel(":تاريخ الحجز", startY + (spacing * 2), fieldX);
            datePicker = new DateTimePicker
            {
                Size = new Size(380, 35),
                Location = new Point(fieldX, startY + (spacing * 2) + 25),
                Format = DateTimePickerFormat.Short,
                MinDate = DateTime.Today,
                Font = new Font("Segoe UI Semibold", 12)
            };
            this.Controls.Add(datePicker);

            // 4. ساعة بدء الحجز
            CreateLabel(":ساعة بدء الحجز (HH:mm)", startY + (spacing * 3), fieldX);
            timePicker = new DateTimePicker
            {
                Size = new Size(380, 35),
                Location = new Point(fieldX, startY + (spacing * 3) + 25), // جهة اليمين
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
                BackColor = inputBg,
                ForeColor = textColor,
                Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold)
            };
            this.Controls.Add(timePicker);

            // 5. عدد الساعات
            CreateLabel(":مدة الحجز (ساعة)", startY + (spacing * 4), fieldX); // تسمية موازية
            numDuration = new NumericUpDown
            {
                Size = new Size(380, 35),
                Location = new Point(fieldX, startY + (spacing * 4) + 25), // جهة اليسار
                Minimum = 1,
                Maximum = 12,
                Value = 1,
                BackColor = inputBg,
                ForeColor = textColor,
                TextAlign = HorizontalAlignment.Center,
                Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold)
            };
            this.Controls.Add(numDuration);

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
                Font = new Font("Segoe UI Semibold", 9),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lbl);
        }

        private void AddActionButtons()
        {
            Button btnSave = new Button
            {
                Text = "تأكيد الحجز",
                Size = new Size(130, 45),
                Location = new Point(240, 530),
                BackColor = successColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            Button btnCancel = new Button
            {
                Text = "إلغاء",
                Size = new Size(130, 45),
                Location = new Point(100, 530),
                BackColor = Color.FromArgb(80, 80, 90),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            this.Controls.Add(btnSave);
            this.Controls.Add(btnCancel);
        }

        private void LoadMembers()
        {
            try
            {
                using var conn = new SqliteConnection(dbPath);
                conn.Open();
                using var cmd = new SqliteCommand("SELECT id, full_name FROM members ORDER BY full_name ASC", conn);
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    comboMembers.Items.Add(new MemberItem { Name = rdr.GetString(1), Id = rdr.GetInt32(0) });
                }
                comboMembers.DisplayMember = "Name";
            }
            catch { }
        }

        private void LoadSeats()
        {
            int totalSeats = 50;
            try
            {
                using var conn = new SqliteConnection(dbPath);
                conn.Open();
                var result = new SqliteCommand("SELECT value FROM settings WHERE key='total_seats'", conn).ExecuteScalar();
                totalSeats = result != null ? Convert.ToInt32(result) : 50;
            }
            catch { }

            for (int i = 1; i <= totalSeats; i++) comboSeats.Items.Add(i.ToString());
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (comboMembers.SelectedItem == null || comboSeats.SelectedItem == null)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show("يرجى اختيار المنتسب ورقم المقعد لإتمام الحجز.", "بيانات ناقصة");
                return;
            }

            var selectedMember = (MemberItem)comboMembers.SelectedItem;
            SelectedMemberId = selectedMember.Id;
            SelectedSeat = comboSeats.SelectedItem.ToString() ?? "";
            SelectedDate = datePicker.Value.Date;
            SelectedHour = timePicker.Value;
            SelectedDuration = (int)numDuration.Value;
            DateTime SelectedEndTime = SelectedHour.AddHours(SelectedDuration);
            System.Media.SystemSounds.Question.Play();
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private class MemberItem
        {
            public string Name { get; set; } = "";
            public int Id { get; set; }
            public override string ToString() => Name;
        }

    }
}