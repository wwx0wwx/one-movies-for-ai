import os, shutil, json, re, sys, subprocess

ROOT = os.environ.get('ONEMOVIES_BUILD_ROOT', '/home/onemovies-rebrand')
LOGO = os.environ.get('ONEMOVIES_LOGO', '/home/logo_a.svg')
SRC_SYS = os.path.join(ROOT, 'work/data/opt/onemovies/system')
REBRANDED = os.path.join(ROOT, 'work/rebranded/system')
OUT_ROOT = os.path.join(ROOT, 'work/build/opt/onemovies')
OUT_SYS = os.path.join(OUT_ROOT, 'system')

def build_system():
    if os.path.exists(OUT_ROOT):
        shutil.rmtree(OUT_ROOT)
    os.makedirs(OUT_ROOT)
    shutil.copytree(SRC_SYS, OUT_SYS)
    # overlay rewritten DLLs
    for root, dirs, files in os.walk(REBRANDED):
        rel = os.path.relpath(root, REBRANDED)
        for f in files:
            if f.endswith('.dll'):
                os.makedirs(os.path.join(OUT_SYS, rel), exist_ok=True)
                shutil.copy2(os.path.join(root, f), os.path.join(OUT_SYS, rel, f))
    # remove old plugin DLLs whose renamed counterpart exists
    plug = os.path.join(OUT_SYS, 'plugins')
    for f in list(os.listdir(plug)):
        if f.startswith('Emby') and f.endswith('.dll'):
            new = 'OneMovies' + f[4:]
            if f.startswith('EmbyGuideData'):
                new = 'OneMoviesGuideData.dll'
            if os.path.exists(os.path.join(plug, new)):
                os.remove(os.path.join(plug, f))
    # remove old satellite dlls
    for root, dirs, files in os.walk(OUT_SYS):
        for f in files:
            if f == 'Emby.Resources.resources.dll':
                os.remove(os.path.join(root, f))
    # remove .orig
    for root, dirs, files in os.walk(OUT_SYS):
        for f in files:
            if f.endswith('.orig'):
                os.remove(os.path.join(root, f))
    # patch apphost
    app = os.path.join(OUT_SYS, 'EmbyServer')
    if os.path.exists(app):
        d = bytearray(open(app, 'rb').read())
        i = d.find(b'EmbyServer.dll')
        new = b'OneMoviesServer.dll'
        d[i:i+len(new)] = new
        d[i+len(new)] = 0
        open(os.path.join(OUT_SYS, 'OneMoviesServer'), 'wb').write(d)
        os.chmod(os.path.join(OUT_SYS, 'OneMoviesServer'), 0o755)
        os.remove(app)
    # deps/runtimeconfig
    for old, new in [('EmbyServer.deps.json', 'OneMoviesServer.deps.json'), ('EmbyServer.runtimeconfig.json', 'OneMoviesServer.runtimeconfig.json')]:
        p = os.path.join(OUT_SYS, old)
        if os.path.exists(p):
            if old.endswith('.json'):
                txt = open(p, encoding='utf-8-sig').read()
                txt = txt.replace('EmbyServer', 'OneMoviesServer').replace('Emby.', 'OneMovies.').replace('MediaBrowser.', 'OneMovies.').replace('EmbyGuideData', 'OneMoviesGuideData')
                open(os.path.join(OUT_SYS, new), 'w', encoding='utf-8').write(txt)
                os.remove(p)
    # add facade entries to deps.json
    deps_path = os.path.join(OUT_SYS, 'OneMoviesServer.deps.json')
    d = json.load(open(deps_path, encoding='utf-8-sig'))
    t = d['targets']['.NETCoreApp,Version=v8.0/linux-x64']
    app = t['OneMoviesServer/4.10.3.0']
    for f in sorted(os.listdir(OUT_SYS)):
        if f.endswith('.dll') and (f.startswith('Emby') or f.startswith('MediaBrowser')):
            old = f[:-4]
            new = old.replace('EmbyServer', 'OneMoviesServer').replace('Emby', 'OneMovies').replace('MediaBrowser', 'OneMovies')
            if os.path.exists(os.path.join(OUT_SYS, new + '.dll')):
                key = f'{old}/4.10.3.0'
                t[key] = {'dependencies': {new: '4.10.3'}, 'runtime': {f: {'assemblyVersion': '4.10.3.0', 'fileVersion': '4.10.3.0'}}}
                d['libraries'][key] = {'type': 'reference', 'serviceable': False, 'sha512': ''}
                app['dependencies'][old] = '4.10.3.0'
    # Normalize dependency paths to the flattened runtime layout.
    for target in d.get('targets', {}).values():
        for library in target.values():
            runtime = library.get('runtime')
            if not isinstance(runtime, dict):
                continue
            for path in list(runtime):
                base = os.path.basename(path)
                if base != path and os.path.exists(os.path.join(OUT_SYS, base)):
                    runtime[base] = runtime.pop(path)
    json.dump(d, open(deps_path, 'w', encoding='utf-8'), indent=2)
    # web processing
    subprocess.check_call(['python3', os.path.join(ROOT, 'tools/process_web.py'), OUT_SYS])
    # logos
    subprocess.check_call([
        '/home/onemovies-rebrand/.dotnet/dotnet',
        os.path.join(ROOT, 'tools/LogoGenSvg/bin/Release/net8.0/LogoGenSvg.dll'),
        OUT_SYS,
        LOGO,
    ])
    plugin_assets = os.path.join(ROOT, 'tools/PluginAssets/bin/Release/net8.0/PluginAssets.dll')
    if os.path.exists(plugin_assets):
        subprocess.check_call([
            '/home/onemovies-rebrand/.dotnet/dotnet',
            plugin_assets,
            OUT_SYS,
            LOGO,
        ])
    print('built system at', OUT_SYS)

if __name__ == '__main__':
    build_system()
