# Datenbank-Dokumentation - Breaker Tournament

## Übersicht

Die Breaker Tournament Webseite verwendet **SQLite** als Datenbank mit **Entity Framework Core 10** als ORM.

## Datenbank-Struktur

### Tabellen

#### 1. Tournaments
Speichert Turnier-Informationen.

| Spalte | Typ | Beschreibung |
|--------|-----|--------------|
| Id | INTEGER (PK) | Primärschlüssel |
| Name | TEXT | Turniername |
| Description | TEXT | Beschreibung |
| StartDate | TEXT (DateTime) | Startdatum |
| EndDate | TEXT (DateTime) | Enddatum |
| MaxTeams | INTEGER | Maximale Teamanzahl |
| RegistrationOpen | INTEGER (bool) | Anmeldung offen |
| Status | INTEGER (enum) | Status (Upcoming, Registration, InProgress, Completed) |
| CreatedAt | TEXT (DateTime) | Erstellungsdatum |

#### 2. Teams
Speichert Team-Informationen und Anmeldungen.

| Spalte | Typ | Beschreibung |
|--------|-----|--------------|
| Id | INTEGER (PK) | Primärschlüssel |
| TeamName | TEXT | Teamname |
| Tag | TEXT | Team-Kürzel (max. 10 Zeichen) |
| Description | TEXT | Team-Beschreibung |
| LogoPath | TEXT | Pfad zum Logo |
| CaptainName | TEXT | Name des Captains |
| CaptainEmail | TEXT | E-Mail des Captains |
| DiscordName | TEXT | Discord-Name |
| CreatedAt | TEXT (DateTime) | Registrierungsdatum |
| Status | INTEGER (enum) | Status (Pending, Approved, Rejected) |

**Index:** `IX_Teams_Status`

#### 3. Players
Speichert Spieler-Informationen.

| Spalte | Typ | Beschreibung |
|--------|-----|--------------|
| Id | INTEGER (PK) | Primärschlüssel |
| DisplayName | TEXT | Anzeigename |
| RiotId | TEXT | Riot-ID |
| Position | INTEGER (enum) | Position (Top, Jungle, Mid, ADC, Support) |
| IsSubstitute | INTEGER (bool) | Ist Ersatzspieler |
| TeamId | INTEGER (FK) | Fremdschlüssel zu Teams |

**Index:** `IX_Players_TeamId`

**Beziehung:** 
- Many-to-One mit Teams (CASCADE DELETE)

#### 4. Matches
Speichert Match-Informationen.

| Spalte | Typ | Beschreibung |
|--------|-----|--------------|
| Id | INTEGER (PK) | Primärschlüssel |
| TournamentId | INTEGER (FK) | Fremdschlüssel zu Tournaments |
| Round | TEXT | Runde (z.B. "Viertelfinale") |
| Team1Id | INTEGER (FK) | Fremdschlüssel zu Teams |
| Team2Id | INTEGER (FK) | Fremdschlüssel zu Teams |
| ScheduledTime | TEXT (DateTime) | Geplante Startzeit |
| BestOf | INTEGER | Best-of Format |
| Team1Score | INTEGER | Punktzahl Team 1 |
| Team2Score | INTEGER | Punktzahl Team 2 |
| WinnerTeamId | INTEGER | ID des Gewinners |
| Status | INTEGER (enum) | Status (Scheduled, InProgress, Completed, Cancelled) |
| StreamLink | TEXT | Link zum Stream |
| CreatedAt | TEXT (DateTime) | Erstellungsdatum |

**Indizes:** 
- `IX_Matches_Team1Id`
- `IX_Matches_Team2Id`
- `IX_Matches_TournamentId`
- `IX_Matches_Status`

**Beziehungen:**
- Many-to-One mit Tournament (CASCADE DELETE)
- Many-to-One mit Team1 (RESTRICT DELETE)
- Many-to-One mit Team2 (RESTRICT DELETE)

#### 5. NewsArticles
Speichert News-Artikel.

| Spalte | Typ | Beschreibung |
|--------|-----|--------------|
| Id | INTEGER (PK) | Primärschlüssel |
| Title | TEXT | Titel |
| Content | TEXT | Inhalt |
| ImagePath | TEXT | Pfad zum Bild |
| PublishedAt | TEXT (DateTime) | Veröffentlichungsdatum |
| IsPublished | INTEGER (bool) | Ist veröffentlicht |
| Author | TEXT | Autor |

**Index:** `IX_NewsArticles_PublishedAt`

#### 6. ContactMessages
Speichert Kontaktnachrichten.

