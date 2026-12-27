# Archive.org Music Importer for Jellyfin

Search Internet Archive audio items and create `.strm` files for individual audio tracks.

- Plugin GUID: `8c7d6f62-8f9d-4df4-9b18-4f9d90bbdf2a`
- Target Jellyfin ABI: `12.4.0.0`
- Target framework: `net10.0`
- Project version: `1.0.1.0`

## Build locally

```powershell
dotnet restore
dotnet build -c Release
```

## Publish a release

The GitHub Actions workflow runs when a version tag is pushed. After the source and workflow are on `main`, create a release tag:

```powershell
git tag v1.0.1.0
git push origin v1.0.1.0
```

The workflow builds the plugin, packages the DLL, publishes a GitHub Release ZIP, calculates its MD5 checksum, and commits a versioned Jellyfin repository manifest to `main`.

## Add this repository to Jellyfin

After the tagged workflow completes successfully, add this URL in Jellyfin Dashboard → Plugins → Repositories:

`https://raw.githubusercontent.com/TeamTYHBoss/ArchiveOrgMusicImporter/main/manifest.json`

Do not add the repository until the first release workflow has succeeded and the manifest contains a `versions` entry with a valid ZIP URL and checksum.

## Current limitations

A successful build confirms compilation, not successful runtime loading. Test the plugin against the actual Jellyfin 12.4 server before treating it as production-ready.

The importer handles individual audio files exposed by Archive.org metadata. It does not unpack ZIP archives or split single-file recordings into tracks. Check each item's rights and licence before importing.