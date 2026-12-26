import os, json, tarfile, shutil, hashlib, gzip, io, subprocess, datetime

ROOT = os.environ.get('ONEMOVIES_BUILD_ROOT', '/home/onemovies-rebrand')
OCI_SRC = os.path.join(ROOT, 'work/docker')
ROOTFS = os.path.join(ROOT, 'work/docker-rootfs')
BUILD_APP = os.path.join(ROOT, 'work/build/opt/onemovies')
OUT_DIR = os.path.join(ROOT, 'work/docker-new')
DIST = os.path.join(ROOT, 'dist')
PACKAGE_VERSION = '4.10.3.0+onemovies3'
VERSION = '4.10.3.0-onemovies3'
TAG = f'onemovies-server:{VERSION}'
OUT_TAR = os.path.join(DIST, f'onemovies-server-docker-{VERSION}-amd64.tar.gz')

def flatten():
    config_backup = os.path.join(ROOT, 'work/docker-config-backup')
    if os.path.exists(config_backup):
        shutil.rmtree(config_backup)
    old_config = os.path.join(ROOTFS, 'config')
    if os.path.isdir(old_config):
        shutil.copytree(old_config, config_backup, symlinks=True)
    if os.path.exists(ROOTFS): shutil.rmtree(ROOTFS)
    os.makedirs(ROOTFS)
    idx = json.load(open(os.path.join(OCI_SRC, 'index.json')))
    man = json.load(open(os.path.join(OCI_SRC, 'blobs/sha256', idx['manifests'][0]['digest'].split(':')[1])))
    for layer in man['layers']:
        p = os.path.join(OCI_SRC, 'blobs/sha256', layer['digest'].split(':')[1])
        with tarfile.open(p, 'r:gz') as tf:
            tf.extractall(ROOTFS)
    if os.path.isdir(config_backup):
        shutil.copytree(config_backup, os.path.join(ROOTFS, 'config'), symlinks=True)

def apply_changes():
    # replace /system
    sys_dst = os.path.join(ROOTFS, 'system')
    if os.path.exists(sys_dst): shutil.rmtree(sys_dst)
    shutil.copytree(os.path.join(BUILD_APP, 'system'), sys_dst, symlinks=True)
    # replace lib/share/licenses; merge bin/etc
    for d in ['lib', 'share', 'licenses']:
        src = os.path.join(BUILD_APP, d)
        dst = os.path.join(ROOTFS, d)
        if os.path.exists(dst): shutil.rmtree(dst)
        shutil.copytree(src, dst, symlinks=True)
    for d in ['bin', 'etc']:
        src = os.path.join(BUILD_APP, d)
        dst = os.path.join(ROOTFS, d)
        subprocess.check_call(['cp', '-a', src + '/.', dst + '/'])
    # The Docker layout is rooted at /, unlike the Debian /opt/onemovies layout.
    for name in os.listdir(os.path.join(ROOTFS, 'bin')):
        p = os.path.join(ROOTFS, 'bin', name)
        if not os.path.isfile(p):
            continue
        try:
            s = open(p, encoding='utf-8').read()
        except (UnicodeDecodeError, OSError):
            continue
        if 'APP_DIR=/opt/onemovies' in s:
            open(p, 'w', encoding='utf-8').write(s.replace('APP_DIR=/opt/onemovies', 'APP_DIR=/'))
    # s6 service rename
    s6 = os.path.join(ROOTFS, 'etc/s6-overlay/s6-rc.d')
    old = os.path.join(s6, 'emby-server')
    new = os.path.join(s6, 'onemovies-server')
    if os.path.exists(old):
        if os.path.exists(new): shutil.rmtree(new)
        os.rename(old, new)
    contents = os.path.join(s6, 'user/contents.d')
    if os.path.exists(os.path.join(contents, 'emby-server')):
        os.rename(os.path.join(contents, 'emby-server'), os.path.join(contents, 'onemovies-server'))
    run = os.path.join(new, 'run')
    if os.path.exists(run):
        s = open(run).read().replace('EmbyServer', 'OneMoviesServer')
        s = s.replace(
            'if [ -n "$(uname -a | grep -q synology)" ] || [ "$IGNORE_VAAPI_ENABLED_FLAG" = "true" ]; then',
            'if uname -a | grep -qi synology || [ "$IGNORE_VAAPI_ENABLED_FLAG" = "true" ]; then',
        )
        s = s.replace('exec s6-applyuidgid -U /system/OneMoviesServer', 'cd /\nexec s6-applyuidgid -U /system/OneMoviesServer')
        open(run, 'w').write(s)
    fin = os.path.join(new, 'finish')
    if os.path.exists(fin):
        s = open(fin).read().replace('Emby', 'OneMovies')
        open(fin, 'w').write(s)

def make_layer():
    # tar rootfs
    tar_buf = io.BytesIO()
    with tarfile.open(fileobj=tar_buf, mode='w') as tf:
        for name in sorted(os.listdir(ROOTFS)):
            if name == 'config':
                continue
            tf.add(os.path.join(ROOTFS, name), arcname=name, recursive=True)
    tar_bytes = tar_buf.getvalue()
    diff_id = hashlib.sha256(tar_bytes).hexdigest()
    gz_buf = io.BytesIO()
    with gzip.GzipFile(fileobj=gz_buf, mode='wb', mtime=0) as gf:
        gf.write(tar_bytes)
    gz_bytes = gz_buf.getvalue()
    layer_digest = hashlib.sha256(gz_bytes).hexdigest()
    return gz_bytes, diff_id, layer_digest

