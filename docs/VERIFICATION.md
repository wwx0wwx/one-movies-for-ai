# Verification Record

## Environment

- Date: 2026-12-26 UTC
- System: Linux x86_64
- OneMovies Server: 4.10.3.0+onemovies3
- Package: `onemovies-server_4.10.3.0+onemovies3_amd64.deb`

## Package

```text
Package: onemovies-server
Version: 4.10.3.0+onemovies3
Architecture: amd64
Service: onemovies
Install path: /opt/onemovies
Data path: /var/lib/onemovies
```

## Runtime components

```text
Runtime component 1: e66c3c73c3865609b870e01b323c89d6b74e76ea62b00b02720546acaccec78d
Runtime component 2: ff8cd139f5b7ef1d78060f30a18ea2bbb02ca9fe02081c407f3618d2046dfa89
Runtime component 3: b15ea0421d80cd6ad68477977a2fa4141737d1e1711ee9db4e5aa161a5c2da64
```

Method coverage:

```text
OK: 7 methods verified
```

## Debian startup verification

```text
Launcher: UTF-8 without BOM
systemd Type: exec
Transient systemd unit: active/running
Version = 4.10.3.0
Capability flag = false
Web = HTTP 200
```

## Branding and language verification

```text
Web UI title/manifest: OneMovies
Logo source: assets/logo.svg
Web UI strings: no Emby brand text
Languages served: zh-CN, zh-TW, zh-HK, en-US, en-GB, ja
Localization/Options: 6 entries
Assembly metadata: OneMovies
Win32 version resources: OneMovies LLC
Plugin thumbnails: OneMovies Guide Data / Studio Images
```

## Plugin compatibility verification

```text
Bundled plugins loaded: 19
Legacy plugin compiled against MediaBrowser.Common: loaded successfully
Legacy /emby/ route: HTTP 302 -> 200
Legacy X-Emby-* headers: accepted
Primary /onemovies/ route: HTTP 302 -> 200
Primary X-OneMovies-* headers: accepted
Legacy CORS preflight: X-Emby-Token and X-MediaBrowser-Token allowed
```

## Docker verification

```text
Image: onemovies-server:4.10.3.0-onemovies3
OCI image load: successful
Docker run: successful
Version = 4.10.3.0
Web = HTTP 200
/emby/ = HTTP 302 -> 200
Localization/Options = 6 entries
Device icons = HTTP 200
```

## Notes

- Verification covers real systemd execution, Docker load/run, s6 startup, plugin loading, legacy compatibility, web page, language selection, and updated assets.
- No GPU was available on the test host, so hardware transcoding was not exercised.
- Public type namespaces and resource names are retained for plugin compatibility; assembly names, file names, UI, and API aliases are OneMovies-branded.
