# OneMovies Server 4.10.3.0

OneMovies Server is a self-contained media server distribution for Debian/Ubuntu x86_64.
This release uses neutral wording for automated deployment and includes the local compatibility update.

## Release assets

| File | Purpose | SHA-256 |
|---|---|---|
| `onemovies-server_4.10.3.0+onemovies1_amd64.deb` | Complete installable package | `633851975c5b117cc848741b080ff5532f76c7b25a03322b8a90e43ba3dea661` |
| `onemovies-server-docker-4.10.3.0-onemovies1-amd64.tar.gz` | Docker image with integrated compatibility update | `7633456be53ae5c5d8b4408fba4a5f3d0af8bd24884561d9c7de6ba06a5f82d9` |
| `DOCKER_README.md` | Docker usage guide | see `SHA256SUMS` |
| `docker-compose.yml` | Docker Compose example | see `SHA256SUMS` |
| `AI_DEPLOY_PROMPT.md` | Ready-to-use prompt for an AI deployment agent | see `SHA256SUMS` |
| `README.md` | Usage guide | see `SHA256SUMS` |
| `VERIFICATION.md` | Verification record | see `SHA256SUMS` |
| `RELEASE_NOTES.md` | Release notes | see `SHA256SUMS` |
| `SHA256SUMS` | Checksums | — |

## Install the complete package

```bash
sudo apt install ./onemovies-server_4.10.3.0+onemovies1_amd64.deb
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

The local compatibility update is already included in the complete package.
No external account or network service is required for the capability flag.

## Docker install

The Docker image already includes the local compatibility update. No extra update step is required.

Load the image:

```bash
docker load -i onemovies-server-docker-4.10.3.0-onemovies1-amd64.tar.gz
```

Run:

```bash
docker run -d \
  --name onemovies \
  --restart unless-stopped \
  -p 8096:8096 \
  -p 8920:8920 \
  -v /path/to/onemovies/config:/config \
  onemovies-server:4.10.3.0-onemovies1
```

Open:

```text
http://SERVER_IP:8096
```

For hardware acceleration, add the host graphics devices or run with `--privileged`.
See `DOCKER_README.md` for details.

## Notes

- The package is for Debian/Ubuntu x86_64.
- Internal runtime component names are kept for compatibility.
- The web interface and API remain compatible with standard media server clients.
- Hardware transcoding still requires the appropriate graphics driver on the host.
- This is an independent distribution; all trademarks belong to their respective owners.
