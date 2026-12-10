# 📚 StudyZoneApp

![.NET](https://img.shields.io/badge/.NET-7.0%20Windows%20Forms-512BD4?style=flat-square&logo=dotnet)
![C#](https://img.shields.io/badge/C%23-11-239120?style=flat-square&logo=csharp)
![SQLite](https://img.shields.io/badge/Database-SQLite-003B57?style=flat-square&logo=sqlite)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?style=flat-square&logo=windows)

**StudyZoneApp** is a desktop management system designed for study zones, quiet reading halls, and co-working spaces. Built with **C# (.NET 7.0 Windows Forms)** and **SQLite**, it features a custom dark navy and gold right-to-left (RTL) Arabic interface, real-time seat tracking, advance booking conflict detection, member wallets, loyalty points, and financial analytics.

---

## ✨ Key Features

* **🪑 Interactive Hall Map & Live Dashboard**
  * Visual seat grid showing real-time seat availability (**Available**, **Reserved**, and **Occupied**).
  * One-click check-in, session checkout, and reservation conversion directly from the seat map.
  * Live analytics powered by Windows Forms Charts (top-requested seats and peak usage hours).
* **📅 Advance Bookings & Overlap Protection**
  * Schedule advance reservations by member, seat number, date, start time, and duration.
  * Interval-based conflict detection prevents double-booking overlapping time slots.
  * Background timer automatically cancels expired `PENDING` bookings.
* **👥 Member Management & Digital Wallets**
  * Member registration with input validation (11-digit national ID uniqueness check, phone prefix formatting, and transactional subscription setup).
  * Dedicated member profiles with wallet top-ups, automatic session fee deduction, and cumulative loyalty points (1 point per 5 hours of study).
* **🔔 Subscription Lifecycle & WhatsApp Reminders**
  * Automated daily check for active subscriptions expiring within 2 days.
  * One-click WhatsApp deep-link reminders and instant wallet-based subscription renewals.
* **📊 Financial Reports & System Administration**
  * Date-range reporting for revenue, total visits, and consumed study hours.
  * Configurable hourly rates, monthly subscription fees, maximum session hours (with visual overdue alerts), seat capacity, one-click SQLite backups, and PBKDF2-HMAC-SHA256 password authentication.

---

## 🏗️ Architecture & Project Structure

```text
StudyZoneApp/
├── Program.cs                  # Application entry point, startup initialization, and trial check
├── DatabaseManager.cs          # Centralized SQLite connection factory, schema creation & migrations
├── PasswordHasher.cs           # Salted PBKDF2-HMAC-SHA256 password hashing & verification
├── RoyalAlert.cs               # Custom themed modal alerts and confirmation dialogs
├── LoginForm.cs                # Authentication UI with automatic legacy password hash upgrade
├── MainForm.cs                 # Main shell: dashboard, interactive seat map, bookings & member cards
├── AddBookingForm.cs           # Advance seat reservation dialog
├── addMemberForm.cs            # New member registration with transactional subscription creation
├── MemberProfileForm.cs        # Member details, wallet recharge, loyalty points & visit ledger
├── QuickMemberSelectForm.cs    # Fast member lookup modal for seat check-ins
├── ReportsForm.cs              # Date-filtered financial and session duration analytics
├── SettingsForm.cs             # Pricing, capacity, database backup & overdue session controls
├── StudyZoneApp.csproj         # .NET 7.0 Windows Forms project configuration
├── .gitignore                  # Excludes build outputs, local SQLite databases, and runtime files
└── docs/
    └── screenshots/            # Application UI screenshots
```

---

## 🚀 Getting Started

### Prerequisites
* **Windows 10 / 11**
* **[.NET 7.0 SDK](https://dotnet.microsoft.com/download/dotnet/7.0)** (or newer SDK with Windows Desktop targeting pack)

### Installation & Running Locally

1. **Clone the repository:**
   ```bash
   git clone https://github.com/alanmouawad/StudyZoneApp.git
   cd StudyZoneApp
   ```

2. **Restore dependencies and build:**
   ```bash
   dotnet restore
   dotnet build -c Release
   ```

3. **Run the application:**
   ```bash
   dotnet run
   ```

---

## 🗄️ Database & Configuration

* **Automatic Setup:** On first launch, `DatabaseManager.Initialize()` automatically creates the SQLite database at:
  ```text
  %USERPROFILE%\Documents\StudyZoneManager\studyzone.db
  ```
* **Core Tables:** `members`, `visits`, `subscriptions`, `bookings`, `settings`, `users`, and `assets`.
* **Authentication & Environment Variables:**
  * When initializing an empty database, a default `admin` account is seeded using a salted PBKDF2 hash.
  * You can customize initial setup via optional environment variables:
    * `STUDYZONE_ADMIN_PASSWORD` — Sets the initial password for the seeded `admin` user.
    * `STUDYZONE_TRIAL_KEY` — Optional entropy string for local trial metadata encryption.

---

## 📸 Screenshots

> Add screenshots of your application to `docs/screenshots/` and link them below:

| Dashboard & Seat Map | Member Profile & Wallet |
| :---: | :---: |
| ![Dashboard](docs/screenshots/dashboard.png) | ![Member Profile](docs/screenshots/member-profile.png) |

| Bookings Manager | Financial Reports |
| :---: | :---: |
| ![Bookings](docs/screenshots/bookings.png) | ![Reports](docs/screenshots/reports.png) |

---

## 🛣️ Roadmap

* [ ] Add in-app user management and password change screen.
* [ ] Add export to Excel/PDF for financial and attendance reports.
* [ ] Add unit test suite for booking conflict detection and billing calculations.

---

## 📄 License

This project is open-source and available under the [MIT License](LICENSE).