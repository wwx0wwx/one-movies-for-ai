# OneMovies Server 0.1.0

OneMovies Server is a self-contained media server distribution for Debian/Ubuntu x86_64.
This release is based on the 4.10.3.0 media server core and includes the local compatibility update.

## Release assets

| File | Purpose | SHA-256 |
|---|---|---|
| `onemovies-server_0.1.0_amd64.deb` | Complete installable package | `a8a9c415d25da3aee8023bcee1c4152a98c0fe99f891acee88ee81a984599ada` |
| `onemovies-server-docker-0.1.0-amd64.tar.gz` | Docker image (OCI layout) | `f71a24a0bd98b6bbc835529ee21f197d3a5fde8ff1f5ca18f6a0531ba4ea9500` |
| `DOCKER_README.md` | Docker usage guide | see `SHA256SUMS` |
| `docker-compose.yml` | Docker Compose example | see `SHA256SUMS` |
| `AI_DEPLOY_PROMPT.md` | Ready-to-use prompt for an AI deployment agent | see `SHA256SUMS` |
| `README.md` | Usage guide | see `SHA256SUMS` |
| `VERIFICATION.md` | Verification record | see `SHA256SUMS` |
| `RELEASE_NOTES.md` | Release notes | see `SHA256SUMS` |
| `SHA256SUMS` | Checksums | — |

## Install the complete package

```bash
sudo apt install ./onemovies-server_0.1.0_amd64.deb
```

If you are upgrading from an older package with a higher version number, use:

```bash
sudo dpkg -i ./onemovies-server_0.1.0_amd64.deb
```

Start the service:

```bash
sudo systemctl enable --now onemovies
sudo systemctl status onemovies
```

Open:

```text
http://SERVER_IP:8096
```

Create the administrator account in the first-run wizard.

## Paths and service

| Item | Value |
|---|---|
| Install path | `/opt/onemovies` |
| Data path | `/var/lib/onemovies` |
| Config file | `/etc/onemovies.conf` |
| Service | `onemovies` |
| Service user | `onemovies` |
| Launcher | `/opt/onemovies/bin/onemovies` |

## Verify

```bash
curl -fsS http://127.0.0.1:8096/System/Info
curl -fsSL -o /dev/null -w '%{http_code}\n' http://127.0.0.1:8096/
```

Expected:

```text
Version: 4.10.3.0
Capability flag: false
Web: 200
```

The public API version remains `4.10.3.0` for client and plugin compatibility.
The local compatibility update is already included in the complete package.
No external account or network service is required for the capability flag.
The expanded update covers 7 methods across 3 runtime assemblies, including media encoding and cinema mode components.

## Docker install

The Docker image already includes the local compatibility update. No extra update step is required.

Load the image:

```bash
docker load -i onemovies-server-docker-0.1.0-amd64.tar.gz
```

Run:

```bash
docker run -d \
  --name onemovies \
  --restart unless-stopped \
  -p 8096:8096 \
  -p 8920:8920 \
  -v /path/to/onemovies/config:/config \
  onemovies-server:0.1.0
```

Open:

```text
http://SERVER_IP:8096
```

For hardware acceleration, add the host graphics devices or run with `--privileged`.
See `DOCKER_README.md` for details.

## Branding and compatibility

- Product and web UI brand: OneMovies.
- Assembly and file names: `OneMovies.*` and `OneMoviesServer`.
- Legacy compatibility facades: `MediaBrowser.*` and `Emby.*` are kept for third-party plugins.
- API routes: `/onemovies/` is primary; `/emby/` remains as a legacy alias.
- API headers: `X-OneMovies-*` is primary; `X-Emby-*` remains accepted.
- Languages: Chinese (`zh-CN`, `zh-TW`, `zh-HK`), English (`en-US`, `en-GB`), Japanese (`ja`).
- External service URLs are neutralized; existing configuration keys are preserved.

## Notes

- The package is for Debian/Ubuntu x86_64.
- Internal public type names and resource names are kept for plugin compatibility.
- The web interface and API remain compatible with standard media server clients.
- Hardware transcoding still requires the appropriate graphics driver on the host.
- This is an independent distribution; all trademarks belong to their respective owners.
