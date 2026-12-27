using System.Text.Json;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.ArchiveOrgMusicImporter.Services;

public sealed class ArchiveOrgService
{
    private static readonly string[] AudioExtensions = [".mp3", ".flac", ".ogg", ".opus", ".m4a", ".wav", ".aac", ".wma"];
    private readonly HttpClient _http;

    public ArchiveOrgService(HttpClient http) => _http = http;

    public async Task<JsonDocument> SearchAsync(string query, CancellationToken ct)
    {
        var escaped = Uri.EscapeDataString($"({query}) AND mediatype:audio");
        var url = $"https://archive.org/advancedsearch.php?q={escaped}&fl[]=identifier&fl[]=title&fl[]=creator&fl[]=year&fl[]=description&fl[]=downloads&rows=30&page=1&output=json";
        using var response = await _http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<JsonDocument> GetMetadataAsync(string identifier, CancellationToken ct)
    {
        ValidateIdentifier(identifier);
        using var response = await _http.GetAsync($"https://archive.org/metadata/{Uri.EscapeDataString(identifier)}", ct);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
    }

    public async Task<byte[]?> GetArtworkAsync(string identifier, CancellationToken ct)
    {
        using var response = await _http.GetAsync($"https://archive.org/services/img/{Uri.EscapeDataString(identifier)}", ct);
        if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) != true)
            return null;
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    public static void ValidateIdentifier(string id)
    {
        if (!Regex.IsMatch(id ?? "", @"^[A-Za-z0-9._-]{1,150}$")) throw new ArgumentException("Invalid Archive.org item identifier.");
    }

    public static bool IsAudioFile(string name) => AudioExtensions.Contains(Path.GetExtension(name).ToLowerInvariant());

    public static string SafeName(string input)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(input.Select(c => invalid.Contains(c) || c == '/' || c == '\\' ? '_' : c).ToArray()).Trim().Trim('.');
        return string.IsNullOrWhiteSpace(cleaned) ? "Unknown" : cleaned[..Math.Min(cleaned.Length, 160)];
    }
}
