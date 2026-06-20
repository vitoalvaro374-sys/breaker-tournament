using BreakerTournament.Models;
using BreakerTournament.ViewModels;
using BreakerTournament.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Encodings.Web;

namespace BreakerTournament.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailService _emailService;
    private readonly IRecaptchaService _recaptchaService;
    private readonly RecaptchaOptions _recaptchaOptions;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailService emailService,
        IRecaptchaService recaptchaService,
        IOptions<RecaptchaOptions> recaptchaOptions,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _recaptchaService = recaptchaService;
        _recaptchaOptions = recaptchaOptions.Value;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Register()
    {
        // Wenn bereits eingeloggt, zur Startseite
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        // reCAPTCHA ViewBag setzen
        ViewBag.RecaptchaEnabled = _recaptchaService.IsEnabled;
        ViewBag.RecaptchaSiteKey = _recaptchaOptions.SiteKey;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // reCAPTCHA validieren
        if (_recaptchaService.IsEnabled)
        {
            if (string.IsNullOrWhiteSpace(model.RecaptchaToken))
            {
                ModelState.AddModelError(string.Empty, "Bot-Verifizierung fehlgeschlagen. Bitte versuchen Sie es erneut.");
                return View(model);
            }

            var isValidRecaptcha = await _recaptchaService.ValidateTokenAsync(model.RecaptchaToken);
            if (!isValidRecaptcha)
            {
                ModelState.AddModelError(string.Empty, "Bot-Verifizierung fehlgeschlagen. Bitte versuchen Sie es erneut.");
                _logger.LogWarning("Registrierung fehlgeschlagen: reCAPTCHA-Validierung für {Email} nicht bestanden.", model.Email);
                return View(model);
            }
        }

        // Benutzer erstellen
        var user = new ApplicationUser
        {
            UserName = model.UserName,
            Email = model.Email,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            _logger.LogInformation("Neuer Benutzer '{UserName}' wurde erstellt.", user.UserName);

            // E-Mail-Bestätigungs-Token generieren
            var emailConfirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(emailConfirmationToken));

            // Bestätigungs-Link erstellen
            var confirmationLink = Url.Action(
                "ConfirmEmail",
                "Account",
                new { userId = user.Id, token = encodedToken },
                protocol: Request.Scheme);

            // E-Mail senden
            if (_emailService.IsEnabled && !string.IsNullOrWhiteSpace(confirmationLink))
            {
                var emailMessage = new EmailMessage
                {
                    To = user.Email,
                    Subject = "Breaker Tournament - E-Mail bestätigen",
                    HtmlBody = $@"
                        <h2>Willkommen beim Breaker Tournament!</h2>
                        <p>Hallo {user.UserName},</p>
                        <p>vielen Dank für deine Registrierung! Bitte bestätige deine E-Mail-Adresse, indem du auf den folgenden Link klickst:</p>
                        <p><a href='{HtmlEncoder.Default.Encode(confirmationLink)}'>E-Mail bestätigen</a></p>
                        <p>Falls du dich nicht registriert hast, kannst du diese E-Mail ignorieren.</p>
                        <p>Viel Erfolg im Turnier!<br>Dein Breaker Tournament Team</p>
                    ",
                    TextBody = $"Willkommen beim Breaker Tournament! Bitte bestätige deine E-Mail: {confirmationLink}"
                };

                var emailSent = await _emailService.SendEmailAsync(emailMessage);
                
                if (emailSent)
                {
                    _logger.LogInformation("Bestätigungs-E-Mail an {Email} gesendet.", user.Email);
                }
                else
                {
                    _logger.LogWarning("Bestätigungs-E-Mail an {Email} konnte nicht gesendet werden.", user.Email);
                }
            }

            TempData["Success"] = "Registrierung erfolgreich! Bitte überprüfe deine E-Mails und bestätige deine E-Mail-Adresse.";
            return RedirectToAction("RegisterSuccess");
        }

        // Fehler anzeigen
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, TranslateIdentityError(error.Code));
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult RegisterSuccess()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string userId, string token)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
        {
            return View(new ConfirmEmailViewModel
            {
                Success = false,
                Message = "Ungültiger Bestätigungslink."
            });
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return View(new ConfirmEmailViewModel
            {
                Success = false,
                Message = "Benutzer nicht gefunden."
            });
        }

        // Token dekodieren
        var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));

        var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

        if (result.Succeeded)
        {
            _logger.LogInformation("E-Mail-Adresse für Benutzer '{UserName}' wurde bestätigt.", user.UserName);

            return View(new ConfirmEmailViewModel
            {
                Success = true,
                Message = "Deine E-Mail-Adresse wurde erfolgreich bestätigt! Du kannst dich jetzt anmelden.",
                Email = user.Email
            });
        }

        var errorMessages = string.Join(", ", result.Errors.Select(e => e.Description));
        _logger.LogWarning("E-Mail-Bestätigung für Benutzer '{UserName}' fehlgeschlagen: {Errors}", user.UserName, errorMessages);

        return View(new ConfirmEmailViewModel
        {
            Success = false,
            Message = "E-Mail-Bestätigung fehlgeschlagen. Der Link ist möglicherweise abgelaufen."
        });
    }

    private string TranslateIdentityError(string code)
    {
        return code switch
        {
            "DuplicateUserName" => "Dieser Benutzername ist bereits vergeben.",
            "DuplicateEmail" => "Diese E-Mail-Adresse wird bereits verwendet.",
            "InvalidEmail" => "Ungültige E-Mail-Adresse.",
            "InvalidUserName" => "Ungültiger Benutzername.",
            "PasswordTooShort" => "Das Passwort muss mindestens 8 Zeichen lang sein.",
            "PasswordRequiresNonAlphanumeric" => "Das Passwort muss mindestens ein Sonderzeichen enthalten.",
            "PasswordRequiresDigit" => "Das Passwort muss mindestens eine Ziffer enthalten.",
            "PasswordRequiresUpper" => "Das Passwort muss mindestens einen Großbuchstaben enthalten.",
            "PasswordRequiresLower" => "Das Passwort muss mindestens einen Kleinbuchstaben enthalten.",
            _ => "Ein Fehler ist aufgetreten. Bitte versuche es erneut."
        };
    }
}
