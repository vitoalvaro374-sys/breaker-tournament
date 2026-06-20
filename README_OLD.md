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
   ```

3. **Anwendung starten**:
   ```powershell
   dotnet run
   ```

4. **Im Browser öffnen**:
   - Öffne: `https://localhost:5001` oder `http://localhost:5000`

### Admin-Zugang

Die Admin-Anmeldung erfolgt über: `https://localhost:5001/Admin/Login`

**Standard-Zugangsdaten** (in `appsettings.json` änderbar):
- **Benutzername**: `admin`
- **Passwort**: `tournament2026`

## Datenbank

Die SQLite-Datenbank (`tournament.db`) wird automatisch beim ersten Start erstellt und mit umfangreichen Beispieldaten gefüllt:

### Automatischer Seed enthält:
- **1 Turnier:** "Breaker Tournament"
  - Status: Registration (Anmeldung läuft)
  - Platz für 16 Teams
  
- **10 Teams:**
  - 8 genehmigte Teams (Phoenix Rising, Cyber Dragons, Shadow Wolves, Neon Knights, Quantum Reapers, Thunder Strikers, Void Legends, Crystal Guardians)
  - 1 Team mit Status "Ausstehend" (Bronze Warriors)
  - 1 abgelehntes Team (Toxic Trolls)

- **~45 Spieler:**
  - Jedes genehmigte Team hat 5 Hauptspieler + optional 1 Ersatzspieler
  - Alle Positionen besetzt (Top, Jungle, Mid, ADC, Support)
  - Fiktive Namen und Riot-IDs

- **8 Matches:**
  - 4 abgeschlossene Viertelfinale mit realistischen Ergebnissen
  - 2 geplante Halbfinale
  - 1 geplantes Finale (TBD)
  - 1 abgeschlossenes Gruppenspiel

- **3 deutsche News-Artikel:**
  - Turnierankündigung
  - Viertelfinale-Zusammenfassung
  - Halbfinale-Preview

Siehe [DATABASE.md](DATABASE.md) für detaillierte Datenbank-Dokumentation.

## Projektstruktur

```
BreakerTournament/
├── Controllers/           # MVC Controller
│   ├── HomeController.cs
│   ├── TeamsController.cs
│   ├── NewsController.cs
│   ├── MatchesController.cs
│   └── AdminController.cs
├── Models/               # Datenmodelle
│   ├── Tournament.cs
│   ├── Team.cs
│   ├── Player.cs
│   ├── Match.cs
│   ├── NewsArticle.cs
│   └── ContactMessage.cs
├── Data/                 # Datenbankkontext
│   └── ApplicationDbContext.cs
├── Services/             # Business Logic
│   ├── ITeamService.cs
│   └── TeamService.cs
├── Views/                # Razor Views
│   ├── Shared/
│   ├── Home/
│   ├── Teams/
│   ├── News/
│   ├── Matches/
│   └── Admin/
└── wwwroot/              # Statische Dateien
    └── css/
        └── site.css      # Custom E-Sport Design
```

## Design-Farben

- **Primary Cyan**: `#00d9ff`
- **Primary Violet**: `#9d4edd`
- **Primary Blue**: `#4361ee`
- **Dark Background**: `#0a0e27`

## Datenmodelle

### Team
- Teamname, Kürzel, Beschreibung
- Captain-Informationen (Name, E-Mail, Discord)
- Anmeldestatus (Pending, Approved, Rejected)
- Liste von Spielern

### Player
- Anzeigename, Riot-ID
- Position (Top, Jungle, Mid, ADC, Support)
- Ersatzspieler-Status

### Match
- Runde, Teams, Startzeit
- Best-of-Format
- Punktestand, Gewinner
- Status (Scheduled, InProgress, Completed, Cancelled)
- Stream-Link

### Tournament
- Name, Beschreibung
- Start-/Enddatum
- Maximale Teamanzahl
- Anmeldestatus
- Turnierstatus

## Entwicklung

### Neue Features hinzufügen

1. Model in `Models/` erstellen
2. DbSet in `ApplicationDbContext.cs` hinzufügen
3. Controller in `Controllers/` erstellen
4. Views in `Views/` erstellen

### Datenbank zurücksetzen

Lösche einfach die Datei `tournament.db` - sie wird beim nächsten Start neu erstellt.

## Deployment

Für Produktion:

1. **Publish-Build erstellen**:
   ```powershell
   dotnet publish -c Release
   ```

2. **Admin-Passwort ändern** in `appsettings.json`

3. **Connection String anpassen** falls nötig

## Lizenz

Dieses Projekt ist ein Community-Turnier und steht in keiner Verbindung zu Riot Games.
League of Legends und alle zugehörigen Marken sind Eigentum von Riot Games, Inc.

## Support

Bei Fragen oder Problemen, nutze das Kontaktformular auf der Webseite.
