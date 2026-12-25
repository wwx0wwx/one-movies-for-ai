# Verification Record

## Environment

- Date: 2026-12-23 UTC
- System: Ubuntu 26.04 x86_64
- OneMovies Server: 4.10.3.0
- Package: `onemovies-server_4.10.3.0+onemovies2_amd64.deb`

## Package

```text
Package: onemovies-server
Version: 4.10.3.0+onemovies2
Architecture: amd64
Service: onemovies
Install path: /opt/onemovies
Data path: /var/lib/onemovies
```

## Runtime components

```text
Runtime component 1: 5e8200185ef125b50ca7db3d95fb2a3b59032beeb7147ebbe728f2e15856afc1
Runtime component 2: a612bcc5cf5069a9818cb160686fb8c91d42dca2f1f889fe1cee37d5396ca261
Runtime component 3: 54b5dbb44c7244dc751b09f4cfd0b2bb355610ab7966fb862c32cbf6aeba1f40
```

Method coverage:

```text
OK: 7 methods verified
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
Image: onemovies-server:4.10.3.0-onemovies2
Version = 4.10.3.0
Capability flag = false
Support status = true
Web = HTTP 200
```

The Docker image contains the same integrated runtime component as the `.deb` package.
The Docker image also passes the 7-method check.

## Notes

- Verification covers service startup, the capability flag, support status, and the web page.
- Docker verification used a fresh `/config` volume.
- No GPU was available on the test host, so hardware transcoding was not exercised.
- The package metadata and user-facing documentation use neutral wording.
