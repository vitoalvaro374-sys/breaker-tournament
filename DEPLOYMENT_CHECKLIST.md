# 🚀 Railway Deployment - Quick Start Checkliste

## ✅ Was ich bereits vorbereitet habe:
- [x] `.gitignore` erstellt
- [x] `railway.json` Konfiguration
- [x] `nixpacks.toml` Build-Konfiguration  
- [x] `appsettings.Production.json` für Production-Umgebung
- [x] `riot.txt` im wwwroot/ Ordner
- [x] Vollständige Anleitung in `RAILWAY_DEPLOYMENT.md`

---

## 📋 Deine nächsten Schritte:

### 1️⃣ Git Repository erstellen (5 Minuten)
```powershell
cd C:\Users\Wittk\Desktop\webseite
git init
git add .
git commit -m "Initial commit"
```

Dann auf GitHub:
- Gehe zu https://github.com/new
- Repository Name: `breaker-tournament`
- Erstelle das Repo
- Kopiere die Remote-URL

```powershell
git remote add origin https://github.com/DEIN-USERNAME/breaker-tournament.git
git push -u origin main
```

### 2️⃣ Railway Account (2 Minuten)
- https://railway.app/
- "Login with GitHub"

### 3️⃣ Projekt deployen (3 Minuten)
- "New Project" → "Deploy from GitHub repo"
- Wähle `breaker-tournament`
- Warte auf automatischen Build (~2-3 Min)

### 4️⃣ Umgebungsvariablen setzen (1 Minute)
Variables Tab:
```
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://0.0.0.0:$PORT
RiotApi__ApiKey=RGAPI-36ae6b67-5948-4513-bef2-67582ff7936e
```

### 5️⃣ Volume für Datenbank (1 Minute)
Settings → Volumes → New Volume:
- Mount Path: `/app/data`

### 6️⃣ Domain generieren (30 Sekunden)
Settings → Domains → "Generate Domain"

---

## 🎉 Fertig!

Deine Website ist jetzt online unter:
`https://breaker-tournament-production.up.railway.app`

## 🔐 Riot Production Key beantragen

1. Deine riot.txt ist verfügbar unter: `https://DEINE-URL/riot.txt`
2. Gehe zu: https://developer.riotgames.com/
3. App URL: Deine Railway URL
4. Klicke "Verify URL"
5. Beantrage Production Key

---

## 📝 Befehle für Updates

Neue Änderungen deployen:
```powershell
git add .
git commit -m "Update XYZ"
git push
```

Railway deployed automatisch! ✨

---

## 💰 Kosten

- **Kostenlos:** $5 Gratis-Guthaben/Monat
- **Ausreichend für:** 1000-5000 Besucher/Monat
- **Skaliert automatisch** bei mehr Traffic

---

## ⚠️ Wichtig

1. **Riot API Key:** Nach 24h abgelaufen → Production Key beantragen!
2. **Datenbank:** Volume ist wichtig, sonst werden Daten gelöscht!
3. **HTTPS:** Automatisch aktiviert (Railway managed)

---

## 📚 Detaillierte Anleitung

Siehe: `RAILWAY_DEPLOYMENT.md` für vollständige Schritt-für-Schritt Anleitung!
