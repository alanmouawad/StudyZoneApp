using System;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace StudyZoneApp
{
    public static class TrialManager
    {
        public static string GetDbPath() => DatabaseManager.GetDbFilePath();

        private const int TrialDays = 30;

        private static string appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "StudyZoneApp", "sys_info.dat");

        private static byte[] GetAesKey()
        {
            string envKey = Environment.GetEnvironmentVariable("STUDYZONE_TRIAL_KEY") ?? string.Empty;
            string entropy = $"{envKey}|{Environment.MachineName}|{Environment.UserName}|StudyZoneApp";
            return SHA256.HashData(Encoding.UTF8.GetBytes(entropy));
        }

        public static async Task<bool> CheckTrialStatus()
        {
            try
            {
                DateTime currentDate = await GetNetworkTime();

                string dbDateEncrypted = GetDateFromDB() ?? string.Empty;
                string fileDateEncrypted = GetDateFromHiddenFile() ?? string.Empty;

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
                    MessageBox.Show(
                        $"انتهت الفترة التجريبية.\nمرّ {Math.Floor(daysPassed)} يوماً من أصل {TrialDays}.",
                        "تنبيه",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Stop
                    );
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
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
                dynamic? json = Newtonsoft.Json.JsonConvert.DeserializeObject(response);
                if (json?.datetime != null)
                {
                    return (DateTime)json.datetime;
                }
                return DateTime.Now;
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
                aes.Key = GetAesKey();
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
                aes.Key = GetAesKey();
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
            string? dir = Path.GetDirectoryName(appDataPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(appDataPath, data);
            File.SetAttributes(appDataPath, FileAttributes.Hidden);
        }

        private static string? GetDateFromHiddenFile()
        {
            return File.Exists(appDataPath) ? File.ReadAllText(appDataPath) : null;
        }

        private static void SaveToDB(string data)
        {
            using var conn = DatabaseManager.CreateOpenConnection();
            using var cmd = new SqliteCommand(
                "INSERT OR REPLACE INTO settings (key, value) VALUES ('install_date', @val)",
                conn
            );
            cmd.Parameters.AddWithValue("@val", data);
            cmd.ExecuteNonQuery();
        }

        private static string? GetDateFromDB()
        {
            try
            {
                using var conn = DatabaseManager.CreateOpenConnection();
                using var cmd = new SqliteCommand(
                    "SELECT value FROM settings WHERE key = 'install_date' LIMIT 1",
                    conn
                );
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
            DatabaseManager.Initialize();

            using var connection = DatabaseManager.CreateOpenConnection();
            var checkUserCmd = new SqliteCommand("SELECT COUNT(*) FROM users", connection);
            if (Convert.ToInt32(checkUserCmd.ExecuteScalar()) == 0)
            {
                string defaultPassword = Environment.GetEnvironmentVariable("STUDYZONE_ADMIN_PASSWORD") ?? "stu!Z0n?";
                string passwordHash = PasswordHasher.HashPassword(defaultPassword);

                using var insertUser = new SqliteCommand(
                    "INSERT INTO users (username, password, role) VALUES ('admin', @pass, 'admin')",
                    connection
                );
                insertUser.Parameters.AddWithValue("@pass", passwordHash);
                insertUser.ExecuteNonQuery();
            }
        }
    }
}