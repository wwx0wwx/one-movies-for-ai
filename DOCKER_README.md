# OneMovies Server Docker Guide

## Image

```text
onemovies-server:0.1.0
```

Architecture: `linux/amd64`

The image already includes the local compatibility update. No extra update step is required.
The expanded update covers 7 methods across 3 runtime assemblies.

## Load the image

```bash
docker load -i onemovies-server-docker-0.1.0-amd64.tar.gz
docker image inspect onemovies-server:0.1.0
```

## Run with Docker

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

## Run with Docker Compose

```bash
docker load -i onemovies-server-docker-0.1.0-amd64.tar.gz
docker compose up -d
```

The included `docker-compose.yml` maps:

- `8096:8096` for the web interface
- `8920:8920` for optional HTTPS
- `./config:/config` for persistent data

## Hardware acceleration

The image includes the standard runtime libraries. The host still needs the appropriate graphics driver.

For Intel/AMD VAAPI, expose the render device:

```bash
docker run -d \
  --name onemovies \
  --restart unless-stopped \
  --device /dev/dri:/dev/dri \
  -p 8096:8096 \
  -v /path/to/onemovies/config:/config \
  onemovies-server:0.1.0
```

For NVIDIA, install the NVIDIA container runtime and add `--gpus all`.

Some NAS environments require privileged mode:

```bash
docker run -d --privileged ...
```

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

## Data and backup

Container data is stored in `/config`. Back up the host directory mapped to `/config`.

## Update

```bash
docker rm -f onemovies
docker load -i onemovies-server-docker-0.1.0-amd64.tar.gz
docker run -d --name onemovies --restart unless-stopped -p 8096:8096 -v /path/to/onemovies/config:/config onemovies-server:0.1.0
```

## Branding and compatibility

- Product brand: OneMovies.
- Legacy compatibility facades (`MediaBrowser.*`, `Emby.*`) are included for third-party plugins.
- `/emby/` route and `X-Emby-*` headers remain accepted as legacy aliases.
- Languages: `zh-CN`, `zh-TW`, `zh-HK`, `en-US`, `en-GB`, `ja`.
- External service URLs are neutralized; configuration keys are preserved.
