using Microsoft.Extensions.Options;
using System.Text.Json;

namespace BreakerTournament.Services;

public class RecaptchaOptions
{
    public const string SectionName = "Recaptcha";
    
    public bool Enabled { get; set; }
    public string SecretKey { get; set; } = string.Empty;
    public string SiteKey { get; set; } = string.Empty;
    public double MinimumScore { get; set; } = 0.5;
}

public class RecaptchaService : IRecaptchaService
{
    private readonly HttpClient _httpClient;
    private readonly RecaptchaOptions _options;
    private readonly ILogger<RecaptchaService> _logger;

    public bool IsEnabled => _options.Enabled;

    public RecaptchaService(
        HttpClient httpClient,
        IOptions<RecaptchaOptions> options,
        ILogger<RecaptchaService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<bool> ValidateTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
        {
            _logger.LogWarning("reCAPTCHA ist deaktiviert. Token-Validierung übersprungen.");
            return true;
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning("reCAPTCHA Token ist leer oder null.");
            return false;
        }

        try
        {
            var response = await _httpClient.PostAsync(
                "https://www.google.com/recaptcha/api/siteverify",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["secret"] = _options.SecretKey,
                    ["response"] = token
                }),
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var jsonString = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<RecaptchaResponse>(jsonString);

            if (result == null)
            {
                _logger.LogError("Fehler beim Deserialisieren der reCAPTCHA-Antwort.");
                return false;
            }

            if (!result.Success)
            {
                _logger.LogWarning("reCAPTCHA-Validierung fehlgeschlagen. Fehler: {Errors}", 
                    string.Join(", ", result.ErrorCodes ?? Array.Empty<string>()));
                return false;
            }

            if (result.Score < _options.MinimumScore)
            {
                _logger.LogWarning("reCAPTCHA Score ({Score}) ist unter dem Minimum ({MinScore}).", 
                    result.Score, _options.MinimumScore);
                return false;
            }

            _logger.LogInformation("reCAPTCHA erfolgreich validiert. Score: {Score}, Action: {Action}", 
                result.Score, result.Action);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler bei der reCAPTCHA-Validierung.");
            return false;
        }
    }

    private class RecaptchaResponse
    {
        public bool Success { get; set; }
        public double Score { get; set; }
        public string Action { get; set; } = string.Empty;
        public DateTime ChallengeTs { get; set; }
        public string Hostname { get; set; } = string.Empty;
        
        [System.Text.Json.Serialization.JsonPropertyName("error-codes")]
        public string[]? ErrorCodes { get; set; }
    }
}
