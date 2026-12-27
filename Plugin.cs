using Jellyfin.Plugin.ArchiveOrgMusicImporter.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.ArchiveOrgMusicImporter;

public sealed class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer) { }

    public override string Name => "Archive.org Music Importer";
    public override Guid Id => Guid.Parse("8c7d6f62-8f9d-4df4-9b18-4f9d90bbdf2a");

    public IEnumerable<PluginPageInfo> GetPages() =>
    [
        new PluginPageInfo
        {
            Name = "Archive.org Music Importer",
            EmbeddedResourcePath = "Jellyfin.Plugin.ArchiveOrgMusicImporter.Web.config.html"
        }
    ];
}
