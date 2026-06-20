# Git Setup & Deployment Script

Write-Host "Breaker Tournament - Git & Railway Setup" -ForegroundColor Cyan
Write-Host ""

# Schritt 1: Git Status pruefen
Write-Host "Schritt 1: Git initialisieren..." -ForegroundColor Yellow
if (Test-Path ".git") {
    Write-Host "Git ist bereits initialisiert" -ForegroundColor Green
} else {
    git init
    Write-Host "Git initialisiert" -ForegroundColor Green
}

# Schritt 2: Alle Dateien hinzufuegen
Write-Host ""
Write-Host "Schritt 2: Dateien zu Git hinzufuegen..." -ForegroundColor Yellow
git add .
Write-Host "Dateien hinzugefuegt" -ForegroundColor Green

# Schritt 3: Commit
Write-Host ""
Write-Host "Schritt 3: Initial Commit erstellen..." -ForegroundColor Yellow
git commit -m "Initial commit - Breaker Tournament Website with Riot API"
Write-Host "Commit erstellt" -ForegroundColor Green

# Schritt 4: GitHub Remote konfigurieren
Write-Host ""
Write-Host "Schritt 4: GitHub Repository verbinden..." -ForegroundColor Yellow
Write-Host ""
Write-Host "WICHTIG: Erstelle zuerst ein Repository auf GitHub!" -ForegroundColor Red
Write-Host "   1. Gehe zu: https://github.com/new" -ForegroundColor White
Write-Host "   2. Repository Name: breaker-tournament" -ForegroundColor White
Write-Host "   3. Erstelle das Repository (Private empfohlen)" -ForegroundColor White
Write-Host ""

$githubUsername = Read-Host "Gib deinen GitHub Username ein"

if ($githubUsername) {
    $remoteUrl = "https://github.com/$githubUsername/breaker-tournament.git"
    
    # Pruefe ob Remote bereits existiert
    $existingRemote = git remote get-url origin 2>$null
    if ($existingRemote) {
        Write-Host "Remote 'origin' existiert bereits: $existingRemote" -ForegroundColor Yellow
        $replace = Read-Host "Moechtest du ihn ersetzen? (j/n)"
        if ($replace -eq "j") {
            git remote remove origin
            git remote add origin $remoteUrl
            Write-Host "Remote aktualisiert" -ForegroundColor Green
        }
    } else {
        git remote add origin $remoteUrl
        Write-Host "Remote hinzugefuegt: $remoteUrl" -ForegroundColor Green
    }
    
    # Schritt 5: Push zu GitHub
    Write-Host ""
    Write-Host "Schritt 5: Code zu GitHub pushen..." -ForegroundColor Yellow
    $doPush = Read-Host "Moechtest du jetzt pushen? (j/n)"
    
    if ($doPush -eq "j") {
        git branch -M main
        git push -u origin main
        Write-Host "Code zu GitHub gepusht!" -ForegroundColor Green
        
        Write-Host ""
        Write-Host "Perfekt! Naechste Schritte:" -ForegroundColor Cyan
        Write-Host "   1. Gehe zu: https://railway.app/" -ForegroundColor White
        Write-Host "   2. Login with GitHub" -ForegroundColor White
        Write-Host "   3. New Project -> Deploy from GitHub repo" -ForegroundColor White
        Write-Host "   4. Waehle: breaker-tournament" -ForegroundColor White
        Write-Host ""
        Write-Host "Siehe DEPLOYMENT_CHECKLIST.md fuer Details!" -ForegroundColor Yellow
    }
} else {
    Write-Host "Abgebrochen - GitHub Username erforderlich" -ForegroundColor Red
}

Write-Host ""
Write-Host "Script beendet!" -ForegroundColor Cyan
