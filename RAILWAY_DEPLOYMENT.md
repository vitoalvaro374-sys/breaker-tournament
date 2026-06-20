# 🚀 Railway.app Deployment Anleitung

## Voraussetzungen
- GitHub Account
- Railway Account (kostenlos)
- Git installiert

---

## Schritt 1: GitHub Repository erstellen

### 1.1 Git initialisieren (falls noch nicht geschehen)
```powershell
cd C:\Users\Wittk\Desktop\webseite
git init
git add .
git commit -m "Initial commit - Breaker Tournament Website"
```

### 1.2 GitHub Repository erstellen
1. Gehe zu: https://github.com/new
2. Repository Name: `breaker-tournament`
3. Beschreibung: `League of Legends Tournament Website`
4. Visibility: **Private** (empfohlen) oder Public
5. Klicke **"Create repository"**

### 1.3 Code zu GitHub pushen
```powershell
git remote add origin https://github.com/DEIN-USERNAME/breaker-tournament.git
git branch -M main
git push -u origin main
```

**WICHTIG:** Ersetze `DEIN-USERNAME` mit deinem GitHub Benutzernamen!

---

## Schritt 2: Railway Account erstellen

1. Gehe zu: https://railway.app/
2. Klicke auf **"Login"** (oben rechts)
3. Wähle **"Login with GitHub"**
4. Autorisiere Railway, auf deine GitHub Repositories zuzugreifen

---

## Schritt 3: Neues Projekt auf Railway erstellen

1. Klicke auf **"New Project"**
2. Wähle **"Deploy from GitHub repo"**
3. Wähle dein Repository: `breaker-tournament`
4. Railway erkennt automatisch, dass es ein .NET Projekt ist

---

## Schritt 4: Umgebungsvariablen konfigurieren

Nach dem Deployment:

1. Klicke auf dein Projekt
2. Gehe zu **"Variables"** Tab
3. Füge folgende Variablen hinzu:

```
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://0.0.0.0:$PORT
RiotApi__ApiKey=DEIN-RIOT-API-KEY-HIER
```

**Wichtig:** 
- Ersetze `DEIN-RIOT-API-KEY-HIER` mit deinem aktuellen Riot API Key
- Railway setzt automatisch `$PORT` (normalerweise 3000 oder 8080)

---

## Schritt 5: Domain konfigurieren

### Option A: Railway Subdomain (kostenlos, sofort verfügbar)

1. Gehe zu **"Settings"** Tab
2. Unter **"Domains"** → klicke **"Generate Domain"**
3. Du bekommst eine URL wie: `breaker-tournament-production.up.railway.app`
4. Deine Website ist jetzt online! 🎉

### Option B: Eigene Domain (optional)

1. Kaufe eine Domain (z.B. bei IONOS, Namecheap)
2. Gehe zu Railway → **"Settings"** → **"Domains"**
3. Klicke **"Custom Domain"**
4. Gib deine Domain ein (z.B. `breakertournament.de`)
5. Kopiere die DNS-Einstellungen (CNAME Record)
6. Gehe zu deinem Domain-Anbieter:
   - Erstelle einen CNAME Record
   - Name: `@` oder `www`
   - Ziel: Die von Railway angegebene Adresse
7. Warte 5-60 Minuten (DNS-Propagation)

---

## Schritt 6: Datenbank persistieren (wichtig!)

Railway löscht Dateien bei jedem Deployment. Für SQLite müssen wir ein Volume erstellen:

1. Gehe zu deinem Projekt auf Railway
2. Klicke auf **"Settings"**
3. Scrolle zu **"Volumes"**
4. Klicke **"+ New Volume"**
5. Mount Path: `/app/data`
6. Speichern

Das stellt sicher, dass deine `tournament.db` persistent bleibt!

---

## Schritt 7: riot.txt für Production Key

1. Deine `riot.txt` ist bereits im `wwwroot/` Ordner
2. Sie ist jetzt verfügbar unter: `https://deine-railway-url.up.railway.app/riot.txt`
3. Gehe zu: https://developer.riotgames.com/
4. App URL: `https://deine-railway-url.up.railway.app`
5. Klicke **"Verify URL"**
6. Beantrage einen **Production Key**

---

## Schritt 8: Production Key in Railway aktualisieren

Nach Erhalt des Production Keys:

1. Railway Dashboard → **"Variables"**
2. Ändere `RiotApi__ApiKey` auf deinen neuen Production Key
3. Speichern → Railway startet automatisch neu

---

## Wichtige Befehle

### Neue Änderungen deployen:
```powershell
git add .
git commit -m "Beschreibung der Änderungen"
git push
```
Railway deployed automatisch bei jedem Push!

### Logs anzeigen:
- Railway Dashboard → Klicke auf dein Projekt → **"Deployments"** → Aktuellstes Deployment → **"View Logs"**

---

## Kosten

**Railway Free Tier:**
- ✅ $5 Gratis-Guthaben pro Monat
- ✅ Ausreichend für kleine Websites
- ✅ Keine Kreditkarte erforderlich

**Wenn Traffic steigt:**
- ~$5-20/Monat je nach Nutzung
- Pay-as-you-go Modell

---

## Troubleshooting

### Website lädt nicht:
1. Prüfe Logs in Railway
2. Stelle sicher, dass `ASPNETCORE_URLS=http://0.0.0.0:$PORT` gesetzt ist
3. Prüfe, ob Port richtig konfiguriert ist

### Datenbank zurücksetzen:
1. Railway Dashboard → **"Volumes"** → Lösche das Volume
2. Erstelle neues Volume mit `/app/data`
3. Redeploy

### Riot API funktioniert nicht:
1. Prüfe `RiotApi__ApiKey` in Variables
2. Prüfe ob Key expired ist (Development Keys = 24h)
3. Logs checken für API-Fehler

---

## Nächste Schritte

✅ Website ist live!
✅ HTTPS automatisch aktiviert
✅ Automatische Deployments bei Git Push
✅ Riot API Integration funktioniert
✅ Bereit für Production Key

**Optional:**
- Eigene Domain registrieren
- Google Analytics einbinden
- SEO optimieren
- Backups einrichten

---

## Support

**Railway Dokumentation:** https://docs.railway.app/
**Discord Community:** https://discord.gg/railway

Bei Fragen → einfach melden! 🚀
