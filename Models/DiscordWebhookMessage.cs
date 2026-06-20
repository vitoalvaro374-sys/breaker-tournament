using System.Text.Json.Serialization;

namespace BreakerTournament.Models;

/// <summary>
/// Repräsentiert eine Discord Webhook-Nachricht.
/// </summary>
public class DiscordWebhookMessage
{
    /// <summary>
    /// Textinhalt der Nachricht (bis 2000 Zeichen).
    /// </summary>
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    /// <summary>
    /// Username-Override für den Webhook.
    /// </summary>
    [JsonPropertyName("username")]
    public string? Username { get; set; }

    /// <summary>
    /// Avatar-URL-Override für den Webhook.
    /// </summary>
    [JsonPropertyName("avatar_url")]
    public string? AvatarUrl { get; set; }

    /// <summary>
    /// Embeds (bis 10 pro Nachricht).
    /// </summary>
    [JsonPropertyName("embeds")]
    public List<DiscordEmbed>? Embeds { get; set; }

    /// <summary>
    /// Ob die Nachricht TTS (Text-to-Speech) nutzt.
    /// </summary>
    [JsonPropertyName("tts")]
    public bool? Tts { get; set; }
}

/// <summary>
/// Repräsentiert ein Discord Embed.
/// </summary>
public class DiscordEmbed
{
    /// <summary>
    /// Titel des Embeds (bis 256 Zeichen).
    /// </summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>
    /// Beschreibung des Embeds (bis 4096 Zeichen).
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// URL des Embeds (klickbarer Titel).
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>
    /// Zeitstempel im ISO8601-Format.
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime? Timestamp { get; set; }

    /// <summary>
    /// Farbe des Embeds (als Integer, z.B. 0x00FF00 für Grün).
    /// </summary>
    [JsonPropertyName("color")]
    public int? Color { get; set; }

    /// <summary>
    /// Footer des Embeds.
    /// </summary>
    [JsonPropertyName("footer")]
    public DiscordEmbedFooter? Footer { get; set; }

    /// <summary>
    /// Thumbnail-Bild.
    /// </summary>
    [JsonPropertyName("thumbnail")]
    public DiscordEmbedImage? Thumbnail { get; set; }

    /// <summary>
    /// Hauptbild des Embeds.
    /// </summary>
    [JsonPropertyName("image")]
    public DiscordEmbedImage? Image { get; set; }

    /// <summary>
    /// Author-Informationen.
    /// </summary>
    [JsonPropertyName("author")]
    public DiscordEmbedAuthor? Author { get; set; }

    /// <summary>
    /// Felder (bis 25 pro Embed).
    /// </summary>
    [JsonPropertyName("fields")]
    public List<DiscordEmbedField>? Fields { get; set; }
}

/// <summary>
/// Footer eines Discord Embeds.
/// </summary>
public class DiscordEmbedFooter
{
    /// <summary>
    /// Footer-Text (bis 2048 Zeichen).
    /// </summary>
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Footer-Icon-URL.
    /// </summary>
    [JsonPropertyName("icon_url")]
    public string? IconUrl { get; set; }
}

/// <summary>
/// Bild in einem Discord Embed.
/// </summary>
public class DiscordEmbedImage
{
    /// <summary>
    /// Bild-URL.
    /// </summary>
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
}

/// <summary>
/// Author-Informationen eines Discord Embeds.
/// </summary>
public class DiscordEmbedAuthor
{
    /// <summary>
    /// Author-Name (bis 256 Zeichen).
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Author-URL (klickbarer Name).
    /// </summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>
    /// Author-Icon-URL.
    /// </summary>
    [JsonPropertyName("icon_url")]
    public string? IconUrl { get; set; }
}

/// <summary>
/// Feld in einem Discord Embed.
/// </summary>
public class DiscordEmbedField
{
    /// <summary>
    /// Feldname (bis 256 Zeichen).
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Feldwert (bis 1024 Zeichen).
    /// </summary>
    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Ob das Feld inline angezeigt wird.
    /// </summary>
    [JsonPropertyName("inline")]
    public bool Inline { get; set; } = false;
}