def build_oci():
    if os.path.exists(OUT_DIR): shutil.rmtree(OUT_DIR)
    blobs = os.path.join(OUT_DIR, 'blobs/sha256')
    os.makedirs(blobs)
    gz, diff_id, layer_digest = make_layer()
    open(os.path.join(blobs, layer_digest), 'wb').write(gz)
    now = datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ')
    # original config for env/ports
    idx = json.load(open(os.path.join(OCI_SRC, 'index.json')))
    man = json.load(open(os.path.join(OCI_SRC, 'blobs/sha256', idx['manifests'][0]['digest'].split(':')[1])))
    orig_cfg = json.load(open(os.path.join(OCI_SRC, 'blobs/sha256', man['config']['digest'].split(':')[1])))
    cfg = {
        'created': now,
        'architecture': 'amd64',
        'os': 'linux',
        'config': {
            'ExposedPorts': orig_cfg['config'].get('ExposedPorts', {}),
            'Env': orig_cfg['config'].get('Env', []),
            'Entrypoint': orig_cfg['config'].get('Entrypoint', ['/init']),
            'WorkingDir': '/',
            'Healthcheck': {
                'Test': ['CMD-SHELL', 'wget -q -O /dev/null http://127.0.0.1:8096/System/Info/Public || exit 1'],
                'Interval': 30000000000,
                'Timeout': 5000000000,
                'StartPeriod': 60000000000,
                'Retries': 5,
            },
            'Volumes': orig_cfg['config'].get('Volumes', {'/config': {}}),
            'Labels': {
                'maintainer': 'OneMovies <wwx0wwx@users.noreply.github.com>',
                'org.opencontainers.image.source': 'https://github.com/wwx0wwx/one-movies-for-ai',
                'org.opencontainers.image.title': 'OneMovies Server',
                'org.opencontainers.image.version': PACKAGE_VERSION,
                'org.opencontainers.image.description': 'OneMovies Server, based on the Emby-compatible 4.10.3.0 core',
            },
            'StopSignal': 'SIGTERM',
        },
        'rootfs': {'type': 'layers', 'diff_ids': ['sha256:' + diff_id]},
        'history': [{'created': now, 'created_by': f'OneMovies Server {PACKAGE_VERSION}'}],
    }
    cfg_bytes = json.dumps(cfg, separators=(',', ':')).encode()
    cfg_digest = hashlib.sha256(cfg_bytes).hexdigest()
    open(os.path.join(blobs, cfg_digest), 'wb').write(cfg_bytes)
    manifest = {
        'schemaVersion': 2,
        'mediaType': 'application/vnd.oci.image.manifest.v1+json',
        'config': {'mediaType': 'application/vnd.oci.image.config.v1+json', 'digest': 'sha256:' + cfg_digest, 'size': len(cfg_bytes)},
        'layers': [{'mediaType': 'application/vnd.oci.image.layer.v1.tar+gzip', 'digest': 'sha256:' + layer_digest, 'size': len(gz)}],
    }
    man_bytes = json.dumps(manifest, separators=(',', ':')).encode()
    man_digest = hashlib.sha256(man_bytes).hexdigest()
    open(os.path.join(blobs, man_digest), 'wb').write(man_bytes)
    index = {
        'schemaVersion': 2,
        'mediaType': 'application/vnd.oci.image.index.v1+json',
        'manifests': [{
            'mediaType': 'application/vnd.oci.image.manifest.v1+json',
            'digest': 'sha256:' + man_digest,
            'size': len(man_bytes),
            'annotations': {
                'io.containerd.image.name': 'docker.io/library/' + TAG,
                'org.opencontainers.image.ref.name': VERSION,
            },
        }],
    }
    open(os.path.join(OUT_DIR, 'index.json'), 'w').write(json.dumps(index, indent=2))
    open(os.path.join(OUT_DIR, 'oci-layout'), 'w').write('{"imageLayoutVersion":"1.0.0"}')
    legacy = [{'Config': 'blobs/sha256/' + cfg_digest, 'RepoTags': [TAG], 'Layers': ['blobs/sha256/' + layer_digest]}]
    open(os.path.join(OUT_DIR, 'manifest.json'), 'w').write(json.dumps(legacy, indent=2))
    # tar.gz OCI layout
    os.makedirs(DIST, exist_ok=True)
    if os.path.exists(OUT_TAR): os.remove(OUT_TAR)
    with tarfile.open(OUT_TAR, 'w:gz') as tf:
        for name in sorted(os.listdir(OUT_DIR)):
            tf.add(os.path.join(OUT_DIR, name), arcname=name, recursive=True)
    print('built', OUT_TAR, os.path.getsize(OUT_TAR), 'layer', len(gz), 'diff', diff_id)

if __name__ == '__main__':
    flatten()
    apply_changes()
    build_oci()
