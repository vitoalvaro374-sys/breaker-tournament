using Microsoft.AspNetCore.Identity;
using BreakerTournament.Models;

namespace BreakerTournament.Data;

public class IdentitySeeder
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IdentitySeeder> _logger;

    public IdentitySeeder(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration,
        ILogger<IdentitySeeder> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        // Rollen erstellen
        await CreateRoleAsync("Administrator");
        await CreateRoleAsync("Moderator");

        // Initialen Administrator erstellen
        await CreateInitialAdminAsync();
    }

    private async Task CreateRoleAsync(string roleName)
    {
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            var result = await _roleManager.CreateAsync(new IdentityRole(roleName));
            if (result.Succeeded)
            {
                _logger.LogInformation("Rolle '{RoleName}' wurde erstellt.", roleName);
            }
            else
            {
                _logger.LogError("Fehler beim Erstellen der Rolle '{RoleName}': {Errors}",
                    roleName, string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private async Task CreateInitialAdminAsync()
    {
        var adminEmail = _configuration["InitialAdmin:Email"];
        var adminPassword = _configuration["InitialAdmin:Password"];
        var adminFullName = _configuration["InitialAdmin:FullName"] ?? "System Administrator";

        if (string.IsNullOrEmpty(adminEmail) || string.IsNullOrEmpty(adminPassword))
        {
            _logger.LogWarning("InitialAdmin:Email oder InitialAdmin:Password nicht in der Konfiguration gefunden. " +
                "Initialer Admin wird nicht erstellt. Bitte User Secrets konfigurieren.");
            return;
        }

        var existingAdmin = await _userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin == null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = adminFullName,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(admin, "Administrator");
                _logger.LogInformation("Initialer Administrator '{Email}' wurde erstellt.", adminEmail);
            }
            else
            {
                _logger.LogError("Fehler beim Erstellen des initialen Administrators: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            // Admin existiert bereits - stelle sicher, dass er die Administrator-Rolle hat
            var isAdmin = await _userManager.IsInRoleAsync(existingAdmin, "Administrator");
            if (!isAdmin)
            {
                await _userManager.AddToRoleAsync(existingAdmin, "Administrator");
                _logger.LogInformation("Administrator-Rolle wurde dem existierenden Benutzer '{Email}' zugewiesen.", adminEmail);
            }
            
            // E-Mail bestätigen, falls noch nicht geschehen
            if (!existingAdmin.EmailConfirmed)
            {
                existingAdmin.EmailConfirmed = true;
                await _userManager.UpdateAsync(existingAdmin);
                _logger.LogInformation("E-Mail-Bestätigung für '{Email}' wurde aktiviert.", adminEmail);
            }
            
            // Passwort auf das konfigurierte Passwort setzen
            var token = await _userManager.GeneratePasswordResetTokenAsync(existingAdmin);
            var passwordResult = await _userManager.ResetPasswordAsync(existingAdmin, token, adminPassword);
            if (passwordResult.Succeeded)
            {
                _logger.LogInformation("Passwort für initialen Administrator '{Email}' wurde aktualisiert.", adminEmail);
            }
            else
            {
                _logger.LogWarning("Passwort für initialen Administrator '{Email}' konnte nicht aktualisiert werden.", adminEmail);
            }
            
            if (!isAdmin)
            {
                _logger.LogInformation("Initialer Administrator '{Email}' wurde konfiguriert.", adminEmail);
            }
        }
    }
}
