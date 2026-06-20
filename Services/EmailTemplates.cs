using BreakerTournament.Models;

namespace BreakerTournament.Services;

/// <summary>
/// Statische Klasse für E-Mail-Vorlagen.
/// </summary>
public static class EmailTemplates
{
    private const string BaseHtmlTemplate = @"
<!DOCTYPE html>
<html lang=""de"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <style>
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            line-height: 1.6;
            color: #333;
            max-width: 600px;
            margin: 0 auto;
            padding: 20px;
            background-color: #f4f4f4;
        }}
        .container {{
            background-color: #ffffff;
            border-radius: 8px;
            padding: 30px;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
        }}
        .header {{
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 20px;
            border-radius: 8px 8px 0 0;
            margin: -30px -30px 30px -30px;
            text-align: center;
        }}
        .header h1 {{
            margin: 0;
            font-size: 24px;
        }}
        .content {{
            margin: 20px 0;
        }}
        .info-box {{
            background-color: #f8f9fa;
            border-left: 4px solid #667eea;
            padding: 15px;
            margin: 20px 0;
            border-radius: 4px;
        }}
        .info-box strong {{
            display: block;
            margin-bottom: 5px;
            color: #667eea;
        }}
        .button {{
            display: inline-block;
            padding: 12px 30px;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            text-decoration: none;
            border-radius: 5px;
            margin: 20px 0;
            font-weight: bold;
        }}
        .footer {{
            margin-top: 30px;
            padding-top: 20px;
            border-top: 1px solid #ddd;
            font-size: 12px;
            color: #666;
            text-align: center;
        }}
        @media only screen and (max-width: 600px) {{
            body {{
                padding: 10px;
            }}
            .container {{
                padding: 20px;
            }}
            .header {{
                margin: -20px -20px 20px -20px;
            }}
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>⚡ Breaker Tournament</h1>
        </div>
        <div class=""content"">
            {CONTENT}
        </div>
        <div class=""footer"">
            <p>Diese E-Mail wurde automatisch generiert. Bitte nicht direkt darauf antworten.</p>
            <p>&copy; 2026 Breaker Tournament. Alle Rechte vorbehalten.</p>
        </div>
    </div>
</body>
</html>";

    #region Team-Verwaltung

    /// <summary>
    /// E-Mail: Team wurde bestätigt.
    /// </summary>
    public static EmailMessage TeamApproved(string recipientEmail, string recipientName, string teamName)
    {
        var subject = "🎉 Team bestätigt - Breaker Tournament";
        
        var htmlContent = $@"
            <h2>Herzlichen Glückwunsch, {recipientName}!</h2>
            <p>Euer Team <strong>{teamName}</strong> wurde für das Breaker Tournament zugelassen.</p>
            <div class=""info-box"">
                <strong>Nächste Schritte:</strong>
                <p>Ihr erhaltet weitere Informationen, sobald die Matches angesetzt werden.</p>
            </div>
            <p>Viel Erfolg im Turnier!</p>";

        var textContent = $@"
Herzlichen Glückwunsch, {recipientName}!

Euer Team ""{teamName}"" wurde für das Breaker Tournament zugelassen.

Nächste Schritte:
Ihr erhaltet weitere Informationen, sobald die Matches angesetzt werden.

Viel Erfolg im Turnier!

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    /// <summary>
    /// E-Mail: Team wurde abgelehnt.
    /// </summary>
    public static EmailMessage TeamRejected(string recipientEmail, string recipientName, string teamName, string reason)
    {
        var subject = "Team-Bewerbung - Breaker Tournament";
        
        var htmlContent = $@"
            <h2>Team-Bewerbung</h2>
            <p>Hallo {recipientName},</p>
            <p>Leider können wir euer Team <strong>{teamName}</strong> diesmal nicht für das Breaker Tournament zulassen.</p>
            <div class=""info-box"">
                <strong>Grund:</strong>
                <p>{reason}</p>
            </div>
            <p>Wir hoffen, euch beim nächsten Turnier dabei zu haben!</p>";

        var textContent = $@"
Team-Bewerbung

Hallo {recipientName},

Leider können wir euer Team ""{teamName}"" diesmal nicht für das Breaker Tournament zulassen.

Grund:
{reason}

Wir hoffen, euch beim nächsten Turnier dabei zu haben!

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    #endregion

    #region Match-Verwaltung

    /// <summary>
    /// E-Mail: Match wurde angesetzt.
    /// </summary>
    public static EmailMessage MatchScheduled(
        string recipientEmail, 
        string recipientName, 
        string teamName,
        string opponentName,
        string round,
        DateTime matchTime,
        string? tournamentName = null)
    {
        var subject = $"🎮 Match angesetzt: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Match angesetzt</h2>
            <p>Hallo {recipientName},</p>
            <p>Euer Match wurde angesetzt!</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Turnier:</strong> {tournamentName ?? "Breaker Tournament"}</p>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Euer Team:</strong> {teamName}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Datum & Uhrzeit:</strong> {matchTime:dd.MM.yyyy HH:mm} Uhr</p>
            </div>
            <p>Ihr erhaltet rechtzeitig vor dem Match weitere Informationen zum Check-in.</p>
            <p>Viel Erfolg!</p>";

        var textContent = $@"
Match angesetzt

Hallo {recipientName},

Euer Match wurde angesetzt!

Match-Details:
Turnier: {tournamentName ?? "Breaker Tournament"}
Runde: {round}
Euer Team: {teamName}
Gegner: {opponentName}
Datum & Uhrzeit: {matchTime:dd.MM.yyyy HH:mm} Uhr

Ihr erhaltet rechtzeitig vor dem Match weitere Informationen zum Check-in.

Viel Erfolg!

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    /// <summary>
    /// E-Mail: Matchzeit wurde geändert.
    /// </summary>
    public static EmailMessage MatchTimeChanged(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        DateTime oldTime,
        DateTime newTime)
    {
        var subject = $"⏰ Matchzeit geändert: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Matchzeit geändert</h2>
            <p>Hallo {recipientName},</p>
            <p>Die Zeit für euer Match wurde geändert!</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Euer Team:</strong> {teamName}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Alte Zeit:</strong> <s>{oldTime:dd.MM.yyyy HH:mm} Uhr</s></p>
                <p><strong>Neue Zeit:</strong> {newTime:dd.MM.yyyy HH:mm} Uhr</p>
            </div>
            <p>Bitte stellt sicher, dass euer Team zur neuen Zeit verfügbar ist.</p>";

        var textContent = $@"
Matchzeit geändert

Hallo {recipientName},

Die Zeit für euer Match wurde geändert!

Match-Details:
Runde: {round}
Euer Team: {teamName}
Gegner: {opponentName}
Alte Zeit: {oldTime:dd.MM.yyyy HH:mm} Uhr
Neue Zeit: {newTime:dd.MM.yyyy HH:mm} Uhr

Bitte stellt sicher, dass euer Team zur neuen Zeit verfügbar ist.

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    #endregion

    #region Check-in

    /// <summary>
    /// E-Mail: Check-in-Link für Match.
    /// </summary>
    public static EmailMessage CheckInLink(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        DateTime matchTime,
        string checkInUrl,
        DateTime checkInWindowStart,
        DateTime checkInWindowEnd)
    {
        var subject = $"🔗 Check-in Link: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Check-in für euer Match</h2>
            <p>Hallo {recipientName},</p>
            <p>Euer Match steht an! Bitte checkt euer Team rechtzeitig ein.</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Euer Team:</strong> {teamName}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Match-Zeit:</strong> {matchTime:dd.MM.yyyy HH:mm} Uhr</p>
                <p><strong>Check-in-Fenster:</strong> {checkInWindowStart:HH:mm} - {checkInWindowEnd:HH:mm} Uhr</p>
            </div>
            <p style=""text-align: center;"">
                <a href=""{checkInUrl}"" class=""button"">Jetzt einchecken</a>
            </p>
            <p><strong>Wichtig:</strong> Dieser Link ist nur für euer Team gültig. Teilt ihn nicht mit anderen!</p>
            <p style=""font-size: 12px; color: #666;"">Link: {checkInUrl}</p>";

        var textContent = $@"
Check-in für euer Match

Hallo {recipientName},

Euer Match steht an! Bitte checkt euer Team rechtzeitig ein.

Match-Details:
Runde: {round}
Euer Team: {teamName}
Gegner: {opponentName}
Match-Zeit: {matchTime:dd.MM.yyyy HH:mm} Uhr
Check-in-Fenster: {checkInWindowStart:HH:mm} - {checkInWindowEnd:HH:mm} Uhr

Check-in-Link:
{checkInUrl}

Wichtig: Dieser Link ist nur für euer Team gültig. Teilt ihn nicht mit anderen!

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    /// <summary>
    /// E-Mail: Check-in-Fenster öffnet bald.
    /// </summary>
    public static EmailMessage CheckInOpeningSoon(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        DateTime matchTime,
        DateTime checkInWindowStart)
    {
        var subject = $"⏰ Check-in öffnet bald: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Check-in öffnet in Kürze</h2>
            <p>Hallo {recipientName},</p>
            <p>Das Check-in-Fenster für euer Match öffnet in Kürze!</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Euer Team:</strong> {teamName}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Match-Zeit:</strong> {matchTime:dd.MM.yyyy HH:mm} Uhr</p>
                <p><strong>Check-in ab:</strong> {checkInWindowStart:dd.MM.yyyy HH:mm} Uhr</p>
            </div>
            <p>Haltet euch bereit! Ihr erhaltet den Check-in-Link per separater E-Mail.</p>";

        var textContent = $@"
Check-in öffnet in Kürze

Hallo {recipientName},

Das Check-in-Fenster für euer Match öffnet in Kürze!

Match-Details:
Runde: {round}
Euer Team: {teamName}
Gegner: {opponentName}
Match-Zeit: {matchTime:dd.MM.yyyy HH:mm} Uhr
Check-in ab: {checkInWindowStart:dd.MM.yyyy HH:mm} Uhr

Haltet euch bereit! Ihr erhaltet den Check-in-Link per separater E-Mail.

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    /// <summary>
    /// E-Mail: Check-in erfolgreich.
    /// </summary>
    public static EmailMessage CheckInSuccessful(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        DateTime matchTime)
    {
        var subject = $"✅ Check-in erfolgreich: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Check-in erfolgreich!</h2>
            <p>Hallo {recipientName},</p>
            <p>Euer Team <strong>{teamName}</strong> wurde erfolgreich eingecheckt.</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Match-Zeit:</strong> {matchTime:dd.MM.yyyy HH:mm} Uhr</p>
            </div>
            <p>Sobald beide Teams bereit sind, erhaltet ihr weitere Informationen.</p>
            <p>Viel Erfolg!</p>";

        var textContent = $@"
Check-in erfolgreich!

Hallo {recipientName},

Euer Team ""{teamName}"" wurde erfolgreich eingecheckt.

Match-Details:
Runde: {round}
Gegner: {opponentName}
Match-Zeit: {matchTime:dd.MM.yyyy HH:mm} Uhr

Sobald beide Teams bereit sind, erhaltet ihr weitere Informationen.

Viel Erfolg!

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    /// <summary>
    /// E-Mail: Warnung - Check-in noch nicht durchgeführt.
    /// </summary>
    public static EmailMessage CheckInReminder(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        DateTime matchTime,
        DateTime checkInWindowEnd)
    {
        var subject = $"⚠️ Check-in erforderlich: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Check-in noch ausstehend!</h2>
            <p>Hallo {recipientName},</p>
            <p><strong>Wichtig:</strong> Euer Team <strong>{teamName}</strong> ist noch nicht eingecheckt!</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Match-Zeit:</strong> {matchTime:dd.MM.yyyy HH:mm} Uhr</p>
                <p><strong>Check-in bis:</strong> {checkInWindowEnd:dd.MM.yyyy HH:mm} Uhr</p>
            </div>
            <p><strong style=""color: #dc3545;"">Checkt euch schnellstmöglich ein, um nicht disqualifiziert zu werden!</strong></p>";

        var textContent = $@"
Check-in noch ausstehend!

Hallo {recipientName},

WICHTIG: Euer Team ""{teamName}"" ist noch nicht eingecheckt!

Match-Details:
Runde: {round}
Gegner: {opponentName}
Match-Zeit: {matchTime:dd.MM.yyyy HH:mm} Uhr
Check-in bis: {checkInWindowEnd:dd.MM.yyyy HH:mm} Uhr

Checkt euch schnellstmöglich ein, um nicht disqualifiziert zu werden!

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    /// <summary>
    /// E-Mail: Beide Teams sind bereit.
    /// </summary>
    public static EmailMessage BothTeamsReady(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        DateTime matchTime)
    {
        var subject = $"🎮 Match kann starten: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Beide Teams sind bereit!</h2>
            <p>Hallo {recipientName},</p>
            <p>Beide Teams haben sich eingecheckt. Das Match kann beginnen!</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Euer Team:</strong> {teamName}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Match-Zeit:</strong> {matchTime:dd.MM.yyyy HH:mm} Uhr</p>
            </div>
            <p>Viel Erfolg und Fair Play!</p>";

        var textContent = $@"
Beide Teams sind bereit!

Hallo {recipientName},

Beide Teams haben sich eingecheckt. Das Match kann beginnen!

Match-Details:
Runde: {round}
Euer Team: {teamName}
Gegner: {opponentName}
Match-Zeit: {matchTime:dd.MM.yyyy HH:mm} Uhr

Viel Erfolg und Fair Play!

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    #endregion

    #region Match-Status

    /// <summary>
    /// E-Mail: Match wurde verschoben.
    /// </summary>
    public static EmailMessage MatchPostponed(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        DateTime originalTime,
        string reason)
    {
        var subject = $"📅 Match verschoben: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Match verschoben</h2>
            <p>Hallo {recipientName},</p>
            <p>Euer Match wurde verschoben.</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Euer Team:</strong> {teamName}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Ursprüngliche Zeit:</strong> {originalTime:dd.MM.yyyy HH:mm} Uhr</p>
                <p><strong>Grund:</strong> {reason}</p>
            </div>
            <p>Ihr erhaltet eine separate E-Mail, sobald ein neuer Termin feststeht.</p>";

        var textContent = $@"
Match verschoben

Hallo {recipientName},

Euer Match wurde verschoben.

Match-Details:
Runde: {round}
Euer Team: {teamName}
Gegner: {opponentName}
Ursprüngliche Zeit: {originalTime:dd.MM.yyyy HH:mm} Uhr
Grund: {reason}

Ihr erhaltet eine separate E-Mail, sobald ein neuer Termin feststeht.

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    /// <summary>
    /// E-Mail: Match wurde abgesagt.
    /// </summary>
    public static EmailMessage MatchCancelled(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        string reason)
    {
        var subject = $"❌ Match abgesagt: {teamName} vs {opponentName}";
        
        var htmlContent = $@"
            <h2>Match abgesagt</h2>
            <p>Hallo {recipientName},</p>
            <p>Euer Match wurde abgesagt.</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>Euer Team:</strong> {teamName}</p>
                <p><strong>Gegner:</strong> {opponentName}</p>
                <p><strong>Grund:</strong> {reason}</p>
            </div>
            <p>Bei Fragen wendet euch bitte an die Turnierleitung.</p>";

        var textContent = $@"
Match abgesagt

Hallo {recipientName},

Euer Match wurde abgesagt.

Match-Details:
Runde: {round}
Euer Team: {teamName}
Gegner: {opponentName}
Grund: {reason}

Bei Fragen wendet euch bitte an die Turnierleitung.

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    /// <summary>
    /// E-Mail: Match-Ergebnis wurde veröffentlicht.
    /// </summary>
    public static EmailMessage ResultPublished(
        string recipientEmail,
        string recipientName,
        string teamName,
        string opponentName,
        string round,
        int teamScore,
        int opponentScore,
        bool isWinner)
    {
        var subject = isWinner 
            ? $"🏆 Sieg! {teamName} vs {opponentName}" 
            : $"Match beendet: {teamName} vs {opponentName}";
        
        var resultIcon = isWinner ? "🏆" : "📊";
        var resultText = isWinner ? "Herzlichen Glückwunsch zum Sieg!" : "Euer Match ist beendet.";
        
        var htmlContent = $@"
            <h2>{resultIcon} Match-Ergebnis</h2>
            <p>Hallo {recipientName},</p>
            <p>{resultText}</p>
            <div class=""info-box"">
                <strong>Match-Details:</strong>
                <p><strong>Runde:</strong> {round}</p>
                <p><strong>{teamName}:</strong> {teamScore}</p>
                <p><strong>{opponentName}:</strong> {opponentScore}</p>
            </div>
            {(isWinner ? "<p>Viel Erfolg in der nächsten Runde!</p>" : "<p>Vielen Dank für eure Teilnahme!</p>")}";

        var textContent = $@"
{resultIcon} Match-Ergebnis

Hallo {recipientName},

{resultText}

Match-Details:
Runde: {round}
{teamName}: {teamScore}
{opponentName}: {opponentScore}

{(isWinner ? "Viel Erfolg in der nächsten Runde!" : "Vielen Dank für eure Teilnahme!")}

---
Breaker Tournament
Diese E-Mail wurde automatisch generiert.";

        return new EmailMessage
        {
            To = recipientEmail,
            ToName = recipientName,
            Subject = subject,
            HtmlBody = BaseHtmlTemplate.Replace("{CONTENT}", htmlContent),
            TextBody = textContent
        };
    }

    #endregion
}
