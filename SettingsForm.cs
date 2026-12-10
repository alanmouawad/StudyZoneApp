using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.IO;
using System.Runtime.InteropServices;
using System.Globalization;

namespace StudyZoneApp
{
    public class SettingsForm : Form
    {
        private readonly string dbPath = DatabaseManager.ConnectionString;
        private readonly Dictionary<string, TextBox> controlsDict = new Dictionary<string, TextBox>();

        private Color navyDeep = Color.FromArgb(10, 25, 45);
        private Color navyPanel = Color.FromArgb(15, 35, 65);
        private Color goldColor = Color.FromArgb(255, 215, 0);
        private Color inputBg = Color.FromArgb(25, 50, 85);
        private Color dangerColor = Color.FromArgb(180, 50, 50);
        private Color successColor = Color.FromArgb(40, 167, 69);

        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private extern static void ReleaseCapture();
        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private extern static void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int lParam);

        public SettingsForm()
        {
            this.Size = new Size(500, 850);
            this.BackColor = navyDeep;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;

            this.RightToLeft = RightToLeft.No;
            this.RightToLeftLayout = false;

            InitializeRoyalUI();
            LoadCurrentSettings();
        }

        private void InitializeRoyalUI()
        {
            this.Paint += (s, e) =>
            {
                using (Pen p = new Pen(goldColor, 3f))
                {
                    e.Graphics.DrawRectangle(p, 1, 1, this.Width - 3, this.Height - 3);
                }
            };

            Label lblMainTitle = new Label
            {
                Text = "إعدادات النظام ⚙️",
                Font = new Font("Segoe UI Semibold", 18, FontStyle.Bold),
                ForeColor = goldColor,
                Size = new Size(440, 60),
                Location = new Point(30, 25),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblMainTitle);

            int currentY = 100;

            AddSection("المالية والوقت", ref currentY, new (string, string)[] {
                ("سعر الساعة (ل.س)", "hourly_rate"),
                ("رسم الاشتراك الشهري", "min_charge"),
                ("الحد الأقصى للساعات", "max_session_hours")
            });

            AddSection("المقاعد والسعة", ref currentY, new (string, string)[] {
                ("إجمالي المقاعد المتاحة", "total_seats")
            });

            AddOperationsSection(ref currentY);
            AddFooterButtons();

            this.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(this.Handle, 0x112, 0xf012, 0); } };
        }

        private void AddSection(string title, ref int y, (string label, string key)[] items)
        {
            Panel p = new Panel
            {
                Size = new Size(460, 45 + (items.Length * 75)),
                Location = new Point(20, y),
                BackColor = navyPanel
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
                ForeColor = goldColor,
                Size = new Size(440, 30),
                Location = new Point(10, 5),
                TextAlign = ContentAlignment.MiddleRight
            };
            p.Controls.Add(lblTitle);

            int itemY = 40;
            foreach (var item in items)
            {
                Label lbl = new Label
                {
                    Text = item.label,
                    ForeColor = Color.Silver,
                    Size = new Size(440, 20),
                    Location = new Point(10, itemY),
                    TextAlign = ContentAlignment.MiddleRight
                };

                TextBox txt = new TextBox
                {
                    Size = new Size(420, 30),
                    Location = new Point(20, itemY + 22),
                    BackColor = inputBg,
                    ForeColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    TextAlign = HorizontalAlignment.Center,
                    Font = new Font("Segoe UI Semibold", 11),
                    Tag = item.key
                };

                txt.KeyPress += (s, e) =>
                {
                    if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '.') e.Handled = true;
                };

                controlsDict[item.key] = txt;
                p.Controls.Add(lbl);
                p.Controls.Add(txt);
                itemY += 70;
            }

            this.Controls.Add(p);
            y += p.Height + 20;
        }

        private void AddOperationsSection(ref int y)
        {
            Panel p = new Panel { Size = new Size(460, 180), Location = new Point(20, y), BackColor = navyPanel };

            Label lblTitle = new Label
            {
                Text = "العمليات والحماية",
                Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
                ForeColor = goldColor,
                Size = new Size(440, 30),
                Location = new Point(10, 5),
                TextAlign = ContentAlignment.MiddleRight
            };
            p.Controls.Add(lblTitle);

            p.Controls.Add(new Button { Text = "📤 إنشاء نسخة احتياطية", Size = new Size(420, 35), Location = new Point(20, 45), BackColor = goldColor, FlatStyle = FlatStyle.Flat });
            p.Controls.Add(new Button { Text = "🚫 إنهاء الجلسات المتجاوزة", Size = new Size(420, 35), Location = new Point(20, 85), BackColor = dangerColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat });
            p.Controls.Add(new Button { Text = "🗑️ تصفير البيانات اليومية", Size = new Size(420, 35), Location = new Point(20, 125), BackColor = dangerColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat });

            ((Button)p.Controls[1]).Click += (s, e) => BackupDatabase();
            ((Button)p.Controls[2]).Click += (s, e) => ForceCloseOverdueSessions();
            ((Button)p.Controls[3]).Click += (s, e) => ResetDailyVisits();

            this.Controls.Add(p);
            y += 200;
        }

        private void AddFooterButtons()
        {
            Button btnSave = new Button
            {
                Text = "حفظ الإعدادات",
                Size = new Size(160, 45),
                Location = new Point(320, 785),
                BackColor = successColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold)
            };
            btnSave.Click += (s, e) => SaveSettings();

            Button btnClose = new Button
            {
                Text = "إغلاق",
                Size = new Size(160, 45),
                Location = new Point(20, 785),
                BackColor = Color.FromArgb(60, 70, 90),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold)
            };
            btnClose.Click += (s, e) => this.Close();

            this.Controls.Add(btnSave);
            this.Controls.Add(btnClose);
        }

        private void LoadCurrentSettings()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand("SELECT key, value FROM settings", conn);
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    string key = rdr.GetString(0);
                    if (controlsDict.ContainsKey(key)) controlsDict[key].Text = rdr.GetString(1);
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var trans = conn.BeginTransaction();
                foreach (var item in controlsDict)
                {
                    using var cmd = new SqliteCommand("INSERT OR REPLACE INTO settings (key, value) VALUES (@key, @val)", conn, trans);
                    cmd.Parameters.AddWithValue("@val", item.Value.Text.Trim());
                    cmd.Parameters.AddWithValue("@key", item.Key);
                    cmd.ExecuteNonQuery();
                }
                trans.Commit();
                System.Media.SystemSounds.Question.Play();
                RoyalAlert.Show("تم الحفظ بنجاح!");
                this.Close();
            }
            catch (Exception ex)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show(ex.Message);
            }
        }

        private void BackupDatabase()
        {
            try
            {
                string sourcePath = DatabaseManager.GetDbFilePath();
                string backupFolder = Path.GetDirectoryName(sourcePath) ?? AppDomain.CurrentDomain.BaseDirectory;
                string destPath = Path.Combine(backupFolder, $"Backup_{DateTime.Now:yyyyMMdd_HHmm}.db");
                File.Copy(sourcePath, destPath, true);
                System.Media.SystemSounds.Question.Play();
                RoyalAlert.Show($"تمت النسخة الاحتياطية بنجاح:\n{destPath}");
            }
            catch (Exception ex)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show(ex.Message);
            }
        }

        private void ResetDailyVisits()
        {
            if (RoyalAlert.Show("تصفير جميع سجلات الزيارات؟", "تحذير", true) == DialogResult.Yes)
            {
                try
                {
                    using var conn = DatabaseManager.CreateOpenConnection();
                    using var cmd = new SqliteCommand("DELETE FROM visits", conn);
                    cmd.ExecuteNonQuery();
                    System.Media.SystemSounds.Question.Play();
                    RoyalAlert.Show("تم التصفير.");
                }
                catch (Exception ex)
                {
                    System.Media.SystemSounds.Hand.Play();
                    RoyalAlert.Show(ex.Message);
                }
            }
        }

        private void ForceCloseOverdueSessions()
        {
            System.Media.SystemSounds.Asterisk.Play();
            if (RoyalAlert.Show("سيتم إغلاق جميع الجلسات التي تجاوزت الحد الأقصى المسموح به.\nهل تريد الاستمرار؟",
                "تأكيد العمليات", true) == DialogResult.No) return;

            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();

                double maxHours = 0;
                decimal hourlyRate = 0m, minCharge = 0m;
                using (var cmdSettings = new SqliteCommand("SELECT key, value FROM settings WHERE key IN ('max_session_hours', 'hourly_rate', 'min_charge')", conn))
                using (var rdr = cmdSettings.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        string k = rdr.GetString(0);
                        string v = rdr.GetString(1);
                        if (k == "max_session_hours") double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out maxHours);
                        if (k == "hourly_rate") decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out hourlyRate);
                        if (k == "min_charge") decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out minCharge);
                    }
                }

                List<(int id, decimal finalCost, int minutes)> toClose = new List<(int, decimal, int)>();
                using (var cmdOpenVisits = new SqliteCommand("SELECT id, entry_time FROM visits WHERE exit_time IS NULL", conn))
                using (var rdr = cmdOpenVisits.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        int id = rdr.GetInt32(0);
                        DateTime entryTime = DateTime.Parse(rdr.GetString(1));
                        TimeSpan duration = DateTime.Now - entryTime;

                        if (duration.TotalHours >= maxHours && maxHours > 0)
                        {
                            decimal actualCost = (decimal)duration.TotalHours * hourlyRate;
                            decimal finalCost = Math.Max(actualCost, minCharge);
                            toClose.Add((id, finalCost, (int)duration.TotalMinutes));
                        }
                    }
                }

                int closedCount = 0;
                using var trans = conn.BeginTransaction();
                foreach (var v in toClose)
                {
                    using var up = new SqliteCommand("UPDATE visits SET exit_time=@e, duration_minutes=@d, cost=@c WHERE id=@i", conn, trans);
                    up.Parameters.AddWithValue("@e", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    up.Parameters.AddWithValue("@d", v.minutes);
                    up.Parameters.AddWithValue("@c", v.finalCost);
                    up.Parameters.AddWithValue("@i", v.id);
                    up.ExecuteNonQuery();
                    closedCount++;
                }
                trans.Commit();

                string msg = $"تم إنهاء {closedCount} جلسة متجاوزة بنجاح.";
                if (minCharge > 0)
                {
                    msg += $"\nملاحظة: تم تطبيق الحد الأدنى ({minCharge} ل.س) على الجلسات التي لم تصل تكلفتها لهذا المبلغ.";
                }
                System.Media.SystemSounds.Question.Play();
                RoyalAlert.Show(msg, "تمت العملية");
            }
            catch (Exception ex)
            {
                System.Media.SystemSounds.Hand.Play();
                RoyalAlert.Show("حدث خطأ أثناء الإنهاء القسري: " + ex.Message);
            }
        }
    }
}