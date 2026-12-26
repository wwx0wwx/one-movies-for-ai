# Release Notes

## OneMovies Server 4.10.3.0+onemovies3

Tag: `v4.10.3.0-onemovies3`

### Highlights

- New OneMovies logo generated from `assets/logo.svg`.
- Fixed Debian systemd startup: launcher is UTF-8 without BOM, unit uses `Type=exec`, and `postinst` verifies `is-active`.
- Fixed Docker s6 startup: service enters `/` before exec, Docker wrappers use `/`, and Synology detection is corrected.
- Fixed `/emby/` root route and legacy `X-Emby-*` / `X-MediaBrowser-*` CORS headers.
- Reduced `/Localization/Options` to the six supported cultures.
- Fixed application/plugin update metadata and added `plugins.json`.
- Updated plugin thumbnails, DLNA icons, device icons, and external links.
- Updated assembly metadata and Win32 version resources to OneMovies.
- Added build scripts, control files, logo source, and device assets to the repository.
- Monotonic Debian version over `4.10.3.0+onemovies2` and `0.1.0`.

### Verification

- Version: `4.10.3.0`
- Method coverage: `7/7`
- Capability flag: `false`
- Web: HTTP 200
- Bundled plugins: 19 loaded
- Legacy plugin compatibility: verified with a plugin compiled against the old `MediaBrowser.*` assemblies
- Languages served: `zh-CN`, `zh-TW`, `zh-HK`, `en-US`, `en-GB`, `ja`
- Debian systemd transient unit: active
- Docker image: loaded and run successfully

### Assets

- `onemovies-server_4.10.3.0+onemovies3_amd64.deb`
- `onemovies-server-docker-4.10.3.0-onemovies3-amd64.tar.gz`
- `DOCKER_README.md`
- `docker-compose.yml`
- `AI_DEPLOY_PROMPT.md`
- `README.md`
- `VERIFICATION.md`
- `RELEASE_NOTES.md`
- `SHA256SUMS`
