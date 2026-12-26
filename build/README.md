# Reproducible Build Notes

The release artifacts are built from the upstream 4.10.3.0 media-server layout
with the scripts in `build/tools/`.

Expected working layout:

```text
/home/onemovies-rebrand/
  work/data/opt/onemovies/system   # upstream 4.10.3.0 system tree
  work/data/etc                    # package etc tree
  work/data/usr                    # package usr tree
  work/control                     # Debian control scripts
  tools/                           # scripts and C# helpers
  dist/                            # generated release assets
  git-repo/                        # this repository
```

Set `ONEMOVIES_BUILD_ROOT` to use another root directory.

Build order:

```bash
dotnet build tools/Rebrand/Rebrand.csproj -c Release
dotnet build tools/LogoGenSvg/LogoGenSvg.csproj -c Release
dotnet build tools/PluginAssets/PluginAssets.csproj -c Release
dotnet tools/Rebrand/bin/Release/net8.0/Rebrand.dll \
  work/data/opt/onemovies/system work/rebranded/system
python3 tools/build_system.py
python3 tools/build_deb.py
python3 tools/build_docker.py
```

The build uses `/home/logo_a.svg` as the OneMovies logo source by default.
Set `ONEMOVIES_LOGO` to use another SVG. The generated release is
`4.10.3.0+onemovies3` (`v4.10.3.0-onemovies3` on GitHub).
