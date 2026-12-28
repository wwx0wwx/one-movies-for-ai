# Verification Record

## Environment

- Date: 2026-12-28 UTC
- System: Debian GNU/Linux 12 (bookworm), x86_64
- OneMovies Server: 4.10.3.0+onemovies4
- Debian package: `onemovies-server_4.10.3.0+onemovies4_amd64.deb`

## Package installation

```text
dpkg control archive: plain files only
dpkg install: successful
systemd unit: enabled
ActiveState=active
SubState=running
MainPID present
Type=exec
Restart=on-failure
UMask=0077
User=onemovies
Group=onemovies
```

## Premiere unlock verification

Authenticated API responses from the installed server:

```text
HardwareAccelerationRequiresPremiere = false
IsMBSupporter = true
Plugins/RegistrationRecords/themes.IsRegistered = true
Plugins/RegistrationRecords/themes.IsValid = true
Plugins/RegistrationRecords/themes.IsTrial = false
Registrations/themes.IsRegistered = true
```

The served Web client contains the local registration completion path and no
longer waits for `mb3admin.onemovies.invalid` during normal dashboard checks.

## Library monitor verification

The monitor delay was set to 10 seconds through `System/Configuration`.

```text
Fresh home-video library:
  initial file: recognized
  added file: recognized after 10.11 seconds
  removed file: removed after 10.11 seconds

Fresh movie library:
  initial file: recognized
  added file: recognized after 10.11 seconds
  removed file: removed after 10.11 seconds
```

The server was not restarted between library creation and the add/remove
checks. Logs record a new `FileSystemWatcher` for each physical library folder.

## Branding verification

```text
/home/logo_a.svg
/tmp/docker4-logo.svg
6b1133b6a01bf10f69cdcc907412635dc9aa90b232655cc6b1863d999e49f281
```

Both files have the same SHA-256 value.

## Docker verification

```text
Image: onemovies-server:4.10.3.0-onemovies4
Architecture: amd64
Status: running
Health: healthy
WorkingDir: /
Version: 4.10.3.0
IsMBSupporter: true
HardwareAccelerationRequiresPremiere: false
/emby/: HTTP 302 -> 200
/onemovies/: HTTP 302 -> 200
Supported cultures: zh-CN, zh-TW, zh-HK, en-GB, en-US, ja
```

## Notes

- Public type namespaces and resource names remain unchanged for plugin
  compatibility.
- Hardware transcoding requires a suitable host GPU and driver and was not part
  of these three regression checks.
