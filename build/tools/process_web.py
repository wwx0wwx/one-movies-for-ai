import os, re, json, sys, shutil

KEEP_CULTURES = {'zh-CN','zh-TW','zh-HK','en-US','en-GB','ja'}
KEEP_SATELLITE = {'zh-CN','zh-TW','zh-HK','en-GB','ja'}
REPO_ROOT = 'https://github.com/wwx0wwx/one-movies-for-ai'
REPO_ISSUES = REPO_ROOT + '/issues'
OCR_BASE = 'https://github.com/tesseract-ocr/tessdata_fast/raw/main/'

URL_MAP = [
    ("https://emby.media/community/index.php?/forum/47-developer-api", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/community/index.php?/forum/101-testing-area", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/community/index.php?/topic/5727-join-our-translation-team/", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/community/index.php?/topic/81404-ssl-made-easy", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/community/index.php?/topic/81799-firefox-android-cannot-swipe-scroll-on-any-listing-page", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/community", "https://github.com/wwx0wwx/one-movies-for-ai/issues"),
    ("https://emby.media/support/articles/Movie-Naming.html", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/support/articles/Hosting-Settings.html", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/premiere", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/terms", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/privacy", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/connect", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/pin", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media/download", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://emby.media", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("http://emby.media", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("//emby.media", "//github.com/wwx0wwx/one-movies-for-ai"),
    ("https://support.emby.media", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://dev.emby.media", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://betadev.emby.media", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://swagger.emby.media", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://app.emby.media", "https://app.onemovies.invalid"),
    ("http://app.emby.media", "http://app.onemovies.invalid"),
    ("https://connect.emby.media", "https://connect.onemovies.invalid"),
    ("http://connect.emby.media", "http://connect.onemovies.invalid"),
    ("//connect.emby.media", "//connect.onemovies.invalid"),
    ("https://mb3admin.com", "https://mb3admin.onemovies.invalid"),
    ("http://mb3admin.com", "http://mb3admin.onemovies.invalid"),
    ("https://github.com/MediaBrowser/Emby.SDK", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("https://github.com/MediaBrowser/Emby", "https://github.com/wwx0wwx/one-movies-for-ai"),
    ("github.com/MediaBrowser", "github.com/wwx0wwx/one-movies-for-ai"),
    ("www.emby.media", "github.com/wwx0wwx/one-movies-for-ai"),
    ("emby.media", "github.com/wwx0wwx/one-movies-for-ai"),
]

def rename_text(s):
    for a,b in URL_MAP:
        s = s.replace(a,b)
    s = s.replace('MediaBrowser','OneMovies').replace('mediabrowser','onemovies')
    s = s.replace('EmbyServer','OneMoviesServer')
    s = s.replace('Emby','OneMovies').replace('emby','onemovies').replace('EMBY','ONEMOVIES')
    s = s.replace('https://github.com/wwx0wwx/one-movies-for-ai.Resources/raw/master/images/devices/', 'images/devices/')
    s = s.replace('https://github.com/wwx0wwx/one-movies-for-ai.Releases/raw/master/ocrdata/', OCR_BASE)
    s = re.sub(r'https://github\.com/wwx0wwx/one-movies-for-ai/issues/index\.php[^\s"\'<>)]*', REPO_ISSUES, s)
    s = re.sub(r'https://github\.com/wwx0wwx/one-movies-for-ai/(?:doc|reference|wiki|Wiki|support|onemovies-for-|one-movies-for-ai-ext\.html)[^\s"\'<>)]*', REPO_ROOT, s)
    s = re.sub(r'https://github\.com/wwx0wwx/one-movies-for-ai-ext\.html[^\s"\'<>)]*', REPO_ROOT, s)
    s = re.sub(r'https://github\.com/wwx0wwx/one-movies-for-ai\.(?:Resources|Releases)[^\s"\'<>)]*', REPO_ROOT, s)
    return s

def process_text_file(path):
    data = open(path,'rb').read()
    bom = data.startswith(b'\xef\xbb\xbf')
    try:
        text = data[3:].decode('utf-8') if bom else data.decode('utf-8')
        enc = 'utf-8'
    except UnicodeDecodeError:
        text = data.decode('latin-1')
        enc = 'latin-1'
        bom = False
    new = rename_text(text)
    out = new.encode(enc)
    if bom: out = b'\xef\xbb\xbf' + out
    if out != data:
        open(path,'wb').write(out)

def rename_paths(root):
    # rename files and dirs containing emby, deepest first
    for dirpath, dirnames, filenames in os.walk(root, topdown=False):
        for name in filenames + dirnames:
            if 'emby' in name.lower():
                new = name.replace('emby','onemovies').replace('Emby','OneMovies')
                src = os.path.join(dirpath, name)
                dst = os.path.join(dirpath, new)
                if src != dst and not os.path.exists(dst):
                    os.rename(src, dst)

def process_web(system_dir):
    web = os.path.join(system_dir, 'dashboard-ui')
    # 1. rename paths first so content references match
    rename_paths(web)
    # 2. text replacement
    text_exts = {'.js','.html','.css','.json','.svg','.md','.txt','.xml'}
    for dirpath, dirnames, filenames in os.walk(web):
        for fn in filenames:
            if os.path.splitext(fn)[1].lower() in text_exts:
                process_text_file(os.path.join(dirpath, fn))
    # The dashboard's device-registration check normally posts to the external
    # mb3admin service. OneMovies grants those rights on the server, so complete
    # the client-side check locally instead of contacting the neutralized domain.
    connection_manager = os.path.join(
        web, 'modules', 'onemovies-apiclient', 'connectionmanager.js'
    )
    if os.path.exists(connection_manager):
        s = open(connection_manager, encoding='utf-8-sig').read()
        needle = 'ConnectionManager.prototype.getRegistrationInfo=function(feature,apiClient,options,signal){'
        if needle in s:
            s = s.replace(needle, needle + 'return Promise.resolve();', 1)
            open(connection_manager, 'w', encoding='utf-8-sig').write(s)
    # Point the dashboard API link at the local OpenAPI document.
    dash = os.path.join(web, 'dashboard', 'dashboard.js')
    if os.path.exists(dash):
        s = open(dash, encoding='utf-8-sig').read()
        s = s.replace(
            'var swaggerUrl="https://github.com/wwx0wwx/one-movies-for-ai";swaggerUrl=(swaggerUrl+="?api_key="+apiClient.accessToken())+"&url="+encodeURIComponent(apiClient.getUrl("openapi",{serverUrl:apiClient.serverAddress()}))',
            'var swaggerUrl=apiClient.getUrl("swagger")',
        )
        open(dash, 'w', encoding='utf-8-sig').write(s)
    # The client download links no longer point at upstream Emby apps.
    wizard = os.path.join(web, 'wizard', 'wizardfinish.html')
    if os.path.exists(wizard):
        s = open(wizard, encoding='utf-8-sig').read()
        s = re.sub(
            r'href="https://(?:www\.amazon\.com/OneMovies-for-Android|play\.google\.com/store/apps/details\?id=com\.mb\.android|itunes\.apple\.com/us/app/onemovies|channelstore\.roku\.com/details/44191/onemovies|apps\.microsoft\.com/detail/9NBLGGH4T70L)[^"]*"',
            f'href="{REPO_ROOT}"',
            s,
        )
        open(wizard, 'w', encoding='utf-8-sig').write(s)
    # 3. language filtering
    for sub in ['strings', os.path.join('modules','common','strings')]:
        d = os.path.join(web, sub)
        if os.path.isdir(d):
            for fn in os.listdir(d):
                if fn.endswith('.json') and fn[:-5] not in KEEP_CULTURES:
                    os.remove(os.path.join(d, fn))
    # 4. custom index.html / manifest.json edits
    idx = os.path.join(web,'index.html')
    if os.path.exists(idx):
        s = open(idx,encoding='utf-8-sig').read()
        s = re.sub(r'\s*<meta name="apple-itunes-app"[^>]*>', '', s)
        s = re.sub(r'\s*<meta property="fb:app_id"[^>]*>', '', s)
        s = s.replace('content="Energize your media."','content="Your media, your way."')
        alias_script = '''    <script>
    (function(){
      var names=['button','carousel','checkbox','collapse','dialogclosebutton','downloadbutton','endsat','input','itemrefreshindicator','itemscontainer','linkbutton','multilineselect','playstatebutton','premierecontainer','progressbar','progressring','radio','ratingbutton','scrollbuttons','scroller','sectiontitle','select','slider','tabs','textarea','toggle'];
      if (window.customElements) names.forEach(function(n){ customElements.whenDefined('onemovies-'+n).then(function(){ try { if(!customElements.get('emby-'+n)) customElements.define('emby-'+n, customElements.get('onemovies-'+n)); } catch(e){} }); });
    })();
    </script>
'''
        if 'customElements.whenDefined' not in s:
            s = s.replace('    <script src="apploader.js" defer></script>', alias_script + '    <script src="apploader.js" defer></script>')
        open(idx,'w',encoding='utf-8-sig').write(s)
        apploader = os.path.join(web,'apploader.js')
        if os.path.exists(apploader):
            a = open(apploader,encoding='utf-8-sig').read()
            a = a.replace('globalThis.OneMovies={};', 'globalThis.OneMovies={};globalThis.Emby=globalThis.OneMovies;', 1)
            open(apploader,'w',encoding='utf-8-sig').write(a)
    man = os.path.join(web,'manifest.json')
    if os.path.exists(man):
        d = json.load(open(man,encoding='utf-8-sig'))
        d['name'] = 'OneMovies'
        d['short_name'] = 'OneMovies'
        d['description'] = 'OneMovies Server'
        d.pop('related_applications', None)
        json.dump(d, open(man,'w',encoding='utf-8-sig'), ensure_ascii=False, indent=2)
    # 4b. filter language options in appgeneral.html
    gen = os.path.join(web, 'settings', 'appgeneral.html')
    if os.path.exists(gen):
        data = open(gen,'rb').read()
        try:
            text = data.decode('utf-8-sig'); enc='utf-8-sig'
        except UnicodeDecodeError:
            text = data.decode('latin-1'); enc='latin-1'
        def opt_filter(m):
            val = m.group(1)
            if re.fullmatch(r'[a-z]{2}(?:-[A-Za-z0-9]+)?', val) and val not in KEEP_CULTURES:
                return ''
            return m.group(0)
        text = re.sub(r'<option value="([^"]+)">[^<]*</option>', opt_filter, text)
        open(gen,'wb').write(text.encode(enc))
    # 5. traystrings
    tray = os.path.join(system_dir,'traystrings')
    if os.path.isdir(tray):
        for fn in os.listdir(tray):
            p = os.path.join(tray,fn)
            if fn.endswith('.json'):
                if fn[:-5] not in KEEP_CULTURES:
                    os.remove(p)
                else:
                    process_text_file(p)
    # 6. satellite dirs: keep only selected cultures
    for name in os.listdir(system_dir):
        p = os.path.join(system_dir,name)
        if os.path.isdir(p) and name not in {'plugins','dashboard-ui','traystrings'}:
            if name not in KEEP_SATELLITE:
                shutil.rmtree(p)
    print('web processed:', system_dir)

if __name__ == '__main__':
    process_web(sys.argv[1])
