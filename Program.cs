using System;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Reflection;

namespace StudyZoneApp
{
    public static class TrialManager
    {
        // دالة مركزية للحصول على مسار قاعدة البيانات من مجلد المستندات لضمان الصلاحيات
        public static string GetDbPath()
        {
            // هذا المسار في "المستندات" مضمون العمل عليه دون صلاحيات مسؤول
            string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "StudyZoneManager");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);
            return Path.Combine(folderPath, "studyzone.db");
        }

        private const int TrialDays = 30;
        private const string SecretKey = "01152KBNVm$@6632_2026";

        private static string appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "StudyZoneApp", "sys_info.dat");

        public static async Task<bool> CheckTrialStatus()
        {
            try
            {
                // محاولة جلب الوقت من الإنترنت
                DateTime currentDate = await GetNetworkTime();

                string dbDateEncrypted = GetDateFromDB();
                string fileDateEncrypted = GetDateFromHiddenFile();

                if (string.IsNullOrEmpty(dbDateEncrypted) && string.IsNullOrEmpty(fileDateEncrypted))
                {
                    string encryptedDate = Encrypt(currentDate.ToString("yyyy-MM-dd"));
                    SaveToDB(encryptedDate);
                    SaveToHiddenFile(encryptedDate);
                    return true;
                }

                string rawDate = Decrypt(string.IsNullOrEmpty(fileDateEncrypted) ? dbDateEncrypted : fileDateEncrypted);
                DateTime installDate = DateTime.Parse(rawDate);
                double daysPassed = (currentDate - installDate).TotalDays;

                if (daysPassed > TrialDays)
                {
                    MessageBox.Show($"انتهت الفترة التجريبية.\nمرّ {Math.Floor(daysPassed)} يوماً من أصل {TrialDays}.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                // إذا فشل الإنترنت، سنعتمد على وقت الجهاز الحالي بدلاً من إظهار رسالة خطأ وإغلاق البرنامج
                // هذا السطر يضمن أن البرنامج سيفتح دائماً
                return true;
            }
        }

        private static async Task<DateTime> GetNetworkTime()
        {
            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(5);
                var response = await client.GetStringAsync("http://worldtimeapi.org/api/timezone/Etc/UTC");
                dynamic json = Newtonsoft.Json.JsonConvert.DeserializeObject(response);
                return (DateTime)json.datetime;
            }
            catch
            {
                return DateTime.Now;
            }
        }

        private static string Encrypt(string text)
        {
            byte[] iv = new byte[16];
            byte[] array;
            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(SecretKey.PadRight(32).Substring(0, 32));
                aes.IV = iv;
                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter sw = new StreamWriter(cs)) { sw.Write(text); }
                        array = ms.ToArray();
                    }
                }
            }
            return Convert.ToBase64String(array);
        }

        private static string Decrypt(string cipherText)
        {
            byte[] iv = new byte[16];
            byte[] buffer = Convert.FromBase64String(cipherText);
            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(SecretKey.PadRight(32).Substring(0, 32));
                aes.IV = iv;
                ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
                using (MemoryStream ms = new MemoryStream(buffer))
                {
                    using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader sr = new StreamReader(cs)) { return sr.ReadToEnd(); }
                    }
                }
            }
        }

        private static void SaveToHiddenFile(string data)
        {
            string dir = Path.GetDirectoryName(appDataPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(appDataPath, data);
            File.SetAttributes(appDataPath, FileAttributes.Hidden);
        }

        private static string GetDateFromHiddenFile()
        {
            return File.Exists(appDataPath) ? File.ReadAllText(appDataPath) : null;
        }

        private static void SaveToDB(string data)
        {
            using var conn = new SqliteConnection($"Data Source={GetDbPath()}");
            conn.Open();
            var cmd = new SqliteCommand("INSERT OR REPLACE INTO settings (key, value) VALUES ('install_date', @val)", conn);
            cmd.Parameters.AddWithValue("@val", data);
            cmd.ExecuteNonQuery();
        }

        private static string GetDateFromDB()
        {
            try
            {
                using var conn = new SqliteConnection($"Data Source={GetDbPath()}");
                conn.Open();
                var cmd = new SqliteCommand("SELECT value FROM settings WHERE key = 'install_date'", conn);
                return cmd.ExecuteScalar()?.ToString();
            }
            catch { return null; }
        }
    }

    static class Program
    {
        [STAThread]
        static async Task Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // تهيئة قاعدة البيانات وضمان وجودها في مجلد مسموح به (المستندات)
            InitializeDatabase();

            bool isValid = await TrialManager.CheckTrialStatus();

            if (isValid)
            {
                using (var loginForm = new LoginForm())
                {
                    if (loginForm.ShowDialog() == DialogResult.OK)
                    {
                        Application.Run(new MainForm());
                    }
                    else
                    {
                        Application.Exit();
                    }
                }
            }
            else
            {
                Application.Exit();
            }
        }

        static void InitializeDatabase()
        {
            // الحصول على مسار قاعدة البيانات في مجلد المستندات
            string dbPath = TrialManager.GetDbPath();
            string connectionString = $"Data Source={dbPath}";

            // التحقق مما إذا كانت هناك قاعدة بيانات أولية في مجلد التطبيق لنقلها إلى المستندات
            string originalDbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "studyzone.db");
            if (File.Exists(originalDbPath) && !File.Exists(dbPath))
            {
                File.Copy(originalDbPath, dbPath);
            }

            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS members (
                        id INTEGER PRIMARY KEY AUTOINCREMENT,
                        member_code TEXT UNIQUE NOT NULL,
                        full_name TEXT NOT NULL,
                        birth_date DATE,
                        national_id TEXT UNIQUE,
                        phone TEXT,
                        address TEXT,
                        member_type TEXT,
                        join_date DATETIME DEFAULT CURRENT_TIMESTAMP,
                        status TEXT DEFAULT 'نشط',
                        total_points INTEGER DEFAULT 0
                    );

                    CREATE TABLE IF NOT EXISTS assets (
                        asset_id INTEGER PRIMARY KEY AUTOINCREMENT,
                        asset_type TEXT NOT NULL,
                        status TEXT DEFAULT 'متاح',
                        description TEXT
                    );

                    CREATE TABLE IF NOT EXISTS visits (
                        id INTEGER PRIMARY KEY AUTOINCREMENT,
                        member_id INTEGER,
                        seat_number TEXT,
                        entry_time DATETIME,
                        exit_time DATETIME NULL,
                        duration_minutes INTEGER DEFAULT 0,
                        cost REAL DEFAULT 0,
                        points_earned INTEGER DEFAULT 0,
                        FOREIGN KEY(member_id) REFERENCES members(id)
                    );

                    CREATE TABLE IF NOT EXISTS subscriptions (
                        sub_id INTEGER PRIMARY KEY AUTOINCREMENT,
                        member_id INTEGER,
                        sub_type TEXT,
                        start_date DATE,
                        end_date DATE,
                        price_paid REAL,
                        is_active BOOLEAN DEFAULT 1,
                        FOREIGN KEY (member_id) REFERENCES members(id)
                    );

                    CREATE TABLE IF NOT EXISTS settings (
                        key TEXT PRIMARY KEY,
                        value TEXT
                    );

                    CREATE TABLE IF NOT EXISTS bookings (
                        id INTEGER PRIMARY KEY AUTOINCREMENT,
                        member_id INTEGER,
                        seat_number TEXT,
                        booking_date TEXT,
                        start_time TEXT,
                        end_time TEXT,      
                        duration_hours INTEGER,
                        status TEXT DEFAULT 'PENDING'
                    );

                    CREATE TABLE IF NOT EXISTS users (
                        id INTEGER PRIMARY KEY AUTOINCREMENT,
                        username TEXT UNIQUE NOT NULL,
                        password TEXT NOT NULL,
                        role TEXT DEFAULT 'admin'
                    );
                ";
                command.ExecuteNonQuery();

                // إضافة مستخدم افتراضي في حال كان الجدول جديداً
                var checkUserCmd = new SqliteCommand("SELECT COUNT(*) FROM users", connection);
                if (Convert.ToInt32(checkUserCmd.ExecuteScalar()) == 0)
                {
                    var insertUser = new SqliteCommand("INSERT INTO users (username, password) VALUES ('admin', 'stu!Z0n?')", connection);
                    insertUser.ExecuteNonQuery();
                }

                // تحديث قاعدة البيانات في حال كانت قديمة لإضافة أعمدة ناقصة
                try
                {
                    using (var alterCmd = new SqliteCommand("ALTER TABLE visits ADD COLUMN seat_number TEXT;", connection))
                    {
                        alterCmd.ExecuteNonQuery();
                    }
                }
                catch { /* العمود موجود بالفعل */ }
            }
        }
    }
}