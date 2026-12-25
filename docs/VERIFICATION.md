# Verification Record

## Environment

- Date: 2026-12-25 UTC
- System: Linux x86_64
- OneMovies Server: 0.1.0 (compatible core 4.10.3.0)
- Package: `onemovies-server_0.1.0_amd64.deb`

## Package

```text
Package: onemovies-server
Version: 0.1.0
Architecture: amd64
Service: onemovies
Install path: /opt/onemovies
Data path: /var/lib/onemovies
```

## Runtime components

```text
Runtime component 1: f3b9df7c39f11c9790d178ec2febde79a239a34087437d59a0b9bd07e03d7594
Runtime component 2: 66091c6d08d148e82191bf770a8faf37f9a4c5efeb895c18f003241783a153a4
Runtime component 3: eeeffbbfacdae7912c54db3a20501dc38e5b4051a59dbe484b4f115037734ba3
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
Web = HTTP 200
```

## Branding and language verification

```text
Web UI title/manifest: OneMovies
Web UI strings: no Emby brand text
Languages served: zh-CN, zh-TW, zh-HK, en-US, en-GB, ja
Other languages: HTTP 404
Emby domains in binaries: 0
```

## Plugin compatibility verification

```text
Bundled plugins loaded: 19
Legacy plugin compiled against MediaBrowser.Common 4.10.3.0: loaded successfully
Legacy /emby/ route: HTTP 200
Legacy X-Emby-* headers: accepted
Primary /onemovies/ route: HTTP 200
Primary X-OneMovies-* headers: accepted
```

## Docker verification

The Docker image was built on `linux/amd64` and started from the image root filesystem:

```text
Image: onemovies-server:0.1.0
Version = 4.10.3.0
Web = HTTP 200
```

The Docker image contains the same integrated runtime component as the `.deb` package.
The Docker image also passes the 7-method check.

## Notes

- Verification covers service startup, the capability flag, plugin loading, legacy compatibility, web page, and language selection.
- No GPU was available on the test host, so hardware transcoding was not exercised.
- Public type namespaces and resource names are retained for plugin compatibility; assembly names, file names, UI, and API aliases are OneMovies-branded.
