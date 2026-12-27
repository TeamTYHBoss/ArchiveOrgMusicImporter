# Archive.org Music Importer for Jellyfin

Search Internet Archive audio items and create `.strm` files for individual audio tracks.

- Plugin GUID: `8c7d6f62-8f9d-4df4-9b18-4f9d90bbdf2a`
- Target Jellyfin ABI: `12.4.0.0`
- Target framework: `net10.0`
- Current project version: `1.0.1.0`

## Create the GitHub repository

Create a **public** repository named `ArchiveOrgMusicImporter` under your account, then upload/push the contents of this folder to its `main` branch.

## Build locally

Install .NET 10 SDK (the .NET 11 SDK can build a net10.0 target if the .NET 10 targeting pack is available):

```powershell
dotnet restore
dotnet build -c Release
```

## Publish a Jellyfin repository release

The GitHub Actions workflow `.github/workflows/release.yml` runs when you push a version tag such as `v1.0.1.0`. It:

1. Builds the plugin in Release mode.
2. Packages the plugin DLL and dependency manifest into a ZIP.
3. Publishes a GitHub Release with that ZIP.
4. Computes the MD5 checksum and writes the Jellyfin repository manifest (`manifest.json`) to the `main` branch.

After the first successful tagged release, add this URL in Jellyfin Dashboard → Plugins → Repositories:

`https://raw.githubusercontent.com/OWNER/ArchiveOrgMusicImporter/main/manifest.json`

Replace `OWNER` with your GitHub username.

## Important status

A successful C# build confirms compilation only. It does not prove the plugin loads or that its dashboard/API endpoints are correctly registered in a running Jellyfin server. The current `Web/config.html` is a UI scaffold; the plugin still needs an end-to-end Jellyfin 12.4 runtime test before it should be treated as production-ready.

The importer handles individual audio files exposed by Archive.org metadata. It does not unpack ZIP archives or split single-file recordings into tracks. Check the rights and licence for each Archive.org item before importing it.