| Spalte | Typ | Beschreibung |
|--------|-----|--------------|
| Id | INTEGER (PK) | Primärschlüssel |
| Name | TEXT | Name des Absenders |
| Email | TEXT | E-Mail des Absenders |
| Subject | TEXT | Betreff |
| Message | TEXT | Nachricht |
| SentAt | TEXT (DateTime) | Sendedatum |
| IsRead | INTEGER (bool) | Ist gelesen |

## Entity-Beziehungen

```
Tournament (1) ──────< (N) Match
Team (1) ──────< (N) Player
Team (1) ──────< (N) Match (als Team1)
Team (1) ──────< (N) Match (als Team2)
```

## Seed-Daten

Die Datenbank wird beim ersten Start automatisch mit folgenden Beispieldaten gefüllt:

### Turnier
- **1 Turnier:** "Breaker Tournament"
  - Status: Registration
  - 16 Teams maximal
  - Anmeldung offen

### Teams
- **8 genehmigte Teams:**
  1. Phoenix Rising (PHX)
  2. Cyber Dragons (CDR)
  3. Shadow Wolves (SHW)
  4. Neon Knights (NNK)
  5. Quantum Reapers (QRP)
  6. Thunder Strikers (TSK)
  7. Void Legends (VDL)
  8. Crystal Guardians (CGD)

- **2 zusätzliche Teams mit anderen Status:**
  9. Bronze Warriors (Pending)
  10. Toxic Trolls (Rejected)

### Spieler
- **Jedes genehmigte Team hat:**
  - 5 Hauptspieler (Top, Jungle, Mid, ADC, Support)
  - 0-1 Ersatzspieler

- **Gesamt:** ~45 Spieler

### Matches
- **4 abgeschlossene Viertelfinale:**
  - Phoenix Rising vs. Cyber Dragons (2:1)
  - Shadow Wolves vs. Neon Knights (2:0)
  - Quantum Reapers vs. Thunder Strikers (1:2)
  - Void Legends vs. Crystal Guardians (2:1)

- **2 geplante Halbfinale:**
  - Phoenix Rising vs. Shadow Wolves
  - Thunder Strikers vs. Void Legends

- **1 geplantes Finale:**
  - TBD vs. TBD

- **1 abgeschlossenes Gruppenspiel:**
  - Cyber Dragons vs. Neon Knights (0:1)

### News
- **3 deutsche News-Artikel:**
  1. "Breaker Tournament startet - Jetzt anmelden!"
  2. "Viertelfinale abgeschlossen - Das waren die Highlights!"
  3. "Halbfinale Preview - Wer kommt ins Finale?"

## Datenbank-Konfiguration

### Connection String
```json
"ConnectionStrings": {
  "DefaultConnection": "Data Source=tournament.db"
}
```

### DbContext Registration (Program.cs)
```csharp
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
```

### Database Initialization
Die Datenbank wird automatisch beim Start erstellt:
```csharp
context.Database.EnsureCreated();
```

### Seeding
Der `DatabaseSeeder` Service wird beim Start ausgeführt:
```csharp
var seeder = services.GetRequiredService<DatabaseSeeder>();
await seeder.SeedAsync();
```

## Datenbank zurücksetzen

Um die Datenbank neu zu erstellen:

```powershell
# Datenbank-Dateien löschen
Remove-Item tournament.db, tournament.db-shm, tournament.db-wal

# Anwendung neu starten (erstellt DB automatisch)
dotnet run
```

## Migration (optional)

Falls Sie EF Core Migrations verwenden möchten:

```powershell
# Tools installieren
dotnet tool install --global dotnet-ef

# Migration erstellen
dotnet ef migrations add InitialCreate

# Datenbank aktualisieren
dotnet ef database update
```

## Best Practices

1. **Backup:** Sichern Sie die `tournament.db` regelmäßig
2. **Indizes:** Nutzen Sie die vorhandenen Indizes für Performance
3. **Cascading:** Beachten Sie die DELETE-Verhalten bei Beziehungen
4. **Validierung:** Nutzen Sie die Model-Validierungen im Code
5. **Transactions:** Der Seeder verwendet Transaktionen für Datenkonsistenz

## Bekannte Einschränkungen

- SQLite speichert DateTime als TEXT (ISO 8601 Format)
- Boolean-Werte werden als INTEGER (0/1) gespeichert
- Enum-Werte werden als INTEGER gespeichert
- Keine echten Foreign Key Constraints per Default (aber durch EF Core erzwungen)

## Troubleshooting

**Problem:** Datenbank ist locked
**Lösung:** Schließen Sie alle Verbindungen und löschen Sie `.db-shm` und `.db-wal` Dateien

**Problem:** Seed-Daten werden nicht eingefügt
**Lösung:** Löschen Sie die Datenbank und starten Sie die Anwendung neu

**Problem:** Foreign Key Constraint Fehler
**Lösung:** Prüfen Sie die Reihenfolge beim Löschen/Einfügen von Daten
