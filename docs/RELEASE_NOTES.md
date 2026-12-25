# Release Notes

## OneMovies Server 0.1.0

Tag: `v0.1.0`

### Highlights

- Full OneMovies branding across the web UI, server resources, logs, and package metadata.
- Assembly and file names migrated to `OneMovies.*` and `OneMoviesServer`.
- Legacy compatibility facades (`MediaBrowser.*`, `Emby.*`) retained for third-party plugins.
- Legacy `/emby/` route and `X-Emby-*` headers remain accepted.
- Public API version remains `4.10.3.0` for client and plugin compatibility.
- Languages reduced to Chinese (`zh-CN`, `zh-TW`, `zh-HK`), English (`en-US`, `en-GB`), and Japanese (`ja`).
- External service URLs neutralized; existing configuration keys preserved.
- Complete installable Debian package and Docker image tarball.
- Local compatibility update already included; 7 methods across 3 runtime assemblies.
- Package name: `onemovies-server`.
- Service name: `onemovies`.
- Install path: `/opt/onemovies`.
- Data path: `/var/lib/onemovies`.
- Service user: `onemovies`.
- Config file: `/etc/onemovies.conf`.

### Verification

- Version: `4.10.3.0` (core)
- Method coverage: `7/7`
- Capability flag: `false`
- Web: HTTP 200
- Bundled plugins: 19 loaded
- Legacy plugin compatibility: verified with a plugin compiled against the old `MediaBrowser.*` assemblies
- Languages served: `zh-CN`, `zh-TW`, `zh-HK`, `en-US`, `en-GB`, `ja`

### Assets

- `onemovies-server_0.1.0_amd64.deb`
- `onemovies-server-docker-0.1.0-amd64.tar.gz`
- `DOCKER_README.md`
- `docker-compose.yml`
- `AI_DEPLOY_PROMPT.md`
- `README.md`
- `VERIFICATION.md`
- `RELEASE_NOTES.md`
- `SHA256SUMS`
