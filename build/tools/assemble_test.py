import os, shutil, sys
src_sys='work/data/opt/onemovies/system'
rebranded='work/test-system'
run_root='work/test-root'
run=os.path.join(run_root,'system')
if os.path.exists(run_root): shutil.rmtree(run_root)
os.makedirs(run_root)
shutil.copytree(src_sys, run)
# overlay rewritten DLLs
for root, dirs, files in os.walk(rebranded):
    rel=os.path.relpath(root,rebranded)
    for f in files:
        if f.endswith('.dll'):
            os.makedirs(os.path.join(run,rel),exist_ok=True)
            shutil.copy2(os.path.join(root,f), os.path.join(run,rel,f))
# remove old plugin DLLs whose renamed counterpart exists
plug=os.path.join(run,'plugins')
for f in list(os.listdir(plug)):
    if f.startswith('Emby') and f.endswith('.dll'):
        new=('OneMovies'+f[4:])
        if f.startswith('EmbyGuideData'): new='OneMoviesGuideData.dll'
        if os.path.exists(os.path.join(plug,new)):
            os.remove(os.path.join(plug,f))
# remove old satellite dll
for root,dirs,files in os.walk(run):
    for f in files:
        if f=='Emby.Resources.resources.dll':
            os.remove(os.path.join(root,f))
# remove .orig
for root,dirs,files in os.walk(run):
    for f in files:
        if f.endswith('.orig'): os.remove(os.path.join(root,f))
# apphost
app=os.path.join(run,'EmbyServer')
if os.path.exists(app):
    d=bytearray(open(app,'rb').read())
    i=d.find(b'EmbyServer.dll')
    new=b'OneMoviesServer.dll'
    d[i:i+len(new)]=new
    d[i+len(new)]=0
    open(os.path.join(run,'OneMoviesServer'),'wb').write(d)
    os.chmod(os.path.join(run,'OneMoviesServer'),0o755)
    os.remove(app)
# deps/runtimeconfig
for old,new in [('EmbyServer.deps.json','OneMoviesServer.deps.json'),('EmbyServer.runtimeconfig.json','OneMoviesServer.runtimeconfig.json')]:
    p=os.path.join(run,old)
    if os.path.exists(p):
        if old.endswith('.json'):
            txt=open(p,encoding='utf-8-sig').read()
            txt=txt.replace('EmbyServer','OneMoviesServer').replace('Emby.','OneMovies.').replace('MediaBrowser.','OneMovies.').replace('EmbyGuideData','OneMoviesGuideData')
            open(os.path.join(run,new),'w',encoding='utf-8').write(txt)
            os.remove(p)
# add facade entries to deps.json
import json
deps_path=os.path.join(run,'OneMoviesServer.deps.json')
if os.path.exists(deps_path):
    d=json.load(open(deps_path,encoding='utf-8-sig'))
    t=d['targets']['.NETCoreApp,Version=v8.0/linux-x64']
    app=t['OneMoviesServer/4.10.3.0']
    for f in sorted(os.listdir(run)):
        if f.endswith('.dll') and (f.startswith('Emby') or f.startswith('MediaBrowser')):
            old=f[:-4]
            new=old.replace('EmbyServer','OneMoviesServer').replace('Emby','OneMovies').replace('MediaBrowser','OneMovies')
            if os.path.exists(os.path.join(run,new+'.dll')):
                key=f'{old}/4.10.3.0'
                t[key]={'dependencies':{new:'4.10.3'},'runtime':{f:{'assemblyVersion':'4.10.3.0','fileVersion':'4.10.3.0'}}}
                d['libraries'][key]={'type':'reference','serviceable':False,'sha512':''}
                app['dependencies'][old]='4.10.3.0'
    json.dump(d,open(deps_path,'w',encoding='utf-8'),indent=2)
for name,target in [('lib','lib'),('bin','bin'),('etc','etc'),('share','share')]:
    os.symlink(os.path.abspath(os.path.join(src_sys,'..',target)), os.path.join(run_root,name))
print('assembled',run_root)
