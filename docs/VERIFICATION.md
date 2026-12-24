# Verification Record

## Environment

- Date: 2026-12-23 UTC
- System: Ubuntu 26.04 x86_64
- OneMovies Server: 4.10.3.0
- Package: `onemovies-server_4.10.3.0+onemovies1_amd64.deb`

## Package

```text
Package: onemovies-server
Version: 4.10.3.0+onemovies1
Architecture: amd64
Service: onemovies
Install path: /opt/onemovies
Data path: /var/lib/onemovies
```

## Runtime component

```text
SHA-256: 97f3127d716f54f654ee12064d6ae8b88226eefde7bf9efda7b788602ad55a84
```

## Startup verification

The final `.deb` was extracted and started with the `/opt/onemovies` layout:

```text
Version = 4.10.3.0
Capability flag = false
```

After administrator authentication:

```text
Support status = true
```

Web:

```text
GET /
HTTP 200
```

## Docker verification

The Docker image was built on `linux/amd64` and tested locally:

```text
Image: onemovies-server:4.10.3.0-onemovies1
Version = 4.10.3.0
Capability flag = false
Support status = true
Web = HTTP 200
```

The Docker image contains the same integrated runtime component as the `.deb` package.

## Notes

- Verification covers service startup, the capability flag, support status, and the web page.
- Docker verification used a fresh `/config` volume.
- No GPU was available on the test host, so hardware transcoding was not exercised.
- The package metadata and user-facing documentation use neutral wording.
