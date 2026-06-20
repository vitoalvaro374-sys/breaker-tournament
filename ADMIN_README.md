# Breaker Tournament - Admin-Bereich mit ASP.NET Core Identity

## 🔐 Sicherheitssystem

Das Breaker Tournament verfügt über ein vollständiges ASP.NET Core Identity-basiertes Authentifizierungs- und Autorisierungssystem mit rollenbasierter Zugriffskontrolle.

## 👥 Rollen und Berechtigungen

### Administrator
**Vollständiger Zugriff auf alle Verwaltungsfunktionen:**
- ✅ Turnierbaum erzeugen oder zurücksetzen
- ✅ Benutzerrollen verwalten
- ✅ Turniereinstellungen ändern
- ✅ Alle Moderator-Funktionen

### Moderator
**Verwaltung von Inhalten und Teams:**
- ✅ Teamanmeldungen prüfen
- ✅ Teams bestätigen oder ablehnen
- ✅ Spiele bearbeiten
- ✅ Ergebnisse eintragen
- ✅ News verwalten
- ✅ Kontaktanfragen ansehen

## 🔑 Initialer Administrator

**E-Mail:** `admin@breakertournament.com`  
**Passwort:** `Tournament2026!`

> ⚠️ **WICHTIG:** Ändern Sie das Passwort nach dem ersten Login!

## 🛡️ Sicherheitsfeatures

### Authentifizierung
- ASP.NET Core Identity mit Entity Framework Core
- Passwort-Anforderungen:
  - Mindestens 8 Zeichen
  - Großbuchstaben, Kleinbuchstaben, Zahlen und Sonderzeichen erforderlich
- Automatische Account-Sperrung nach 5 fehlgeschlagenen Login-Versuchen (15 Minuten)
- Sichere Cookie-basierte Sessions (12 Stunden, Sliding Expiration)

### Autorisierung
- Rollenbasierte Zugriffskontrolle mit `[Authorize(Roles = "...")]`
- Alle Admin-Controller sind geschützt
- POST-Aktionen mit Anti-Forgery-Tokens abgesichert
- Keine Admin-Links für nicht autorisierte Benutzer

### Audit-Logging
Alle kritischen Aktionen werden protokolliert:
- Team-Genehmigungen/-Ablehnungen/-Löschungen
- Turnierbaum-Generierung und -Zurücksetzung
- Turniereinstellungen-Änderungen
- Login/Logout-Aktivitäten

**Protokollierte Informationen:**
- Benutzer-ID und Name
- Aktion und betroffene Entität
- Zeitstempel (UTC)
- IP-Adresse
- Details zur Aktion

## 📊 Admin-Dashboard

Das Dashboard zeigt auf einen Blick:
- Anzahl angemeldeter Teams
- Anzahl bestätigter Teams
- Ausstehende Anmeldungen
- Anzahl aller Spiele
- Beendete Spiele
- Ungelesene Kontaktanfragen

**Schnellzugriff auf:**
- Teams verwalten
- Matches verwalten
- Turnierbaum generieren (nur Administrator)
- News verwalten
- Kontaktanfragen
- Turniereinstellungen (nur Administrator)

## 🔧 Konfiguration

### Development-Umgebung
Admin-Credentials sind in `appsettings.Development.json` definiert:
```json
{
  "InitialAdmin": {
    "Email": "admin@breakertournament.com",
    "Password": "Tournament2026!",
    "FullName": "Tournament Administrator"
  }
}
```

### Production-Umgebung
Für Production sollten User Secrets oder Umgebungsvariablen verwendet werden:

```bash
dotnet user-secrets set "InitialAdmin:Email" "your-admin@email.com"
dotnet user-secrets set "InitialAdmin:Password" "YourSecurePassword123!"
dotnet user-secrets set "InitialAdmin:FullName" "Your Name"
```

## 📋 Verwaltungsseiten

### Öffentlich zugänglich (mit Login):
- `/Admin` - Dashboard
- `/Admin/Teams` - Teamverwaltung
- `/Admin/Matches` - Match-Verwaltung
- `/Admin/News` - News-Verwaltung
- `/Admin/Messages` - Kontaktanfragen

### Nur für Administratoren:
- `/Admin/GenerateBracket` - Turnierbaum-Generierung
- `/Admin/TournamentSettings` - Turniereinstellungen
- `/Admin/DeleteAllMatches` - Alle Matches löschen

## 🚀 Anwendung starten

### Development-Modus (mit Admin-User-Seeding):
```bash
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run
```

### Production-Modus:
```bash
dotnet run
```

Die Anwendung ist dann verfügbar unter: **http://localhost:5000**

## 🔍 Audit-Log einsehen

Alle Audit-Einträge werden in der Datenbank in der Tabelle `AuditLogs` gespeichert. Sie können diese über Entity Framework Core abfragen:

```csharp
var recentAudits = await _context.AuditLogs
    .OrderByDescending(a => a.Timestamp)
    .Take(50)
    .ToListAsync();
```

## 📝 Neue Benutzer erstellen

Um neue Administratoren oder Moderatoren zu erstellen, verwenden Sie den UserManager:

```csharp
var user = new ApplicationUser
{
    UserName = "moderator@breakertournament.com",
    Email = "moderator@breakertournament.com",
    EmailConfirmed = true,
    FullName = "Moderator Name"
};

await _userManager.CreateAsync(user, "SecurePassword123!");
await _userManager.AddToRoleAsync(user, "Moderator");
```

## 🛠️ Technische Details

- **Framework:** ASP.NET Core 10.0
- **ORM:** Entity Framework Core 10.0
- **Datenbank:** SQLite (tournament.db)
- **Identity:** Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.9
- **Architektur:** MVC mit Service Layer Pattern

## ⚠️ Wichtige Hinweise

1. **Passwort-Sicherheit:** Das initiale Admin-Passwort sollte nach dem ersten Login geändert werden.
2. **Production-Deployment:** Verwenden Sie User Secrets oder sichere Umgebungsvariablen für Credentials.
3. **Datenbank-Migration:** Bei Schema-Änderungen muss die Datenbank neu erstellt werden (`EnsureCreated()` wird verwendet).
4. **HTTPS:** In Production sollte HTTPS erzwungen werden (bereits konfiguriert).
5. **Audit-Logs:** Regelmäßig prüfen und alte Einträge archivieren.

## 📖 Weitere Dokumentation

- [ASP.NET Core Identity](https://docs.microsoft.com/en-us/aspnet/core/security/authentication/identity)
- [Entity Framework Core](https://docs.microsoft.com/en-us/ef/core/)
- [Rollbasierte Autorisierung](https://docs.microsoft.com/en-us/aspnet/core/security/authorization/roles)
