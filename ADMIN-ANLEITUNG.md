# Breaker Tournament - Admin-Verwaltung

## 🔐 Admin-Zugang

### Initialer Administrator

Beim ersten Start der Anwendung wird automatisch ein Administrator-Account erstellt:

- **Benutzername**: `admin`
- **Passwort**: `tournament2026` (konfigurierbar in `appsettings.json`)

Diese Anmeldedaten können in der `appsettings.json` unter `AdminCredentials` geändert werden.

### Login

Admin-Login ist verfügbar unter: **`/Admin/Login`**

In der Navigation erscheint automatisch ein "Admin"-Link, wenn du als Administrator oder Moderator eingeloggt bist.

---

## 👥 Benutzer-Rollen

Das System kennt zwei Admin-Rollen:

1. **Administrator** 
   - Volle Rechte für alle Admin-Funktionen
   - Kann Turnier-Einstellungen ändern
   - Kann Teams verwalten und genehmigen
   - Kann News erstellen und veröffentlichen
   - Kann Matches verwalten

2. **Moderator**
   - Eingeschränkte Rechte
   - Kann Teams einsehen
   - Kann News einsehen
   - Kann NICHT Turnier-Einstellungen ändern

---

## 🛠️ Anderen Benutzern Admin-Rechte geben

### Methode 1: Über die Datenbank (empfohlen für Entwicklung)

1. **Benutzer muss sich zuerst registrieren** unter `/Account/Register`
2. **E-Mail muss bestätigt sein** (Check-in E-Mail-Postfach)
3. **SQLite-Datenbank öffnen** (`tournament.db`):
   ```bash
   # Mit DB Browser for SQLite oder:
   sqlite3 tournament.db
   ```

4. **Benutzer-ID finden**:
   ```sql
   SELECT Id, UserName, Email FROM AspNetUsers WHERE Email = 'user@example.com';
   ```

5. **Rollen-ID finden**:
   ```sql
   SELECT Id, Name FROM AspNetRoles WHERE Name = 'Administrator';
   -- oder
   SELECT Id, Name FROM AspNetRoles WHERE Name = 'Moderator';
   ```

6. **Rolle zuweisen**:
   ```sql
   INSERT INTO AspNetUserRoles (UserId, RoleId) 
   VALUES ('[USER-ID]', '[ROLE-ID]');
   ```

   **Beispiel**:
   ```sql
   INSERT INTO AspNetUserRoles (UserId, RoleId) 
   VALUES ('abc123-def456-...', 'xyz789-uvw012-...');
   ```

### Methode 2: Über Code (für zukünftige Implementierung)

Aktuell gibt es noch keine UI für User-Management. Du kannst aber einen einfachen Admin-Controller-Endpunkt hinzufügen:

```csharp
[Authorize(Roles = "Administrator")]
[HttpPost]
public async Task<IActionResult> AssignRole(string userId, string roleName)
{
    var user = await _userManager.FindByIdAsync(userId);
    if (user == null) return NotFound();
    
    var result = await _userManager.AddToRoleAsync(user, roleName);
    if (result.Succeeded)
    {
        TempData["Success"] = $"Rolle '{roleName}' erfolgreich zugewiesen.";
    }
    
    return RedirectToAction("Index");
}
```

---

## 📋 Verfügbare Admin-Features

### 1. **Dashboard** (`/Admin`)
- Übersicht über Teams, Matches, News
- Schnellzugriff auf wichtige Funktionen

### 2. **Turnier-Einstellungen** (`/Admin/TournamentSettings`) 
⚠️ **Nur für Administratoren**
- Turnier-Name, Beschreibung, Daten
- Max. Teams, Check-in-Zeit
- Preispool
- Turnier-Format (Single Elimination, etc.)
- Turnier-Phasen verwalten
- Discord/E-Mail-Benachrichtigungen

### 3. **Team-Verwaltung** (`/Admin/Teams`)
- Teams anzeigen und filtern
- Team-Status ändern:
  - ✅ Genehmigen (Approved)
  - ⏳ In Prüfung (Pending)
  - ❌ Ablehnen (Rejected)
- Team-Details einsehen
- Teams können gelöscht werden

### 4. **News-Verwaltung** (`/Admin/News`)
- News-Artikel erstellen
- Artikel veröffentlichen/verstecken
- Artikel bearbeiten
- Artikel löschen
- Rich-Text-Editor für Formatierung

