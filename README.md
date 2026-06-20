# Breaker Tournament 🏆

Eine vollständige ASP.NET Core 10 MVC Webseite für die Organisation von League of Legends Turnieren. Die Anwendung bietet Team-Registrierung, automatische Turnierbaum-Generierung, Match-Verwaltung und einen umfassenden Admin-Bereich.

---

## 📋 Inhaltsverzeichnis

- [Projektbeschreibung](#-projektbeschreibung)
- [Verwendete Technologien](#-verwendete-technologien)
- [Voraussetzungen](#-voraussetzungen)
- [Installation und Start](#-installation-und-start)
- [Datenbank](#-datenbank)
- [Administrator-Einrichtung](#-administrator-einrichtung)
- [User Secrets](#-user-secrets)
- [Projektstruktur](#-projektstruktur)
- [Sicherheitsfeatures](#-sicherheitsfeatures)
- [Bekannte Einschränkungen](#-bekannte-einschränkungen)
- [Mögliche Erweiterungen](#-mögliche-erweiterungen)

---

## 🎮 Projektbeschreibung

**Breaker Tournament** ist eine moderne Turnier-Management-Plattform speziell für League of Legends, entwickelt mit ASP.NET Core 10. Die Anwendung ermöglicht:

### Öffentlicher Bereich
- ✅ **Startseite** mit Hero-Sektion und Tournament-Countdown
- ✅ **Team-Anmeldung** mit Formular-Validierung und Logo-Upload
- ✅ **Teilnehmer-Übersicht** aller genehmigten Teams
- ✅ **Turnierbaum-Ansicht** mit Live-Ergebnissen
- ✅ **News-Bereich** mit Slug-basierten URLs und Social Sharing
- ✅ **Regeln-Seite** mit 11 detaillierten Abschnitten
- ✅ **Kontaktformular** mit DSGVO-konformer Datenschutz-Checkbox
- ✅ **Impressum & Datenschutz** (DSGVO-konform)

### Admin-Bereich (Rollen-basiert)
- ✅ **Dashboard** mit Statistiken und Schnellzugriff
- ✅ **Team-Verwaltung** (Genehmigen/Ablehnen/Bearbeiten/Löschen)
- ✅ **Turnierbaum-Generierung** (Single Elimination für 4/8/16 Teams)
- ✅ **Match-Verwaltung** mit Ergebnis-Eintragung
- ✅ **News-Verwaltung** mit WYSIWYG-Editor
- ✅ **Kontaktnachrichten-Verwaltung**
- ✅ **Audit-Log** für alle Admin-Aktionen
- ✅ **Rollen-System** (Administrator / Moderator)

---

## 🛠️ Verwendete Technologien

### Backend
- **ASP.NET Core 10.0** - MVC Framework
- **C# 13** - Programmiersprache
- **Entity Framework Core 10.0** - ORM
- **ASP.NET Core Identity 10.0.9** - Authentifizierung & Autorisierung
- **SQLite 10.0** - Datenbank

### Frontend
- **Razor Views** - Server-side Rendering
- **Bootstrap 5.3.0** - UI Framework
- **Custom CSS** - Dark Theme mit Cyan/Violet/Blue Farbschema
- **JavaScript** - Interaktive Komponenten

### Sicherheit
- **Anti-Forgery Tokens** - CSRF-Schutz
- **File Upload Validation** - Magic Bytes, MIME-Type, Größenlimits
- **Password Hashing** - Identity Core (PBKDF2)
- **Cookie Security** - HttpOnly, SecurePolicy Always
- **Role-based Authorization** - Administrator/Moderator

---

## ✅ Voraussetzungen

- **[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)** oder höher
- **Visual Studio 2022** (17.12 oder höher) **ODER** **Visual Studio Code**
- **Git** (optional, für Versionskontrolle)
- **Windows, macOS oder Linux**

---

## 🚀 Installation und Start

### Option 1: Visual Studio 2022

1. **Projekt öffnen**:
   - Datei → Öffnen → Projekt/Projektmappe
   - `BreakerTournament.csproj` auswählen

2. **NuGet-Pakete wiederherstellen**:
   - Visual Studio macht dies automatisch
   - Oder: Rechtsklick auf Projekt → NuGet-Pakete wiederherstellen

3. **User Secrets konfigurieren** (siehe [User Secrets](#-user-secrets))

4. **Projekt starten**:
   - `F5` drücken oder auf "Start" klicken
   - Die Anwendung öffnet sich automatisch im Browser
   - Standardmäßig läuft sie auf `https://localhost:5001`

### Option 2: Visual Studio Code

1. **Projekt öffnen**:
   ```bash
   cd C:\Users\Wittk\Desktop\webseite
   code .
   ```

2. **Pakete wiederherstellen**:
   ```bash
   dotnet restore
   ```

3. **User Secrets konfigurieren**:
   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "InitialAdmin:Email" "admin@breakertournament.com"
   dotnet user-secrets set "InitialAdmin:Password" "IhrSicheresPasswort2026!"
   dotnet user-secrets set "InitialAdmin:FullName" "Tournament Administrator"
   ```

4. **Projekt bauen**:
   ```bash
   dotnet build
   ```

5. **Projekt starten**:
   ```bash
   dotnet run
   ```

6. **Browser öffnen**:
   - Navigieren Sie zu `https://localhost:5001`

### Option 3: Kommandozeile (PowerShell)

1. **Zum Projektordner navigieren**:
   ```powershell
   cd C:\Users\Wittk\Desktop\webseite
   ```

2. **Pakete wiederherstellen**:
   ```powershell
   dotnet restore
   ```

3. **Anwendung starten**:
   ```powershell
   dotnet run
   ```

4. **Im Browser öffnen**:
   - Navigieren Sie zu `https://localhost:5001` oder `http://localhost:5000`

---

## 🗄️ Datenbank

Die Anwendung verwendet **SQLite** als Datenbank. Die Datenbankdatei (`tournament.db`) wird automatisch beim ersten Start erstellt.

### Automatische Datenbank-Erstellung und Seeding

Beim ersten Start führt die Anwendung automatisch aus:

1. **Datenbank-Erstellung**: Erstellt `tournament.db` mit allen Tabellen
2. **Identity-Seeding**: Erstellt Rollen (Administrator, Moderator) und den initialen Admin-User
3. **Daten-Seeding**: Füllt die Datenbank mit Beispieldaten

### Enthaltene Seed-Daten:

- **1 Turnier**: "Breaker Tournament" (Status: Registrierung läuft)
- **10 Teams**: 8 genehmigte, 1 ausstehend, 1 abgelehnt
- **~45 Spieler**: Alle mit realistischen Riot-IDs und Positionen
- **8 Matches**: Viertelfinale, Halbfinale, Finale
- **3 News-Artikel**: Ankündigung, Zusammenfassungen, Previews

### Datenbank zurücksetzen

Wenn Sie mit einer leeren Datenbank starten möchten:

```powershell
# Stoppen Sie die Anwendung
# Löschen Sie die Datenbankdatei
Remove-Item tournament.db
# Starten Sie die Anwendung neu
dotnet run
```

### Entity Framework Migrations

Die Anwendung nutzt `EnsureCreated()` statt Migrations für einfacheres Setup. Für Production sollten Sie auf Migrations umstellen:

```bash
# Migration erstellen
dotnet ef migrations add InitialCreate

# Datenbank aktualisieren
dotnet ef database update
```

---

## 👤 Administrator-Einrichtung

### Automatische Admin-Erstellung

Beim ersten Start wird automatisch ein Administrator-Account erstellt. Die Zugangsdaten stammen aus:

1. **User Secrets** (Production-Empfehlung)
2. **appsettings.Development.json** (Development-Fallback)

### Standard-Zugangsdaten (Development)

In `appsettings.Development.json`:

```json
{
  "InitialAdmin": {
    "Email": "admin@breakertournament.com",
    "Password": "Tournament2026!",
    "FullName": "Tournament Administrator"
  }
}
```

### Admin-Anmeldung

1. Navigieren Sie zu: `https://localhost:5001/Admin/Login`
2. Melden Sie sich mit den konfigurierten Zugangsdaten an
3. Sie werden zum Admin-Dashboard weitergeleitet

### Rollen

- **Administrator**: Vollzugriff (Team-Verwaltung, Turnierbaum-Generierung, News, Matches)
- **Moderator**: Eingeschränkter Zugriff (Team-Verwaltung, News-Bearbeitung)

---

## 🔐 User Secrets

**User Secrets** schützen sensible Daten (Passwörter, API-Keys) vor versehentlichem Commit in Git.

### User Secrets einrichten

#### Visual Studio 2022:

1. Rechtsklick auf Projekt → "Benutzerspezifische Schlüssel verwalten"
2. Fügen Sie folgendes JSON hinzu:

```json
{
  "InitialAdmin": {
    "Email": "admin@ihredomain.com",
    "Password": "IhrSicheresPasswort2026!",
    "FullName": "Ihr Name"
  }
}
```

#### Kommandozeile:

```bash
# User Secrets initialisieren (falls noch nicht geschehen)
dotnet user-secrets init

# Secrets setzen
dotnet user-secrets set "InitialAdmin:Email" "admin@ihredomain.com"
dotnet user-secrets set "InitialAdmin:Password" "IhrSicheresPasswort2026!"
dotnet user-secrets set "InitialAdmin:FullName" "Ihr Name"

# Secrets anzeigen
dotnet user-secrets list
```

### Speicherort

User Secrets werden hier gespeichert:
- **Windows**: `%APPDATA%\Microsoft\UserSecrets\<user_secrets_id>\secrets.json`
- **macOS/Linux**: `~/.microsoft/usersecrets/<user_secrets_id>/secrets.json`

Die `user_secrets_id` finden Sie in `BreakerTournament.csproj`:
```xml
<UserSecretsId>cc613891-02c9-4b64-a435-cbba0f78c9cc</UserSecretsId>
```

---

## 📁 Projektstruktur

```
BreakerTournament/
├── Controllers/                  # MVC Controller
│   ├── HomeController.cs         # Startseite, Kontakt, statische Seiten
│   ├── TeamsController.cs        # Team-Registrierung und -Übersicht
│   ├── NewsController.cs         # News-Artikel (öffentlich)
│   ├── MatchesController.cs      # Match-Übersicht und Turnierbaum
│   └── AdminController.cs        # Admin-Dashboard und Verwaltung
│
├── Models/                       # Datenmodelle
│   ├── Tournament.cs             # Turnier-Entität
│   ├── Team.cs                   # Team-Entität
│   ├── Player.cs                 # Spieler-Entität
│   ├── Match.cs                  # Match-Entität
│   ├── NewsArticle.cs            # News-Artikel
│   ├── ContactMessage.cs         # Kontaktformular-Nachrichten
│   ├── AuditLog.cs               # Audit-Logging
│   └── ApplicationUser.cs        # Identity User (erweitert)
│
├── ViewModels/                   # View-spezifische Modelle
│   ├── TeamRegistrationViewModel.cs
│   ├── TeamListViewModel.cs
│   ├── BracketViewModel.cs
│   ├── LoginViewModel.cs
│   └── ErrorViewModel.cs
│
├── Views/                        # Razor Views
│   ├── Home/                     # Startseite, Kontakt, Impressum, etc.
│   ├── Teams/                    # Team-Registrierung, Team-Liste
│   ├── News/                     # News-Index, News-Details
│   ├── Matches/                  # Match-Übersicht, Turnierbaum
│   ├── Admin/                    # Admin-Views
│   └── Shared/                   # Layout, Error, NotFound, Partials
│
├── Services/                     # Business Logic
│   ├── TeamService.cs            # Team-Verwaltung
│   ├── TournamentBracketService.cs  # Turnierbaum-Generierung
│   ├── AuditService.cs           # Audit-Logging
│   └── DatabaseSeeder.cs         # Datenbank-Seeding
│
├── Data/                         # Datenbank-Kontext
│   ├── ApplicationDbContext.cs   # EF Core DbContext
│   └── IdentitySeeder.cs         # Identity Rollen/Admin Seeding
│
├── wwwroot/                      # Statische Dateien
│   ├── css/                      # Custom CSS
│   ├── js/                       # JavaScript
│   ├── lib/                      # Bootstrap, jQuery
│   └── uploads/                  # Team-Logos
│
├── Tests/                        # Unit Tests (xUnit)
│   ├── TeamRegistrationTests.cs
│   ├── TournamentBracketTests.cs
│   ├── SecurityTests.cs
│   └── FileUploadTests.cs
│
├── appsettings.json              # App-Konfiguration (Production)
├── appsettings.Development.json  # Development-Konfiguration
├── Program.cs                    # Application Entry Point
└── BreakerTournament.csproj      # Projekt-Datei
```

---

## 🛡️ Sicherheitsfeatures

### 1. Authentifizierung & Autorisierung
- ✅ **ASP.NET Core Identity** für Benutzerverwaltung
- ✅ **Rollen-basierte Autorisierung** (Administrator/Moderator)
- ✅ **Password Requirements**: Min. 8 Zeichen, Großbuchstaben, Zahlen, Sonderzeichen
- ✅ **Account Lockout**: 5 Fehlversuche → 15 Min. Sperre

### 2. CSRF-Schutz
- ✅ **Anti-Forgery Tokens** bei allen POST/PUT/DELETE-Aktionen
- ✅ `[ValidateAntiForgeryToken]` Attribute auf Controller-Actions
- ✅ `@Html.AntiForgeryToken()` in allen Formularen

### 3. File Upload Sicherheit
- ✅ **Erlaubte Dateitypen**: .jpg, .jpeg, .png, .gif, .webp
- ✅ **Größenlimit**: 5 MB
- ✅ **MIME-Type Validierung**
- ✅ **Magic Bytes (File Signature) Prüfung**
- ✅ **Doppelte Dateierweiterungen blockiert** (.png.exe)
- ✅ **Path-Traversal Schutz**
- ✅ **Dateinamen-Sanitierung**

### 4. Cookie Sicherheit
- ✅ **HttpOnly**: Schutz vor XSS-Angriffen
- ✅ **SecurePolicy Always**: Nur HTTPS
- ✅ **SlidingExpiration**: Automatische Verlängerung
- ✅ **12 Stunden Ablauf**

### 5. Error Handling
- ✅ **Development**: Developer Exception Page mit Stack Traces
- ✅ **Production**: Generische Fehlermeldungen (keine Details)
- ✅ **404-Handling**: Benutzerfreundliche NotFound-Seite
- ✅ **Custom Error Pages**

### 6. HTTPS
- ✅ **HTTPS Redirection** (HTTP → HTTPS)
- ✅ **HSTS** in Production
- ✅ **Certificate Validation**

### 7. Audit Logging
- ✅ **Alle Admin-Aktionen werden geloggt**
- ✅ **Zeitstempel, Benutzer, Aktion, Details**
- ✅ **IP-Adresse** wird gespeichert

---

## ⚠️ Bekannte Einschränkungen

### 1. SQLite Sicherheitslücke
**Status**: Warnung NU1903  
**Beschreibung**: `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 hat eine bekannte Schwachstelle  
**Empfehlung**: Package auf neuere Version aktualisieren

```bash
dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.9
```

### 2. Unit Tests
**Status**: Implementiert, aber Build-Fehler  
**Grund**: Tests basieren auf angenommenen Service-Methoden, die im Code nicht vorhanden sind  
**Lösung**: Tests müssen an tatsächliche Service-Interfaces angepasst werden

Betroffene Test-Dateien:
- `Tests/TeamRegistrationTests.cs` - 7 Tests
- `Tests/TournamentBracketTests.cs` - 6 Tests
- `Tests/SecurityTests.cs` - 5 Tests
- `Tests/FileUploadTests.cs` - 13 Tests

### 3. Email-Funktionalität
**Status**: Nicht implementiert  
**Beschreibung**: Kontaktformular speichert nur in Datenbank, sendet keine Emails  
**Empfehlung**: SMTP-Service integrieren (z.B. SendGrid, MailKit)

### 4. Turnierbaum-Einschränkungen
**Status**: Nur Single Elimination  
**Beschreibung**: Aktuell nur K.O.-System, keine Gruppenphase oder Double Elimination  
**Empfehlung**: Weitere Turnierformate implementieren

### 5. Platzhalter-Daten
**Wichtig vor Live-Gang**:
- `Views/Home/Imprint.cshtml` - Betreiberdaten mit `[PLATZHALTER]` markiert
- `Views/Home/Privacy.cshtml` - Datenschutz-Verantwortlicher ersetzen
- `appsettings.Development.json` - Admin-Credentials ändern

### 6. Lokalisierung
**Status**: Nur Deutsch  
**Beschreibung**: UI-Texte sind fest auf Deutsch codiert  
**Empfehlung**: Für mehrsprachige Unterstützung Ressourcen-Dateien implementieren

---

## 🚀 Mögliche Erweiterungen

### Kurzfristig (MVP++)
1. **Email-Benachrichtigungen**
   - Team-Registrierung bestätigt
   - Match-Start Erinnerungen
   - Admin-Benachrichtigungen bei neuen Registrierungen

2. **Erweiterte Match-Verwaltung**
   - Live-Ticker Integration
   - Detaillierte Match-Statistiken
   - Bans & Picks Tracking

3. **Team-Profile erweitern**
   - Teamlogo-Upload funktionsfähig machen
   - Team-Beschreibung
   - Social Media Links
   - Team-Statistiken

### Mittelfristig
4. **Benutzer-Accounts für Spieler**
   - Self-Service Team-Registrierung
   - Team-Captain Dashboard
   - Roster-Änderungen durch Captain

5. **Live-Streaming Integration**
   - Twitch/YouTube Embed
   - Stream-Schedule
   - VODs

6. **Erweiterte Turnierformate**
   - Gruppenphase + Playoffs
   - Double Elimination
   - Swiss System
   - Round Robin

7. **Statistiken & Analytics**
   - Spieler-Statistiken (KDA, CS, etc.)
   - Champion-Statistiken
   - Head-to-Head Vergleiche
   - Pick/Ban Raten

### Langfristig
8. **API für externe Tools**
   - REST API für Match-Daten
   - Webhook-Support für Live-Updates
   - JSON Feed für Turnierbaum

9. **Mobile App**
   - iOS/Android App
   - Push-Benachrichtigungen
   - Live-Scores

10. **Multi-Turnier Support**
    - Mehrere parallele Turniere
    - Turnier-Historie
    - Ranglisten-System über mehrere Turniere

11. **Community Features**
    - User-Kommentare bei News/Matches
    - Forum/Discord Integration
    - Voting für MVP
    - Prediction Game

12. **Riot Games API Integration**
    - Automatische Riot-ID Validierung
    - Spieler-Rang Import
    - Match-History Import
    - Champion-Mastery Anzeige

---

## 📝 Lizenz

Dieses Projekt ist für den internen Gebrauch entwickelt. Für kommerzielle Nutzung bitte Lizenzbedingungen klären.

---

## 👥 Support

Bei Fragen oder Problemen:
- Kontaktformular auf der Webseite nutzen
- Email an den Administrator
- Issue-Tracker (falls Git-Repository vorhanden)

---

## 🙏 Credits

- **ASP.NET Core Team** - Framework
- **Bootstrap Team** - UI Framework
- **League of Legends** - Inspiration und Turnier-Kontext

---

**Entwickelt mit ❤️ für die E-Sport Community**
