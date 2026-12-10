using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace StudyZoneApp
{
    public static class DatabaseManager
    {
        public static string GetDbFilePath()
        {
            string folderPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "StudyZoneManager"
            );
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }
            return Path.Combine(folderPath, "studyzone.db");
        }

        public static string ConnectionString => $"Data Source={GetDbFilePath()}";

        public static SqliteConnection CreateOpenConnection()
        {
            var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
            cmd.ExecuteNonQuery();
            return conn;
        }

        public static void Initialize()
        {
            string dbPath = GetDbFilePath();
            string legacyDbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "studyzone.db");
            if (File.Exists(legacyDbPath) && !File.Exists(dbPath))
            {
                File.Copy(legacyDbPath, dbPath);
            }

            using var conn = CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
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
                    wallet_balance REAL DEFAULT 0,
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
                    duration_hours INTEGER DEFAULT 1,
                    status TEXT DEFAULT 'PENDING',
                    FOREIGN KEY(member_id) REFERENCES members(id)
                );

                CREATE TABLE IF NOT EXISTS users (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    username TEXT UNIQUE NOT NULL,
                    password TEXT NOT NULL,
                    role TEXT DEFAULT 'admin'
                );

                INSERT OR IGNORE INTO settings (key, value) VALUES ('last_subs_check', '2001-01-01');
            ";
            cmd.ExecuteNonQuery();

            EnsureColumnExists(conn, "members", "wallet_balance", "REAL DEFAULT 0");
            EnsureColumnExists(conn, "visits", "seat_number", "TEXT");

            using var countUsersCmd = new SqliteCommand("SELECT COUNT(*) FROM users", conn);
            if (Convert.ToInt32(countUsersCmd.ExecuteScalar()) == 0)
            {
                using var insertAdmin = new SqliteCommand(
                    "INSERT INTO users (username, password, role) VALUES ('admin', 'stu!Z0n?', 'admin')",
                    conn
                );
                insertAdmin.ExecuteNonQuery();
            }
        }

        private static void EnsureColumnExists(SqliteConnection conn, string tableName, string columnName, string columnDef)
        {
            using var pragmaCmd = new SqliteCommand($"PRAGMA table_info({tableName});", conn);
            using var reader = pragmaCmd.ExecuteReader();
            while (reader.Read())
            {
                if (string.Equals(reader["name"]?.ToString(), columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            using var alterCmd = new SqliteCommand($"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnDef};", conn);
            alterCmd.ExecuteNonQuery();
        }
    }
}