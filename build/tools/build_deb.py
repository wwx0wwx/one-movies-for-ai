import os, shutil, subprocess, hashlib, gzip, json, re

ROOT = os.environ.get('ONEMOVIES_BUILD_ROOT', '/home/onemovies-rebrand')
BUILD = os.path.join(ROOT, 'work/build')
DATA = os.path.join(ROOT, 'work/data')
DIST = os.path.join(ROOT, 'dist')
VERSION = '4.10.3.0+onemovies4'
PKG = f'onemovies-server_{VERSION}_amd64.deb'

def patch_text(path, replacements):
    data = open(path, 'rb').read()
    bom = data.startswith(b'\xef\xbb\xbf')
    try:
        text = data[3:].decode('utf-8') if bom else data.decode('utf-8')
        enc = 'utf-8'
    except UnicodeDecodeError:
        text = data.decode('latin-1'); enc = 'latin-1'
        bom = False
    for a, b in replacements:
        text = text.replace(a, b)
    out = text.encode(enc)
    if bom:
        out = b'\xef\xbb\xbf' + out
    open(path, 'wb').write(out)

def build():
    os.makedirs(DIST, exist_ok=True)
    # copy non-system package dirs
    for d in ['bin', 'etc', 'lib', 'licenses', 'share']:
        src = os.path.join(DATA, 'opt/onemovies', d)
        dst = os.path.join(BUILD, 'opt/onemovies', d)
        if os.path.exists(dst): shutil.rmtree(dst)
        shutil.copytree(src, dst, symlinks=True)
    for d in ['etc', 'usr']:
        src = os.path.join(DATA, d)
        dst = os.path.join(BUILD, d)
        if os.path.exists(dst): shutil.rmtree(dst)
        shutil.copytree(src, dst, symlinks=True)
    # install the SysV init fallback used by postinst on non-systemd hosts
    init_src = os.path.join(ROOT, 'work/control/init.d/onemovies')
    if os.path.exists(init_src):
        init_dst = os.path.join(BUILD, 'etc/init.d/onemovies')
        os.makedirs(os.path.dirname(init_dst), exist_ok=True)
        shutil.copy2(init_src, init_dst)
        os.chmod(init_dst, 0o755)
    # patch launchers
    for name in ['onemovies', 'server']:
        p = os.path.join(BUILD, 'opt/onemovies/bin', name)
        if os.path.exists(p):
            patch_text(p, [
                ('EmbyServer', 'OneMoviesServer'),
                ('emby-server-deb', 'onemovies-server'),
            ])
    # patch fontconfig readme
    p = os.path.join(BUILD, 'opt/onemovies/etc/fonts/conf.d/README')
    if os.path.exists(p):
        patch_text(p, [('embybuilder', 'onemoviesbuilder')])
    # licenses
    p = os.path.join(BUILD, 'opt/onemovies/licenses/WRITTEN_OFFER.txt')
    if os.path.exists(p):
        patch_text(p, [
            ('Emby LLC', 'OneMovies'),
            ('business@emby.media', 'https://github.com/wwx0wwx/one-movies-for-ai'),
        ])
    p = os.path.join(BUILD, 'opt/onemovies/licenses/licenses')
    if os.path.exists(p):
        patch_text(p, [
            ('emby-tv', 'onemovies-tv'),
            ('libembymc', 'libonemoviesmc'),
            ('git@github.com:MediaBrowser/Emby.TV.Native.git', 'https://github.com/wwx0wwx/one-movies-for-ai'),
            ('git@github.com:MediaBrowser/embymc.git', 'https://github.com/wwx0wwx/one-movies-for-ai'),
            ('github.com/MediaBrowser/Emby.TV.Native.git', 'github.com/wwx0wwx/one-movies-for-ai'),
            ('github.com/MediaBrowser/embymc.git', 'github.com/wwx0wwx/one-movies-for-ai'),
            ('mediabrowser.github.io/embytools/ffmpeg-2023.6.25.6.tar.gz', 'github.com/wwx0wwx/one-movies-for-ai'),
        ])
    # doc readme
    p = os.path.join(BUILD, 'usr/share/doc/onemovies-server/README.OneMovies.md')
    if os.path.exists(p):
        open(p, 'w', encoding='utf-8').write(f'''# OneMovies Server {VERSION}

OneMovies Server is a self-contained media server distribution.
This release is based on the Emby-compatible 4.10.3.0 core and includes the local compatibility update.
The public API version remains `4.10.3.0` for client and plugin compatibility.

Install path: `/opt/onemovies`
Data path: `/var/lib/onemovies`
Service: `onemovies`
Web UI: `http://SERVER_IP:8096`

Branding: OneMovies. Internal compatibility facades retain the old assembly names for third-party plugins.
Languages: Chinese (zh-CN, zh-TW, zh-HK), English (en-US, en-GB), Japanese (ja).
''')
    # changelog
    p = os.path.join(BUILD, 'usr/share/doc/onemovies-server/changelog.gz')
    if os.path.exists(p):
        text = f'''onemovies-server ({VERSION}) stable; urgency=low

  * OneMovies Server {VERSION} release.
  * Full OneMovies branding, plugin compatibility facades, reduced languages.

 -- OneMovies <wwx0wwx@users.noreply.github.com>  Thu, 25 Dec 2026 00:00:00 +0000
'''
        with gzip.open(p, 'wb') as f: f.write(text.encode())
    # DEBIAN control
    debian = os.path.join(BUILD, 'DEBIAN')
    if os.path.exists(debian): shutil.rmtree(debian)
    shutil.copytree(
        os.path.join(ROOT, 'work/control'),
        debian,
        symlinks=True,
        ignore=shutil.ignore_patterns('init.d'),
    )
    ctrl = os.path.join(debian, 'control')
    text = open(ctrl, encoding='utf-8').read()
    text = re.sub(r'^Version: .*$', f'Version: {VERSION}', text, flags=re.M)
    # installed size
    total = 0
    for root, dirs, files in os.walk(BUILD):
        if os.path.abspath(root).startswith(os.path.abspath(debian)): continue
        for f in files:
            try: total += os.lstat(os.path.join(root, f)).st_size
            except: pass
    text = re.sub(r'^Installed-Size: .*$', f'Installed-Size: {total // 1024}', text, flags=re.M)
    open(ctrl, 'w', encoding='utf-8').write(text)
    # md5sums
    md5lines = []
    for root, dirs, files in os.walk(BUILD):
        if os.path.abspath(root).startswith(os.path.abspath(debian)): continue
        for f in sorted(files):
            p = os.path.join(root, f)
            rel = os.path.relpath(p, BUILD)
            h = hashlib.md5(open(p, 'rb').read()).hexdigest()
            md5lines.append(f'{h}  {rel}')
    open(os.path.join(debian, 'md5sums'), 'w').write('\n'.join(sorted(md5lines)) + '\n')
    # build
    out = os.path.join(DIST, PKG)
    if os.path.exists(out): os.remove(out)
    subprocess.check_call(['dpkg-deb', '--build', BUILD, out])
    print('built', out, os.path.getsize(out))

if __name__ == '__main__':
    build()
