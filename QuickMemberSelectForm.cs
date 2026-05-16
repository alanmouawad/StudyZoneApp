using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public class QuickMemberSelectForm : Form
    {
        // --- الإعدادات والبيانات ---
        private string dbPath = "Data Source=studyzone.db";
        public int SelectedMemberId { get; private set; } = -1;
        public string SelectedMemberName { get; private set; } = "";

        // --- الألوان ا ---
        private Color navyDeep = Color.FromArgb(10, 25, 45);
        private Color navyPanel = Color.FromArgb(15, 35, 65);
        private Color goldColor = Color.FromArgb(255, 215, 0);
        private Color inputBg = Color.FromArgb(25, 50, 85);
        private Color accentBlue = Color.FromArgb(0, 122, 255);

        // --- العناصر ---
        private TextBox txtSearch;
        private ListBox lstMembers;

        // --- استيراد دوال السحب للنافذة بدون إطار ---
        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private extern static void ReleaseCapture();
        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private extern static void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int lParam);

        public QuickMemberSelectForm()
        {
            // إعدادات النافذة الأساسية
            this.Size = new Size(450, 600);
            this.BackColor = navyDeep;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.RightToLeft = RightToLeft.Yes;

            InitializeRoyalUI();
            LoadAllMembers(""); // تحميل أولي
        }

        private void InitializeRoyalUI()
        {
            // 1. رسم الإطار الذهبي الخارجي
            this.Paint += (s, e) =>
            {
                using (Pen p = new Pen(goldColor, 3f))
                {
                    e.Graphics.DrawRectangle(p, 1, 1, this.Width - 3, this.Height - 3);
                }
            };

            // 2. العنوان الرئيسي
            Label lblTitle = new Label
            {
                Text = " قائمة الأعضاء 👤",
                Font = new Font("Segoe UI Semibold", 16, FontStyle.Bold),
                ForeColor = goldColor,
                Size = new Size(410, 50),
                Location = new Point(20, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };

            // 3. خانة البحث (بتصميم عصري)
            Label lblSearchHint = new Label
            {
                Text = "ابحث بالاسم أو الكود:",
                Font = new Font("Segoe UI Semibold", 10),
                ForeColor = Color.Silver,
                Location = new Point(20, 80),
                Size = new Size(410, 20)
            };

            txtSearch = new TextBox
            {
                Size = new Size(410, 40),
                Location = new Point(20, 105),
                BackColor = inputBg,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI Semibold", 13),
                TextAlign = HorizontalAlignment.Center
            };
            txtSearch.TextChanged += (s, e) => LoadAllMembers(txtSearch.Text);
            txtSearch.KeyDown += TxtSearch_KeyDown;

            // 4. حاوية القائمة (لإضافة لمسة جمالية)
            Panel listWrapper = new Panel
            {
                Size = new Size(410, 350),
                Location = new Point(20, 160),
                BackColor = navyPanel,
                Padding = new Padding(2)
            };

            lstMembers = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = navyPanel,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI Semibold", 12),
                ItemHeight = 45,
                DrawMode = DrawMode.OwnerDrawFixed
            };
            lstMembers.DrawItem += LstMembers_DrawItem;
            lstMembers.DoubleClick += (s, e) => SelectAndClose();
            listWrapper.Controls.Add(lstMembers);

            // 5. أزرار التحكم
            Button btnSelect = new Button
            {
                Text = "تأكيد الاختيار",
                Size = new Size(200, 45),
                Location = new Point(230, 530),
                BackColor = goldColor,
                ForeColor = navyDeep,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSelect.FlatAppearance.BorderSize = 0;
            btnSelect.Click += (s, e) => SelectAndClose();

            Button btnCancel = new Button
            {
                Text = "إلغاء",
                Size = new Size(200, 45),
                Location = new Point(20, 530),
                BackColor = Color.FromArgb(60, 70, 90),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) => this.Close();

            // إضافة العناصر للنموذج
            this.Controls.Add(lblTitle);
            this.Controls.Add(lblSearchHint);
            this.Controls.Add(txtSearch);
            this.Controls.Add(listWrapper);
            this.Controls.Add(btnSelect);
            this.Controls.Add(btnCancel);

            // تفعيل سحب النافذة من أي مكان فارغ
            this.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(this.Handle, 0x112, 0xf012, 0); } };
        }

        private void LoadAllMembers(string filter = "")
        {
            lstMembers.Items.Clear();
            try
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    // جلب أول 10 نتائج مطابقة لسرعة الأداء
                    string sql = "SELECT id, full_name, member_code FROM members WHERE full_name LIKE @filter OR member_code LIKE @filter LIMIT 10";
                    using (var cmd = new SqliteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@filter", $"%{filter}%");
                        using (var rdr = cmd.ExecuteReader())
                        {
                            while (rdr.Read())
                            {
                                lstMembers.Items.Add(new MemberItem
                                {
                                    Id = rdr.GetInt32(0),
                                    Name = rdr.GetString(1),
                                    Code = rdr.GetString(2)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Search Error: " + ex.Message);
            }
        }

        private void TxtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && lstMembers.Items.Count > 0)
            {
                lstMembers.Focus();
                if (lstMembers.SelectedIndex < 0) lstMembers.SelectedIndex = 0;
            }
            if (e.KeyCode == Keys.Enter) SelectAndClose();
            if (e.KeyCode == Keys.Escape) this.Close();
        }

        private void SelectAndClose()
        {
            if (lstMembers.SelectedItem is MemberItem selected)
            {
                this.SelectedMemberId = selected.Id;
                this.SelectedMemberName = selected.Name;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
        }

        private void LstMembers_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var item = (MemberItem)lstMembers.Items[e.Index];
            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            // تلوين الخلفية (الذهبي عند الاختيار)
            e.Graphics.FillRectangle(new SolidBrush(isSelected ? goldColor : navyPanel), e.Bounds);

            // تلوين النص (داكن عند اختيار الخلفية الذهبية ليكون مقروءاً)
            Color textColor = isSelected ? navyDeep : Color.White;
            Color codeColor = isSelected ? Color.FromArgb(60, 60, 60) : Color.DarkGray;

            using (Font nameFont = new Font("Segoe UI Semibold", 11, FontStyle.Bold))
            using (Font codeFont = new Font("Segoe UI Semibold", 9))
            {
                // إعداد تنسيق النص ليكون من اليمين إلى اليسار ومحاذاة لليمين
                StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Far, // محاذاة لليمين
                    FormatFlags = StringFormatFlags.DirectionRightToLeft // الكتابة بالعربية
                };

                // حساب المنطقة المتاحة للرسم (مع ترك هامش بسيط من اليمين 10 بكسل)
                Rectangle textBounds = new Rectangle(e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);

                // 1. رسم الاسم في الأعلى (إزاحة 3 بكسل لترك مسافة علوية)
                e.Graphics.DrawString(item.Name, nameFont, new SolidBrush(textColor), textBounds, sf);

                // 2. رسم الكود تحت الاسم بمسافة (إزاحة 25 بكسل للأسفل لضمان عدم التداخل)
                Rectangle codeBounds = new Rectangle(e.Bounds.X, e.Bounds.Y + 25, e.Bounds.Width - 10, e.Bounds.Height - 25);
                e.Graphics.DrawString($"#{item.Code}", codeFont, new SolidBrush(codeColor), codeBounds, sf);
            }

            // رسم خط فاصل بسيط بين العناصر
            if (!isSelected)
            {
                using (Pen p = new Pen(Color.FromArgb(40, 60, 90), 1))
                {
                    e.Graphics.DrawLine(p, e.Bounds.Left + 10, e.Bounds.Bottom - 1, e.Bounds.Right - 10, e.Bounds.Bottom - 1);
                }
            }
        }

        private class MemberItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Code { get; set; }
            public override string ToString() => Name;
        }
    }
}