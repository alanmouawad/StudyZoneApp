using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public class QuickMemberSelectForm : Form
    {
        // --- البيانات ---
        public int SelectedMemberId { get; private set; } = -1;
        public string SelectedMemberName { get; private set; } = "";

        // --- الألوان ---
        private Color navyDeep = Color.FromArgb(10, 25, 45);
        private Color navyPanel = Color.FromArgb(15, 35, 65);
        private Color goldColor = Color.FromArgb(255, 215, 0);
        private Color inputBg = Color.FromArgb(25, 50, 85);

        // --- العناصر ---
        private TextBox txtSearch = default!;
        private ListBox lstMembers = default!;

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
            this.DoubleBuffered = true;

            InitializeRoyalUI();
            this.Shown += (s, e) => LoadAllMembers("");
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

            // 4. حاوية القائمة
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
            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            // إضافة العناصر للنموذج
            this.Controls.Add(lblTitle);
            this.Controls.Add(lblSearchHint);
            this.Controls.Add(txtSearch);
            this.Controls.Add(listWrapper);
            this.Controls.Add(btnSelect);
            this.Controls.Add(btnCancel);

            // تفعيل سحب النافذة من أي مكان فارغ
            this.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    ReleaseCapture();
                    SendMessage(this.Handle, 0x112, 0xf012, 0);
                }
            };
        }

        private void LoadAllMembers(string filter = "")
        {
            lstMembers.Items.Clear();
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                string sql = @"SELECT id, full_name, member_code
                               FROM members
                               WHERE full_name LIKE @filter OR IFNULL(member_code, '') LIKE @filter
                               ORDER BY full_name ASC
                               LIMIT 50";
                using var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@filter", $"%{filter.Trim()}%");

                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    lstMembers.Items.Add(new MemberItem
                    {
                        Id = rdr.GetInt32(0),
                        Name = rdr.IsDBNull(1) ? "" : rdr.GetString(1),
                        Code = rdr.IsDBNull(2) ? "" : rdr.GetString(2)
                    });
                }

                if (lstMembers.Items.Count > 0)
                {
                    lstMembers.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                RoyalAlert.Show("تعذر تحميل قائمة الأعضاء: " + ex.Message, "خطأ قاعدة البيانات");
            }
        }

        private void TxtSearch_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && lstMembers.Items.Count > 0)
            {
                lstMembers.Focus();
                if (lstMembers.SelectedIndex < 0) lstMembers.SelectedIndex = 0;
            }
            if (e.KeyCode == Keys.Enter) SelectAndClose();
            if (e.KeyCode == Keys.Escape)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            }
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

        private void LstMembers_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstMembers.Items.Count) return;
            if (lstMembers.Items[e.Index] is not MemberItem item) return;

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            // تلوين الخلفية (الذهبي عند الاختيار)
            using (var bgBrush = new SolidBrush(isSelected ? goldColor : navyPanel))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            // تلوين النص (داكن عند اختيار الخلفية الذهبية ليكون مقروءاً)
            Color itemTextColor = isSelected ? navyDeep : Color.White;
            Color codeColor = isSelected ? Color.FromArgb(60, 60, 60) : Color.Silver;

            using (Font nameFont = new Font("Segoe UI Semibold", 11, FontStyle.Bold))
            using (Font codeFont = new Font("Segoe UI Semibold", 9))
            using (var nameBrush = new SolidBrush(itemTextColor))
            using (var codeBrush = new SolidBrush(codeColor))
            {
                StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Far,
                    FormatFlags = StringFormatFlags.DirectionRightToLeft
                };

                Rectangle textBounds = new Rectangle(e.Bounds.X, e.Bounds.Y + 3, e.Bounds.Width - 10, e.Bounds.Height - 3);
                e.Graphics.DrawString(item.Name, nameFont, nameBrush, textBounds, sf);

                string codeLabel = string.IsNullOrWhiteSpace(item.Code) ? "" : $"#{item.Code}";
                Rectangle codeBounds = new Rectangle(e.Bounds.X, e.Bounds.Y + 25, e.Bounds.Width - 10, e.Bounds.Height - 25);
                e.Graphics.DrawString(codeLabel, codeFont, codeBrush, codeBounds, sf);
            }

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
            public string Name { get; set; } = "";
            public string Code { get; set; } = "";
            public override string ToString() => Name;
        }
    }
}