using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace StudyZoneApp
{
    public static class RoyalAlert
    {
        // إعدادات الألوان
        private static Color PrimaryBg = Color.FromArgb(250, 250, 250);
        private static Color GoldColor = Color.FromArgb(184, 134, 11);
        private static Color TextColor = Color.FromArgb(40, 40, 60);
        private static Color SuccessColor = Color.FromArgb(40, 167, 69);
        private static int CornerRadius = 20;

        // استيراد مكتبات النظام للسماح بتحريك النافذة بالماوس
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        /// <summary>
        /// الدالة الأساسية والوحيدة لإظهار التنبيهات والخيارات
        /// </summary>
        public static DialogResult Show(string message, string title = "إشعار", bool isConfirm = false)
        {
            Form alert = new Form();
            alert.Size = new Size(500, 220);
            alert.BackColor = PrimaryBg; // استخدام لون صلب لمنع تداخل النصوص
            alert.FormBorderStyle = FormBorderStyle.None;
            alert.StartPosition = FormStartPosition.CenterScreen;
            alert.TopMost = true;

            // حساب الارتفاع المطلوب بناءً على طول النص
            int lineCount = message.Split('\n').Length;
            if (lineCount > 2) alert.Height += (lineCount - 2) * 25;

            // تحسين جودة الرسم ومنع الوميض (Flicker)
            typeof(Form).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, alert, new object[] { true });

            // رسم الإطار والظل والجماليات
            alert.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                
                // رسم حدود ذهبية متدرجة
                Rectangle rect = new Rectangle(0, 0, alert.Width - 1, alert.Height - 1);
                using (Pen p = new Pen(GoldColor, 3f))
                {
                    g.DrawRectangle(p, rect);
                }

                // رسم أيقونة المعلومات "i" بشكل ملكي
                using (Pen iconPen = new Pen(GoldColor, 2f))
                {
                    g.DrawEllipse(iconPen, 25, 20, 35, 35);
                    g.DrawString("i", new Font("Times New Roman", 18, FontStyle.Bold | FontStyle.Italic),
                        new SolidBrush(GoldColor), 35, 21);
                }
            };

            // عنوان التنبيه
            Label lblTitle = new Label
            {
                Text = title,
                Size = new Size(380, 40),
                Location = new Point(80, 20),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = GoldColor,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 13, FontStyle.Bold),
                RightToLeft = RightToLeft.Yes
            };

            // نص الرسالة (حل مشكلة التداخل هنا عبر ضبط الحجم والشفافية)
            Label lblText = new Label
            {
                Text = message,
                ForeColor = TextColor,
                Font = new Font("Segoe UI Semibold", 11),
                Location = new Point(20, 75),
                Size = new Size(460, (lineCount * 28) + 10),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                RightToLeft = RightToLeft.Yes
            };

            int buttonsY = alert.Height - 60;

            // منطق الأزرار
            if (isConfirm)
            {
                // زر الإلغاء
                Button btnNo = CreateFooterButton("إلغاء", Color.FromArgb(220, 220, 230), 80, buttonsY, Color.Black);
                btnNo.Click += (s, e) => { alert.DialogResult = DialogResult.No; alert.Close(); };
                
                // زر التأكيد
                Button btnYes = CreateFooterButton("تأكيد", SuccessColor, 310, buttonsY, Color.White);
                btnYes.Click += (s, e) => { alert.DialogResult = DialogResult.Yes; alert.Close(); };
                
                alert.Controls.Add(btnNo);
                alert.Controls.Add(btnYes);
            }
            else
            {
                // زر موافق في حالة الإشعار العادي
                Button btnOk = CreateFooterButton("حسناً", SuccessColor, 195, buttonsY, Color.White);
                btnOk.Click += (s, e) => { alert.DialogResult = DialogResult.OK; alert.Close(); };
                alert.Controls.Add(btnOk);
            }

            // تفعيل سحب النافذة من خلال العنوان
            lblTitle.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    ReleaseCapture();
                    SendMessage(alert.Handle, 0xA1, 0x2, 0);
                }
            };

            alert.Controls.Add(lblText);
            alert.Controls.Add(lblTitle);

            return alert.ShowDialog();
        }

        private static Button CreateFooterButton(string text, Color bg, int x, int y, Color fore)
        {
            Button btn = new Button
            {
                Text = text,
                Size = new Size(110, 38),
                Location = new Point(x, y),
                BackColor = bg,
                ForeColor = fore,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        // دالة مساعدة لرسم المسارات المنحنية إذا لزم الأمر
        private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}