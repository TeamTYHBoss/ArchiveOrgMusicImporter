using System.Text.Json;
using Jellyfin.Plugin.ArchiveOrgMusicImporter.Configuration;
using Jellyfin.Plugin.ArchiveOrgMusicImporter.Services;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.ArchiveOrgMusicImporter.Controllers;

[ApiController]
[Route("ArchiveOrgMusic")]
[Authorize]
public sealed class ArchiveOrgController : ControllerBase
{
    private readonly ArchiveOrgService _archive;
    private readonly Plugin _plugin;
    private readonly ILogger<ArchiveOrgController> _logger;

    public ArchiveOrgController(ArchiveOrgService archive, Plugin plugin, ILogger<ArchiveOrgController> logger)
    {
        _archive = archive;
        _plugin = plugin;
        _logger = logger;
    }

    [HttpGet("Configuration")]
    [Authorize(Policy = Policies.RequiresElevation)]
    public ActionResult<PluginConfiguration> GetConfiguration() => Ok(_plugin.Configuration);

    [HttpPost("Configuration")]
    [Authorize(Policy = Policies.RequiresElevation)]
    public IActionResult SaveConfiguration([FromBody] PluginConfiguration configuration)
    {
        if (configuration.MusicRootPath?.Length > 1000) return BadRequest("Music path is too long.");
        configuration.UserAgent = string.IsNullOrWhiteSpace(configuration.UserAgent)
            ? "Jellyfin-ArchiveOrgMusicImporter/1.0"
            : configuration.UserAgent.Trim()[..Math.Min(configuration.UserAgent.Trim().Length, 200)];
        _plugin.UpdateConfiguration(configuration);
        return Ok(_plugin.Configuration);
    }

    [HttpGet("Search")]
    [Authorize(Policy = Policies.RequiresElevation)]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length > 200) return BadRequest("Enter a search query (up to 200 characters).");
        using var doc = await _archive.SearchAsync(q, ct);
        var docs = doc.RootElement.GetProperty("response").GetProperty("docs");
        return Ok(docs);
    }

    [HttpPost("Import")]
    [Authorize(Policy = Policies.RequiresElevation)]
    public async Task<IActionResult> Import([FromBody] ImportRequest request, CancellationToken ct)
    {
        var configuredRoot = _plugin.Configuration.MusicRootPath;
        if (string.IsNullOrWhiteSpace(configuredRoot)) return BadRequest("Set the music destination path in plugin settings first.");
        ArchiveOrgService.ValidateIdentifier(request.Identifier);

        using var metadata = await _archive.GetMetadataAsync(request.Identifier, ct);
        var root = metadata.RootElement;
        var meta = root.GetProperty("metadata");
        var files = root.GetProperty("files").EnumerateArray()
            .Where(f => f.TryGetProperty("name", out var n) && ArchiveOrgService.IsAudioFile(n.GetString() ?? ""))
            .Where(f => !f.TryGetProperty("source", out var s) || s.GetString() != "metadata")
            .OrderBy(f => f.GetProperty("name").GetString(), StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (files.Count == 0) return BadRequest("No supported individual audio tracks found. ZIP archives and single-file recordings are not split.");

        var artist = ReadMeta(meta, "creator", "Unknown Artist");
        var album = ReadMeta(meta, "title", request.Identifier);
        var year = ReadMeta(meta, "year", "");
        var rootPath = Path.GetFullPath(configuredRoot);
        var folderName = album + (year.Length > 0 ? $" ({year})" : "");
        var destination = Path.GetFullPath(Path.Combine(rootPath, ArchiveOrgService.SafeName(artist), ArchiveOrgService.SafeName(folderName)));
        if (!destination.StartsWith(rootPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return BadRequest("Destination path escaped the configured music root.");

        Directory.CreateDirectory(destination);
        var imported = new List<string>();
        var track = 1;
        foreach (var file in files)
        {
            var name = file.GetProperty("name").GetString()!;
            var title = Path.GetFileNameWithoutExtension(name);
            var trackName = $"{track:00} - {ArchiveOrgService.SafeName(title)}.strm";
            var encodedPath = string.Join("/", name.Split('/').Select(Uri.EscapeDataString));
            var streamUrl = $"https://archive.org/download/{Uri.EscapeDataString(request.Identifier)}/{encodedPath}";
            var strmPath = Path.Combine(destination, trackName);
            if (!System.IO.File.Exists(strmPath)) await System.IO.File.WriteAllTextAsync(strmPath, streamUrl + Environment.NewLine, ct);
            imported.Add(trackName);
            track++;
        }
        var nfo = $"<album><title>{SecurityElementEscape(album)}</title><artist>{SecurityElementEscape(artist)}</artist><year>{SecurityElementEscape(year)}</year><review>Internet Archive item: {SecurityElementEscape(request.Identifier)}</review></album>";
        await System.IO.File.WriteAllTextAsync(Path.Combine(destination, "album.nfo"), nfo, ct);

        if (_plugin.Configuration.DownloadArtwork)
        {
            try
            {
                var cover = await _archive.GetArtworkAsync(request.Identifier, ct);
                if (cover is not null) await System.IO.File.WriteAllBytesAsync(Path.Combine(destination, "folder.jpg"), cover, ct);
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Artwork retrieval failed for {Identifier}", request.Identifier); }
        }
        return Ok(new { identifier = request.Identifier, artist, album, folder = destination, tracks = imported });
    }

    private static string ReadMeta(JsonElement meta, string key, string fallback)
    {
        if (!meta.TryGetProperty(key, out var value)) return fallback;
        if (value.ValueKind == JsonValueKind.Array) return value.EnumerateArray().FirstOrDefault().GetString() ?? fallback;
        return value.GetString() ?? fallback;
    }
    private static string SecurityElementEscape(string value) => System.Security.SecurityElement.Escape(value) ?? "";
    public sealed record ImportRequest(string Identifier);
}
