namespace BreakerTournament.Services;

/// <summary>
/// Service zur Validierung von Google reCAPTCHA v3 Tokens.
/// </summary>
public interface IRecaptchaService
{
    /// <summary>
    /// Validiert ein reCAPTCHA Token asynchron.
    /// </summary>
    /// <param name="token">Das vom Frontend generierte Token.</param>
    /// <param name="cancellationToken">Token zum Abbrechen der Operation.</param>
    /// <returns>True, wenn das Token gültig ist und der Score über dem Schwellenwert liegt.</returns>
    Task<bool> ValidateTokenAsync(string token, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Gibt an, ob reCAPTCHA aktiviert ist.
    /// </summary>
    bool IsEnabled { get; }
}