### 5. **Match-Verwaltung**
- Matches einsehen
- Match-Status ändern
- Ergebnisse eintragen
- Check-in verwalten

### 6. **Audit-Log** (`/Admin/AuditLogs`)
- Alle Admin-Aktionen werden geloggt
- Wer hat was wann geändert
- Wichtig für Nachvollziehbarkeit

---

## 🔒 Berechtigungen

### Zugriffskontrolle im Code

```csharp
// Nur für Administratoren
[Authorize(Roles = "Administrator")]
public IActionResult TournamentSettings() { ... }

// Für Administratoren UND Moderatoren
[Authorize(Roles = "Administrator,Moderator")]
public IActionResult Teams() { ... }
```

### In Razor Views

```csharp
@if (User.IsInRole("Administrator"))
{
    <button>Nur Admins sehen das</button>
}

@if (User.IsInRole("Administrator") || User.IsInRole("Moderator"))
{
    <a href="/Admin">Admin-Bereich</a>
}
```

---

## 📧 E-Mail-Verifizierung (NEU!)

### Aktivierung

E-Mail-Verifizierung ist jetzt **aktiviert** (`RequireConfirmedEmail = true` in `Program.cs`).

**Benutzer können sich nur anmelden, wenn ihre E-Mail bestätigt wurde!**

### E-Mail-Service konfigurieren

In `appsettings.json`:

```json
"Email": {
  "Enabled": true,
  "Host": "smtp.gmail.com",
  "Port": 587,
  "UseSsl": true,
  "Username": "deine-email@gmail.com",
  "Password": "dein-app-passwort",
  "FromAddress": "noreply@breaker-tournament.de",
  "FromName": "Breaker Tournament"
}
```

Für Gmail: [App-Passwort erstellen](https://support.google.com/accounts/answer/185833)

### Manuell E-Mail bestätigen (Development)

Falls E-Mail-Versand nicht konfiguriert ist:

```sql
UPDATE AspNetUsers 
SET EmailConfirmed = 1 
WHERE Email = 'user@example.com';
```

---

## 🤖 reCAPTCHA Bot-Schutz

### Setup

1. **Google reCAPTCHA v3 Keys generieren**:
   - Gehe zu: https://www.google.com/recaptcha/admin/create
   - Wähle "reCAPTCHA v3"
   - Domain: `localhost` (Development) oder `deine-domain.de`

2. **Keys in `appsettings.json` eintragen**:
   ```json
   "Recaptcha": {
     "Enabled": true,
     "SiteKey": "DEIN_SITE_KEY",
     "SecretKey": "DEIN_SECRET_KEY",
     "MinimumScore": 0.5
   }
   ```

3. **Fertig!** - Registrierung ist jetzt Bot-geschützt

**Score-Erklärung**: 
- 1.0 = Sehr wahrscheinlich echter Benutzer
- 0.5 = Standard-Schwellenwert
- 0.0 = Sehr wahrscheinlich Bot

---

## 🚀 Schnellstart

1. **Anwendung starten**:
   ```bash
   cd c:\Users\Wittk\Desktop\webseite
   dotnet run
   ```

2. **Als Admin anmelden**:
   - Gehe zu: http://localhost:5000/Admin/Login
   - User: `admin`
   - Password: `tournament2026`

3. **Anderen User registrieren**:
   - Gehe zu: http://localhost:5000/Account/Register
   - Registriere neuen User
   - Bestätige E-Mail (oder manuell in DB: `EmailConfirmed = 1`)

4. **Admin-Rechte vergeben**:
   - Siehe "Methode 1: Über die Datenbank" oben

---

## 🔍 Troubleshooting

### Problem: "Benutzer muss E-Mail bestätigen"

**Lösung**: E-Mail-Service aktivieren ODER manuell in DB bestätigen:
```sql
UPDATE AspNetUsers SET EmailConfirmed = 1 WHERE Email = 'user@example.com';
```

### Problem: "reCAPTCHA fehlgeschlagen"

**Lösung**: 
- Prüfe Keys in `appsettings.json`
- Oder deaktiviere temporär: `"Enabled": false`

### Problem: "Kein Admin-Link in Navigation"

**Lösung**: 
- Sicherstellen, dass User in Rolle "Administrator" oder "Moderator" ist
- Cache leeren und neu einloggen

---

## 📞 Support

Bei Fragen:
- Discord: https://discord.gg/59GMyaAekB
- E-Mail: kontakt@breaker-tournament.de

---

**Viel Erfolg mit deinem Turnier! 🏆**
