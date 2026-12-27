using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.ArchiveOrgMusicImporter.Configuration;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    public string MusicRootPath { get; set; } = "";
    public bool DownloadArtwork { get; set; } = true;
    public string UserAgent { get; set; } = "Jellyfin-ArchiveOrgMusicImporter/1.0";
}
