using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Resources;
using System.Text;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Program
{
    static readonly string[] KeepCultures = { "zh-CN", "zh-TW", "zh-HK", "en-US", "en-GB", "ja" };
    static readonly HashSet<string> KeepCultureSet = new HashSet<string>(KeepCultures, StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> AllNamespaces = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> AllTypeNames = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> AllResourceNames = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> AllResourcePrefixes = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> AllResourceKeys = new HashSet<string>(StringComparer.Ordinal);
    const string RepoRoot = "https://github.com/wwx0wwx/one-movies-for-ai";
    const string RepoIssues = RepoRoot + "/issues";
    const string PluginsUrl = "https://raw.githubusercontent.com/wwx0wwx/one-movies-for-ai/main/plugins.json";
    const string OcrBase = "https://github.com/tesseract-ocr/tessdata_fast/raw/main/";
    const string CorsHeaders = "X-OneMovies-Token, X-Emby-Token, X-MediaBrowser-Token, X-OneMovies-Client, X-OneMovies-Client-Version, X-OneMovies-Device-Id, X-OneMovies-Device-Name, X-OneMovies-Authorization, X-OneMovies-Language, X-Emby-Client, X-Emby-Client-Version, X-Emby-Device-Id, X-Emby-Device-Name, X-Emby-Authorization, X-Emby-Language";

    static readonly (string from, string to)[] UrlMap = new (string, string)[]
    {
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
        ("https://tmsimg.emby.media", "https://tmsimg.onemovies.invalid"),
        ("http://tmsimg.emby.media", "http://tmsimg.onemovies.invalid"),
        ("tmsimg.emby.media", "tmsimg.onemovies.invalid"),
        ("https://www.mb3admin.com", "https://mb3admin.onemovies.invalid"),
        ("http://www.mb3admin.com", "http://mb3admin.onemovies.invalid"),
        ("www.mb3admin.com", "mb3admin.onemovies.invalid"),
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
        ("mb3admin.com", "mb3admin.onemovies.invalid"),
        ("https://github.com/MediaBrowser/Emby.SDK", "https://github.com/wwx0wwx/one-movies-for-ai"),
        ("https://github.com/MediaBrowser/Emby", "https://github.com/wwx0wwx/one-movies-for-ai"),
        ("github.com/MediaBrowser", "github.com/wwx0wwx/one-movies-for-ai"),
        ("www.emby.media", "github.com/wwx0wwx/one-movies-for-ai"),
        ("emby.media", "github.com/wwx0wwx/one-movies-for-ai"),
    };

    static string Rename(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var special = SpecialRename(s);
        if (!ReferenceEquals(special, s)) return special;
        s = s.Replace("https://github.com/MediaBrowser/Emby.Resources/raw/master/images/devices/", "images/devices/", StringComparison.Ordinal);
        s = s.Replace("https://github.com/MediaBrowser/MediaBrowser.Resources/raw/master/images/devices/", "images/devices/", StringComparison.Ordinal);
        s = s.Replace("https://github.com/MediaBrowser/Emby.Releases/raw/master/ocrdata/", OcrBase, StringComparison.Ordinal);
        s = s.Replace("https://raw.github.com/MediaBrowser/MediaBrowser.Resources/", "https://raw.githubusercontent.com/MediaBrowser/Emby.Resources/", StringComparison.Ordinal);
        foreach (var (from, to) in UrlMap)
        {
            if (s.Contains(from, StringComparison.Ordinal))
                s = s.Replace(from, to, StringComparison.Ordinal);
        }
        s = s.Replace("MediaBrowser", "OneMovies", StringComparison.Ordinal);
        s = s.Replace("mediabrowser", "onemovies", StringComparison.Ordinal);
        s = s.Replace("MEDIABROWSER", "ONEMOVIES", StringComparison.Ordinal);
        s = s.Replace("embyserver", "onemovies", StringComparison.Ordinal);
        s = s.Replace("EmbyServer", "OneMoviesServer", StringComparison.Ordinal);
        s = s.Replace("Emby", "OneMovies", StringComparison.Ordinal);
        s = s.Replace("emby", "onemovies", StringComparison.Ordinal);
        s = s.Replace("EMBY", "ONEMOVIES", StringComparison.Ordinal);
        return FixRepoUrl(s);
    }

    static bool HasBrand(string s) => s != null && (s.Contains("Emby") || s.Contains("MediaBrowser") || s.Contains("emby") || s.Contains("mediabrowser") || s.Contains("mb3admin"));

    static string SpecialRename(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (s == "Emby.Releases") return "one-movies-for-ai";
        if (s == "https://www.mb3admin.com/admin/service/package/retrieveall?includeAllRuntimes=true" ||
            s == "https://mb3admin.com/admin/service/package/retrieveall?includeAllRuntimes=true" ||
            s == "https://www.mb3admin.com/admin/service/EmbyPackages.json" ||
            s == "https://mb3admin.com/admin/service/EmbyPackages.json")
            return PluginsUrl;

        const string oldDevices = "https://github.com/MediaBrowser/Emby.Resources/raw/master/images/devices/";
        if (s.StartsWith(oldDevices, StringComparison.Ordinal))
            return "images/devices/" + s.Substring(oldDevices.Length);
        const string oldMediaBrowserDevices = "https://github.com/MediaBrowser/MediaBrowser.Resources/raw/master/images/devices/";
        if (s.StartsWith(oldMediaBrowserDevices, StringComparison.Ordinal))
            return "images/devices/" + s.Substring(oldMediaBrowserDevices.Length);
        const string oldOcr = "https://github.com/MediaBrowser/Emby.Releases/raw/master/ocrdata/";
        if (s.StartsWith(oldOcr, StringComparison.Ordinal))
            return OcrBase + s.Substring(oldOcr.Length);
        const string newDevices = "https://github.com/wwx0wwx/one-movies-for-ai.Resources/raw/master/images/devices/";
        if (s.StartsWith(newDevices, StringComparison.Ordinal))
            return "images/devices/" + s.Substring(newDevices.Length);
        const string newOcr = "https://github.com/wwx0wwx/one-movies-for-ai.Releases/raw/master/ocrdata/";
        if (s.StartsWith(newOcr, StringComparison.Ordinal))
            return OcrBase + s.Substring(newOcr.Length);
        const string originalStudio = "raw.github.com/MediaBrowser/Emby.Resources/";
        if (s.StartsWith(originalStudio, StringComparison.Ordinal))
            return "raw.githubusercontent.com/MediaBrowser/Emby.Resources/" + s.Substring(originalStudio.Length);
        const string originalMediaBrowserStudio = "https://raw.github.com/MediaBrowser/MediaBrowser.Resources/";
        if (s.StartsWith(originalMediaBrowserStudio, StringComparison.Ordinal))
            return "https://raw.githubusercontent.com/MediaBrowser/Emby.Resources/" + s.Substring(originalMediaBrowserStudio.Length);
        const string oldStudio = "raw.github.com/wwx0wwx/one-movies-for-ai/OneMovies.Resources/";
        if (s.StartsWith(oldStudio, StringComparison.Ordinal))
            return "raw.githubusercontent.com/MediaBrowser/Emby.Resources/" + s.Substring(oldStudio.Length);
        return s;
    }

    static string FixRepoUrl(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        s = Regex.Replace(s, @"https://github\.com/wwx0wwx/one-movies-for-ai/issues/index\.php[^\s""'<>)]*", RepoIssues);
        s = Regex.Replace(s, @"https://github\.com/wwx0wwx/one-movies-for-ai/(?:doc|reference|wiki|Wiki|support|onemovies-for-|one-movies-for-ai-ext\.html)[^\s""'<>)]*", RepoRoot);
        s = Regex.Replace(s, @"https://github\.com/wwx0wwx/one-movies-for-ai-ext\.html[^\s""'<>)]*", RepoRoot);
        s = Regex.Replace(s, @"https://github\.com/wwx0wwx/one-movies-for-ai\.(?:Resources|Releases)[^\s""'<>)]*", RepoRoot);
        s = Regex.Replace(s, @"//(?:dev|betadev)\.github\.com/wwx0wwx/one-movies-for-ai[^\s""'<>)]*", RepoRoot);
        return s;
    }

    static bool IsResourceNameString(string s)
    {
        return AllResourceNames.Contains(s) || AllResourcePrefixes.Contains(s);
    }

    static bool IsProtectedTypeString(string s)
    {
        if (AllTypeNames.Contains(s)) return true;
        var comma = s.IndexOf(',');
        if (comma > 0 && AllTypeNames.Contains(s.Substring(0, comma).Trim())) return true;
        if (AllNamespaces.Contains(s)) return true;
        if (s.EndsWith(".", StringComparison.Ordinal))
        {
            var t = s.TrimEnd('.');
            if (AllNamespaces.Contains(t)) return true;
            foreach (var ns in AllNamespaces)
                if (ns.StartsWith(s, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    static string SmartRename(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var special = SpecialRename(s);
        if (!ReferenceEquals(special, s)) return special;
        if (!HasBrand(s)) return s;
        if (IsResourceNameString(s)) return s;
        if (AllResourceKeys.Contains(s)) return Rename(s);
        if (IsProtectedTypeString(s)) return s;
        return Rename(s);
    }

    static string RenameAssemblyName(string name)
    {
        if (name == "EmbyServer") return "OneMoviesServer";
        if (name.StartsWith("Emby", StringComparison.Ordinal)) return "OneMovies" + name.Substring(4);
        if (name.StartsWith("MediaBrowser", StringComparison.Ordinal)) return "OneMovies" + name.Substring(12);
        return name;
    }

    static void Main(string[] args)
    {
        if (args.Length < 2) { Console.WriteLine("usage: rebrand <srcDir> <dstDir>"); return; }
        var srcDir = Path.GetFullPath(args[0]);
        var dstDir = Path.GetFullPath(args[1]);
        RebrandDirectory(srcDir, dstDir);
    }

    static void RebrandDirectory(string srcDir, string dstDir)
    {
        Directory.CreateDirectory(dstDir);
        var dlls = Directory.GetFiles(srcDir, "*.dll", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith(".orig", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f).ToList();
        Console.WriteLine($"Found {dlls.Count} DLLs under {srcDir}");
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var oldToPaths = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var topLevelOld = new List<(string oldName, string newName, string oldPath)>();
        foreach (var f in dlls)
        {
            try
            {
                using var asm = AssemblyDefinition.ReadAssembly(f, new ReaderParameters { ReadSymbols = false });
                var oldName = asm.Name.Name;
                if (!oldToPaths.TryGetValue(oldName, out var plist)) { plist = new List<string>(); oldToPaths[oldName] = plist; }
                plist.Add(f);
                var newName = RenameAssemblyName(oldName);
                if (oldName != newName)
                {
                    map[oldName] = newName;
                    if (Path.GetDirectoryName(f) == srcDir)
                        topLevelOld.Add((oldName, newName, f));
                }
            }
            catch (Exception ex) { Console.WriteLine($"  read map ERR {f}: {ex.Message}"); }
        }
        Console.WriteLine($"Assembly name map: {map.Count}");
        foreach (var kv in map.OrderBy(k => k.Key)) Console.WriteLine($"  {kv.Key} -> {kv.Value}");

        // Collect global names for smart string protection
        foreach (var f in dlls)
        {
            try
            {
                using var asm = AssemblyDefinition.ReadAssembly(f, new ReaderParameters { ReadSymbols = false });
                foreach (var t in asm.MainModule.GetTypes())
                {
                    if (!string.IsNullOrEmpty(t.Namespace)) AllNamespaces.Add(t.Namespace);
                    if (t.FullName != null)
                    {
                        AllTypeNames.Add(t.FullName);
                        AllTypeNames.Add(t.FullName.Replace('/', '+'));
                    }
                }
                foreach (var r in asm.MainModule.Resources)
                {
                    AllResourceNames.Add(r.Name);
                    if (r.Name.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
                    {
                        var baseName = r.Name.Substring(0, r.Name.Length - ".resources".Length);
                        AllResourceNames.Add(baseName);
                        var m = Regex.Match(baseName, @"^(.*)\.[A-Za-z]{2,3}(?:-[A-Za-z0-9]+)*$");
                        if (m.Success) AllResourceNames.Add(m.Groups[1].Value);
                    }
                    for (int i = 0; i < r.Name.Length; i++)
                        if (r.Name[i] == '.') AllResourcePrefixes.Add(r.Name.Substring(0, i + 1));
                    if (r is EmbeddedResource er && r.Name.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            using var rs = er.GetResourceStream();
                            using var rr = new ResourceReader(rs);
                            foreach (DictionaryEntry e in rr)
                                if (e.Key is string k) AllResourceKeys.Add(k);
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }
        Console.WriteLine($"Global names: ns={AllNamespaces.Count} types={AllTypeNames.Count} res={AllResourceNames.Count} keys={AllResourceKeys.Count}");

        var order = new List<string>();
        var state = new Dictionary<string, int>();
        void Visit(string n)
        {
            if (!oldToPaths.ContainsKey(n)) return;
            if (state.TryGetValue(n, out var st) && st != 0) return;
            state[n] = 1;
            try
            {
                using var asm = AssemblyDefinition.ReadAssembly(oldToPaths[n][0], new ReaderParameters { ReadSymbols = false });
                foreach (var r in asm.MainModule.AssemblyReferences)
                    if (oldToPaths.ContainsKey(r.Name)) Visit(r.Name);
            }
            catch { }
            state[n] = 2;
            order.Add(n);
        }
        foreach (var n in oldToPaths.Keys.OrderBy(x => x)) Visit(n);

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(srcDir);
        resolver.AddSearchDirectory(Path.Combine(srcDir, "plugins"));
        resolver.AddSearchDirectory(dstDir);
        resolver.AddSearchDirectory(Path.Combine(dstDir, "plugins"));
        foreach (var d in Directory.GetDirectories(srcDir)) resolver.AddSearchDirectory(d);
        foreach (var d in Directory.GetDirectories(dstDir)) resolver.AddSearchDirectory(d);

        int ok = 0, fail = 0;
        foreach (var oldAsmName in order)
        {
            foreach (var f in oldToPaths[oldAsmName])
            {
                try
                {
                    var asm = AssemblyDefinition.ReadAssembly(f, new ReaderParameters { AssemblyResolver = resolver, ReadSymbols = false });
                    var newAsmName = RenameAssemblyName(oldAsmName);
                    bool needs = oldAsmName != newAsmName || oldAsmName == "SQLitePCL.pretty" || asm.MainModule.AssemblyReferences.Any(r => map.ContainsKey(r.Name));
                    if (!needs) { asm.Dispose(); continue; }
                    RewriteAssembly(asm, map);
                    var relDir = Path.GetRelativePath(srcDir, Path.GetDirectoryName(f)!);
                    var outDir = Path.Combine(dstDir, relDir);
                    Directory.CreateDirectory(outDir);
                    var outPath = Path.Combine(outDir, newAsmName + ".dll");
                    asm.Write(outPath);
                    asm.Dispose();
                    ok++;
                }
                catch (Exception ex) { fail++; Console.WriteLine($"  REWRITE ERR {f}: {ex}"); }
            }
        }
        Console.WriteLine($"Rewritten {ok}, failed {fail}");

        foreach (var (oldName, newName, oldPath) in topLevelOld)
        {
            try
            {
                var newPath = Path.Combine(dstDir, newName + ".dll");
                if (!File.Exists(newPath)) { Console.WriteLine($"  facade skip (missing new) {oldName}"); continue; }
                GenerateFacade(dstDir, oldName, newName, newPath);
            }
            catch (Exception ex) { Console.WriteLine($"  FACADE ERR {oldName}: {ex}"); }
        }
        Console.WriteLine("Done.");
    }

    static void RewriteAssembly(AssemblyDefinition asm, Dictionary<string, string> map)
    {
        var mod = asm.MainModule;
        var oldAsmName = asm.Name.Name;
        var newAsmName = RenameAssemblyName(oldAsmName);
        asm.Name.Name = newAsmName;
        mod.Name = newAsmName + ".dll";

        foreach (var r in mod.AssemblyReferences)
        {
            if (map.TryGetValue(r.Name, out var nn)) r.Name = nn;
        }

        // Keep public type names/namespaces unchanged for TypeForwardedTo facade compatibility.

        foreach (var t in mod.GetTypes())
        {
            foreach (var m in t.Methods)
                if (m.IsPrivate && HasBrand(m.Name))
                {
                    if (m.Name == "NormalizeEmbyRoutePath") m.Name = "NormalizeLegacyRoutePath";
                    else if (m.Name == "NormalizeMediaBrowserRoutePath") m.Name = "NormalizeOneMoviesRoutePath";
                    else if (m.Name == "DoubleNormalizeEmbyRoutePath") m.Name = "DoubleNormalizeLegacyRoutePath";
                    else if (m.Name == "DoubleNormalizeMediaBrowserRoutePath") m.Name = "DoubleNormalizeOneMoviesRoutePath";
                    else m.Name = Rename(m.Name);
                }
            foreach (var fld in t.Fields)
                if (fld.IsPrivate && HasBrand(fld.Name)) fld.Name = Rename(fld.Name);
            foreach (var p in t.Properties)
            {
                bool priv = (p.GetMethod?.IsPrivate ?? true) && (p.SetMethod?.IsPrivate ?? true);
                if (priv && HasBrand(p.Name)) p.Name = Rename(p.Name);
            }
            foreach (var ev in t.Events)
            {
                bool priv = (ev.AddMethod?.IsPrivate ?? true) && (ev.RemoveMethod?.IsPrivate ?? true);
                if (priv && HasBrand(ev.Name)) ev.Name = Rename(ev.Name);
            }
        }

        foreach (var t in mod.GetTypes())
        {
            foreach (var fld in t.Fields)
                if (fld.HasConstant && fld.Constant is string cs && HasBrand(cs))
                    fld.Constant = SmartRename(cs);
            foreach (var m in t.Methods)
            {
                if (m.HasBody)
                {
                    foreach (var ins in m.Body.Instructions)
                    {
                        if (ins.OpCode == OpCodes.Ldstr && ins.Operand is string s && HasBrand(s))
                        {
                            ins.Operand = RewriteString(s, t, m);
                        }
                    }
                }
                RewriteCustomAttributes(m.CustomAttributes);
            }
            RewriteCustomAttributes(t.CustomAttributes);
            foreach (var fld in t.Fields) RewriteCustomAttributes(fld.CustomAttributes);
            foreach (var p in t.Properties) RewriteCustomAttributes(p.CustomAttributes);
            foreach (var ev in t.Events) RewriteCustomAttributes(ev.CustomAttributes);
        }
        RewriteCustomAttributes(asm.CustomAttributes);
        RewriteCustomAttributes(mod.CustomAttributes);
        RewriteAssemblyMetadata(asm);

        if (oldAsmName == "Emby.Server.Implementations")
        {
            PatchPluginLoader(asm);
            PatchAuthorizationCompatibility(asm);
            PatchLoggerPrivateHeaders(asm);
            PatchPremiereAccess(asm);
            PatchLibraryMonitor(asm);
        }
        if (oldAsmName == "Emby.Api")
        {
            PatchLocalizationOptions(asm);
        }
        if (oldAsmName == "Emby.Ffmpeg.Base")
        {
            PatchFilterExtraOptions(asm);
        }

        var newResources = new List<Resource>();
        foreach (var r in mod.Resources)
        {
            var oldName = r.Name;
            var newName = oldName;
            if (r is EmbeddedResource er)
            {
                var cm = Regex.Match(oldName, @"\.strings\.([A-Za-z0-9\-]+)\.json$", RegexOptions.IgnoreCase);
                if (cm.Success && !KeepCultureSet.Contains(cm.Groups[1].Value))
                    continue;
                var data = er.GetResourceData();
                if (oldName.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
                {
                    data = RewriteDotNetResources(data);
                }
                else if (IsTextResource(oldName))
                {
                    data = RewriteTextBytes(data);
                }
                newResources.Add(new EmbeddedResource(newName, ManifestResourceAttributes.Public, data));
            }
            else
            {
                r.Name = newName;
                newResources.Add(r);
            }
        }
        mod.Resources.Clear();
        foreach (var r in newResources) mod.Resources.Add(r);
    }

    static string RewriteString(string s, TypeDefinition t, MethodDefinition m)
    {
        if ((t.FullName.Contains("ApplicationHost/<CheckForApplicationUpdate>", StringComparison.Ordinal) ||
             t.FullName.Contains("ApplicationHost/<GetReleaseNotesVersionsInternal>", StringComparison.Ordinal)) &&
            (s == "Emby" || s == "MediaBrowser"))
            return "wwx0wwx";

        if (t.FullName == "Emby.Server.Implementations.HttpServer.HttpListenerHost" ||
            t.FullName.StartsWith("Emby.Server.Implementations.HttpServer.HttpListenerHost/", StringComparison.Ordinal))
        {
            if (s == "/mediabrowser" || s == "/mediabrowser/" ||
                s == "mediabrowser" || s == "mediabrowser/")
                return s.Replace("mediabrowser", "onemovies", StringComparison.Ordinal);
            if (s == "/emby" || s == "/emby/" ||
                s == "/emby/emby" || s == "emby/emby/")
                return s;
        }

        if (t.FullName == "Emby.Server.Implementations.Services.OpenApi.ApiDefailsBuilder" && m.Name == "IsInternalPath")
        {
            if (s == "/mediabrowser") return "/onemovies";
            if (s == "/emby") return "/emby";
        }

        if (t.FullName == "Emby.Server.Implementations.Services.OpenApi.ApiDocumentBuilder" &&
            m.Name == "UpdateServerInfo" && s == "/emby")
            return "/onemovies";

        if (t.FullName == "Emby.Server.Implementations.Services.ServiceHandler" &&
            m.Name == ".cctor" && s.StartsWith("X-MediaBrowser-Token, X-Emby-Token", StringComparison.Ordinal))
            return CorsHeaders;

        return SmartRename(s);
    }

    static void RewriteAssemblyMetadata(AssemblyDefinition asm)
    {
        foreach (var ca in asm.CustomAttributes)
        {
            if (ca.ConstructorArguments.Count == 0 || ca.ConstructorArguments[0].Value is not string value)
                continue;
            var name = ca.AttributeType.FullName;
            string replacement = null;
            if (name == "System.Reflection.AssemblyCompanyAttribute")
                replacement = "OneMovies";
            else if (name == "System.Reflection.AssemblyProductAttribute")
                replacement = "OneMovies Server";
            else if (name == "System.Reflection.AssemblyTitleAttribute")
                replacement = asm.Name.Name;
            else if (name == "System.Reflection.AssemblyDescriptionAttribute")
                replacement = value.Replace("Emby", "OneMovies", StringComparison.Ordinal)
                    .Replace("MediaBrowser", "OneMovies", StringComparison.Ordinal);
            else if (name == "System.Reflection.AssemblyCopyrightAttribute")
                replacement = "Copyright ©2026 OneMovies LLC. All rights reserved.";

            if (replacement != null)
                ca.ConstructorArguments[0] = new CustomAttributeArgument(ca.ConstructorArguments[0].Type, replacement);
        }
    }

    static void PatchLoggerPrivateHeaders(AssemblyDefinition asm)
    {
        var t = asm.MainModule.GetTypes().FirstOrDefault(x => x.FullName == "Emby.Server.Implementations.HttpServer.LoggerUtils");
        var m = t?.Methods.FirstOrDefault(x => x.Name == ".cctor" && x.HasBody);
        if (m == null) return;
        var ins = m.Body.Instructions;
        var newarr = ins.FirstOrDefault(i => i.OpCode == OpCodes.Newarr && i.Operand is TypeReference tr && tr.FullName == "System.String");
        if (newarr == null) return;

        var count = newarr.Previous;
        if (count != null && count.OpCode == OpCodes.Ldc_I4_2)
        {
            count.OpCode = OpCodes.Ldc_I4_3;
            count.Operand = null;
        }

        var ldstrs = ins.SkipWhile(i => i != newarr).Skip(1)
            .Where(i => i.OpCode == OpCodes.Ldstr).Take(2).ToList();
        if (ldstrs.Count == 2)
        {
            ldstrs[0].Operand = "X-Emby-Token";
            ldstrs[1].Operand = "X-MediaBrowser-Token";
        }

        var stelems = ins.SkipWhile(i => i != newarr).Skip(1)
            .Where(i => i.OpCode == OpCodes.Stelem_Ref).Take(2).ToList();
        if (stelems.Count == 2)
        {
            var proc = m.Body.GetILProcessor();
            var cur = stelems[1];
            foreach (var x in new[]
            {
                proc.Create(OpCodes.Dup),
                proc.Create(OpCodes.Ldc_I4_2),
                proc.Create(OpCodes.Ldstr, "X-OneMovies-Token"),
                proc.Create(OpCodes.Stelem_Ref)
            })
            {
                proc.InsertAfter(cur, x);
                cur = x;
            }
        }
        Console.WriteLine("  patched LoggerUtils.PrivateHeaders for OneMovies/Emby/MediaBrowser tokens");
    }

    static void PatchPremiereAccess(AssemblyDefinition asm)
    {
        var mod = asm.MainModule;
        var security = mod.GetTypes().FirstOrDefault(x => x.FullName == "Emby.Server.Implementations.Security.PluginSecurityManager");
        if (security == null)
        {
            Console.WriteLine("  premiere patch: PluginSecurityManager not found");
            return;
        }

        var fromResultOpen = mod.ImportReference(
            typeof(Task).GetMethods().Single(x => x.Name == nameof(Task.FromResult) && x.IsGenericMethodDefinition));

        var isSupporter = security.Methods.FirstOrDefault(x => x.Name == "IsSupporter");
        if (isSupporter?.ReturnType is GenericInstanceType supporterTask)
        {
            isSupporter.Body = new MethodBody(isSupporter);
            var il = isSupporter.Body.GetILProcessor();
            il.Append(il.Create(OpCodes.Ldc_I4_1));
            var fromResult = new GenericInstanceMethod(fromResultOpen);
            fromResult.GenericArguments.Add(supporterTask.GenericArguments[0]);
            il.Append(il.Create(OpCodes.Call, fromResult));
            il.Append(il.Create(OpCodes.Ret));
            Console.WriteLine("  patched PluginSecurityManager.IsSupporter -> true");
        }

        var getStatus = security.Methods.FirstOrDefault(x => x.Name == "GetRegistrationStatus" && x.Parameters.Count == 2);
        if (getStatus?.ReturnType is GenericInstanceType registrationTask)
        {
            var recordType = registrationTask.GenericArguments[0];
            getStatus.Body = new MethodBody(getStatus);
            var il = getStatus.Body.GetILProcessor();
            var ctor = new MethodReference(".ctor", mod.TypeSystem.Void, recordType) { HasThis = true };
            var setRegistered = BooleanSetter(mod, recordType, "set_IsRegistered");
            var setValid = BooleanSetter(mod, recordType, "set_IsValid");
            var setTrial = BooleanSetter(mod, recordType, "set_IsTrial");
            il.Append(il.Create(OpCodes.Newobj, ctor));
            il.Append(il.Create(OpCodes.Dup));
            il.Append(il.Create(OpCodes.Ldc_I4_1));
            il.Append(il.Create(OpCodes.Callvirt, setRegistered));
            il.Append(il.Create(OpCodes.Dup));
            il.Append(il.Create(OpCodes.Ldc_I4_1));
            il.Append(il.Create(OpCodes.Callvirt, setValid));
            il.Append(il.Create(OpCodes.Dup));
            il.Append(il.Create(OpCodes.Ldc_I4_0));
            il.Append(il.Create(OpCodes.Callvirt, setTrial));
            var fromResult = new GenericInstanceMethod(fromResultOpen);
            fromResult.GenericArguments.Add(recordType);
            il.Append(il.Create(OpCodes.Call, fromResult));
            il.Append(il.Create(OpCodes.Ret));
            Console.WriteLine("  patched PluginSecurityManager.GetRegistrationStatus -> unlocked");
        }

        var updateKey = security.Methods.FirstOrDefault(x => x.Name == "UpdateSupporterKey");
        if (updateKey != null)
        {
            var completedTask = mod.ImportReference(
                typeof(Task).GetProperty(nameof(Task.CompletedTask))!.GetMethod!);
            updateKey.Body = new MethodBody(updateKey);
            var il = updateKey.Body.GetILProcessor();
            il.Append(il.Create(OpCodes.Call, completedTask));
            il.Append(il.Create(OpCodes.Ret));
            Console.WriteLine("  patched PluginSecurityManager.UpdateSupporterKey -> local no-op");
        }
    }

    static void PatchFilterExtraOptions(AssemblyDefinition asm)
    {
        var filterBase = asm.MainModule.GetType("Emby.Ffmpeg.Model.Features.Filters.VideoFilterBase");
        var addExtraOptions = filterBase?.Methods.FirstOrDefault(x => x.Name == "AddExtraOptions" && x.IsStatic && x.Parameters.Count == 1);
        if (addExtraOptions == null || !addExtraOptions.HasBody || addExtraOptions.Body.Instructions.Count == 0)
        {
            Console.WriteLine("  ffmpeg option patch: VideoFilterBase.AddExtraOptions not found");
            return;
        }

        var collectionType = asm.MainModule.GetType("Emby.Ffmpeg.Model.Options.Collections.OptionDefCollection");
        var copyConstructor = collectionType?.Methods.FirstOrDefault(x =>
            x.IsConstructor && !x.IsStatic && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.FullName == "System.Collections.Generic.IEnumerable`1<Emby.Ffmpeg.Model.Options.Definitions.OptionDefBase>");
        if (copyConstructor == null)
        {
            Console.WriteLine("  ffmpeg option patch: OptionDefCollection copy constructor not found");
            return;
        }

        var il = addExtraOptions.Body.GetILProcessor();
        var first = addExtraOptions.Body.Instructions[0];
        il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(first, il.Create(OpCodes.Newobj, copyConstructor));
        il.InsertBefore(first, il.Create(OpCodes.Starg, addExtraOptions.Parameters[0]));
        Console.WriteLine("  patched VideoFilterBase.AddExtraOptions to copy shared option definitions");
    }

    static MethodReference BooleanSetter(ModuleDefinition mod, TypeReference owner, string name)
    {
        var setter = new MethodReference(name, mod.TypeSystem.Void, owner) { HasThis = true };
        setter.Parameters.Add(new ParameterDefinition(mod.TypeSystem.Boolean));
        return setter;
    }

    static void PatchLibraryMonitor(AssemblyDefinition asm)
    {
        var mod = asm.MainModule;
        var monitor = mod.GetTypes().FirstOrDefault(x => x.FullName == "Emby.Server.Implementations.IO.LibraryMonitor");
        if (monitor == null)
        {
            Console.WriteLine("  library monitor patch: LibraryMonitor not found");
            return;
        }

        var itemAdded = monitor.Methods.FirstOrDefault(x => x.Name == "LibraryManager_ItemAdded" && x.Parameters.Count == 2);
        var isEnabled = monitor.Methods.FirstOrDefault(x => x.Name == "IsLibraryMonitorEnabaled");
        var startWatching = monitor.Methods.FirstOrDefault(x => x.Name == "StartWatchingItems" && x.Parameters.Count == 1);
        if (itemAdded == null || isEnabled == null || startWatching == null)
        {
            Console.WriteLine("  library monitor patch: required methods not found");
            return;
        }

        var enabledCalls = isEnabled.Body.Instructions
            .Select(x => x.Operand).OfType<MethodReference>().ToList();
        var getLibraryOptions = enabledCalls.FirstOrDefault(x => x.Name == "GetLibraryOptions" && x.Parameters.Count == 0);
        var getRealtime = enabledCalls.FirstOrDefault(x => x.Name == "get_EnableRealtimeMonitor");
        if (getLibraryOptions == null || getRealtime == null)
        {
            Console.WriteLine("  library monitor patch: option accessors not found");
            return;
        }

        var eventType = itemAdded.Parameters[1].ParameterType;
        var eventDef = eventType.Resolve();
        var getParent = eventDef.Properties.First(x => x.Name == "Parent").GetMethod;
        var getItem = eventDef.Properties.First(x => x.Name == "Item").GetMethod;
        var getCollectionFolders = eventDef.Properties.First(x => x.Name == "CollectionFolders").GetMethod;
        var baseItemType = mod.ImportReference(getParent.ReturnType);
        var controllerModule = baseItemType.Resolve().Module;
        var aggregateType = mod.ImportReference(controllerModule.GetType("MediaBrowser.Controller.Entities.AggregateFolder"));
        var collectionFolderType = mod.ImportReference(controllerModule.GetType("MediaBrowser.Controller.Entities.CollectionFolder"));

        var shouldMonitor = new MethodDefinition(
            "ShouldStartWatchingAddedFolder",
            MethodAttributes.Private | MethodAttributes.HideBySig,
            mod.TypeSystem.Boolean);
        shouldMonitor.Parameters.Add(new ParameterDefinition("e", ParameterAttributes.None, eventType));
        var foldersLocal = new VariableDefinition(mod.ImportReference(getCollectionFolders.ReturnType));
        var indexLocal = new VariableDefinition(mod.TypeSystem.Int32);
        var folderLocal = new VariableDefinition(collectionFolderType);
        shouldMonitor.Body.Variables.Add(foldersLocal);
        shouldMonitor.Body.Variables.Add(indexLocal);
        shouldMonitor.Body.Variables.Add(folderLocal);
        shouldMonitor.Body.InitLocals = true;
        var hil = shouldMonitor.Body.GetILProcessor();
        var parentIsAggregate = hil.Create(OpCodes.Isinst, aggregateType);
        var loadFolders = hil.Create(OpCodes.Ldarg_1);
        var foldersReady = hil.Create(OpCodes.Ldloc, foldersLocal);
        var loop = hil.Create(OpCodes.Ldloc, indexLocal);
        var body = hil.Create(OpCodes.Ldloc, foldersLocal);
        var next = hil.Create(OpCodes.Ldloc, indexLocal);
        hil.Append(hil.Create(OpCodes.Ldarg_1));
        hil.Append(hil.Create(OpCodes.Callvirt, mod.ImportReference(getParent)));
        hil.Append(parentIsAggregate);
        hil.Append(hil.Create(OpCodes.Brtrue, loadFolders));
        hil.Append(hil.Create(OpCodes.Ldc_I4_0));
        hil.Append(hil.Create(OpCodes.Ret));
        hil.Append(loadFolders);
        hil.Append(hil.Create(OpCodes.Callvirt, mod.ImportReference(getCollectionFolders)));
        hil.Append(hil.Create(OpCodes.Stloc, foldersLocal));
        hil.Append(foldersReady);
        hil.Append(hil.Create(OpCodes.Brtrue, loop));
        hil.Append(hil.Create(OpCodes.Ldc_I4_0));
        hil.Append(hil.Create(OpCodes.Ret));
        hil.Append(hil.Create(OpCodes.Ldc_I4_0));
        hil.Append(hil.Create(OpCodes.Stloc, indexLocal));
        hil.Append(loop);
        hil.Append(hil.Create(OpCodes.Ldloc, foldersLocal));
        hil.Append(hil.Create(OpCodes.Ldlen));
        hil.Append(hil.Create(OpCodes.Conv_I4));
        hil.Append(hil.Create(OpCodes.Blt, body));
        hil.Append(hil.Create(OpCodes.Ldc_I4_0));
        hil.Append(hil.Create(OpCodes.Ret));
        hil.Append(body);
        hil.Append(hil.Create(OpCodes.Ldloc, indexLocal));
        hil.Append(hil.Create(OpCodes.Ldelem_Ref));
        hil.Append(hil.Create(OpCodes.Isinst, collectionFolderType));
        hil.Append(hil.Create(OpCodes.Stloc, folderLocal));
        hil.Append(hil.Create(OpCodes.Ldloc, folderLocal));
        hil.Append(hil.Create(OpCodes.Brfalse, next));
        hil.Append(hil.Create(OpCodes.Ldloc, folderLocal));
        hil.Append(hil.Create(OpCodes.Callvirt, getLibraryOptions));
        hil.Append(hil.Create(OpCodes.Callvirt, getRealtime));
        hil.Append(hil.Create(OpCodes.Brfalse, next));
        hil.Append(hil.Create(OpCodes.Ldc_I4_1));
        hil.Append(hil.Create(OpCodes.Ret));
        hil.Append(next);
        hil.Append(hil.Create(OpCodes.Ldc_I4_1));
        hil.Append(hil.Create(OpCodes.Add));
        hil.Append(hil.Create(OpCodes.Stloc, indexLocal));
        hil.Append(hil.Create(OpCodes.Br, loop));
        monitor.Methods.Add(shouldMonitor);

        itemAdded.Body = new MethodBody(itemAdded);
        var il = itemAdded.Body.GetILProcessor();
        var end = il.Create(OpCodes.Ret);
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Ldarg_1));
        il.Append(il.Create(OpCodes.Call, shouldMonitor));
        il.Append(il.Create(OpCodes.Brfalse, end));
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Ldc_I4_1));
        il.Append(il.Create(OpCodes.Newarr, baseItemType));
        il.Append(il.Create(OpCodes.Dup));
        il.Append(il.Create(OpCodes.Ldc_I4_0));
        il.Append(il.Create(OpCodes.Ldarg_1));
        il.Append(il.Create(OpCodes.Callvirt, mod.ImportReference(getItem)));
        il.Append(il.Create(OpCodes.Stelem_Ref));
        il.Append(il.Create(OpCodes.Call, startWatching));
        il.Append(il.Create(OpCodes.Pop));
        il.Append(end);
        Console.WriteLine("  patched LibraryMonitor.ItemAdded to start newly added library folders");

        var manager = mod.GetTypes().FirstOrDefault(x => x.FullName == "Emby.Server.Implementations.Library.LibraryManager");
        var addPhysicalFolderId = manager?.Methods.FirstOrDefault(x =>
            x.Name == "AddPhysicalFolderId" && x.IsStatic && x.Parameters.Count == 2 &&
            x.Parameters[0].ParameterType.FullName == "MediaBrowser.Controller.Entities.CollectionFolder");
        if (addPhysicalFolderId == null || !addPhysicalFolderId.HasBody)
        {
            Console.WriteLine("  library monitor patch: AddPhysicalFolderId not found");
            return;
        }

        var getOptions = collectionFolderType.Resolve().Methods.FirstOrDefault(x =>
            x.Name == "GetLibraryOptions" && x.Parameters.Count == 0);
        var updateOptions = collectionFolderType.Resolve().Methods.FirstOrDefault(x =>
            x.Name == "UpdateLibraryOptions" && x.Parameters.Count == 1);
        if (getOptions == null || updateOptions == null)
        {
            Console.WriteLine("  library monitor patch: CollectionFolder option methods not found");
            return;
        }
        var lastReturn = addPhysicalFolderId.Body.Instructions.Last(x => x.OpCode == OpCodes.Ret);
        var insert = addPhysicalFolderId.Body.GetILProcessor().Create(OpCodes.Ldarg_0);
        addPhysicalFolderId.Body.GetILProcessor().InsertBefore(lastReturn, insert);
        var cur = insert;
        foreach (var ins in new[]
        {
            addPhysicalFolderId.Body.GetILProcessor().Create(OpCodes.Ldarg_0),
            addPhysicalFolderId.Body.GetILProcessor().Create(OpCodes.Callvirt, mod.ImportReference(getOptions)),
            addPhysicalFolderId.Body.GetILProcessor().Create(OpCodes.Callvirt, mod.ImportReference(updateOptions)),
        })
        {
            addPhysicalFolderId.Body.GetILProcessor().InsertAfter(cur, ins);
            cur = ins;
        }
        Console.WriteLine("  patched LibraryManager.AddPhysicalFolderId to refresh monitor registrations");
    }

    static void PatchLocalizationOptions(AssemblyDefinition asm)
    {
        var mod = asm.MainModule;
        var service = mod.GetTypes().FirstOrDefault(x => x.FullName == "Emby.Api.LocalizationService");
        if (service == null) { Console.WriteLine("  localization patch: type not found"); return; }
        var get = service.Methods.FirstOrDefault(x => x.Name == "Get" && x.Parameters.Count == 1 &&
            x.Parameters[0].ParameterType.FullName == "Emby.Api.GetLocalizationOptions");
        if (get == null || !get.HasBody) { Console.WriteLine("  localization patch: Get(GetLocalizationOptions) not found"); return; }
        var getOptionsCall = get.Body.Instructions.FirstOrDefault(i => i.OpCode == OpCodes.Callvirt &&
            i.Operand is MethodReference mr && mr.Name == "GetLocalizationOptions");
        if (getOptionsCall == null) { Console.WriteLine("  localization patch: GetLocalizationOptions call not found"); return; }

        var optionArrayType = getOptionsCall.Operand is MethodReference getOptionsMethod
            ? getOptionsMethod.ReturnType
            : null;
        if (optionArrayType is not ArrayType arrayType)
        {
            Console.WriteLine("  localization patch: unexpected return type");
            return;
        }
        var optionType = arrayType.ElementType;
        var valueGetter = new MethodReference("get_Value", mod.TypeSystem.String, optionType) { HasThis = true };
        var stringEquals = mod.ImportReference(typeof(string).GetMethod("op_Equality", new[] { typeof(string), typeof(string) })!);
        var predicateDef = mod.ImportReference(typeof(Predicate<>));
        var predicateType = new GenericInstanceType(predicateDef);
        predicateType.GenericArguments.Add(optionType);
        var predicateCtor = new MethodReference(".ctor", mod.TypeSystem.Void, predicateType) { HasThis = true };
        predicateCtor.Parameters.Add(new ParameterDefinition(mod.TypeSystem.Object));
        predicateCtor.Parameters.Add(new ParameterDefinition(mod.ImportReference(typeof(IntPtr))));
        var findAllDef = mod.ImportReference(typeof(Array).GetMethod("FindAll")!);
        var findAll = new GenericInstanceMethod(findAllDef);
        findAll.GenericArguments.Add(optionType);

        var isSupported = new MethodDefinition("IsSupportedOption", MethodAttributes.Private | MethodAttributes.Static, mod.TypeSystem.Boolean);
        isSupported.Parameters.Add(new ParameterDefinition("option", ParameterAttributes.None, optionType));
        var valueLocal = new VariableDefinition(mod.TypeSystem.String);
        isSupported.Body.Variables.Add(valueLocal);
        var il = isSupported.Body.GetILProcessor();
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Callvirt, valueGetter));
        il.Append(il.Create(OpCodes.Stloc, valueLocal));
        var trueLabel = il.Create(OpCodes.Ldc_I4_1);
        var trueRet = il.Create(OpCodes.Ret);
        var falseRet = il.Create(OpCodes.Ret);
        foreach (var culture in KeepCultures)
        {
            il.Append(il.Create(OpCodes.Ldloc, valueLocal));
            il.Append(il.Create(OpCodes.Ldstr, culture));
            il.Append(il.Create(OpCodes.Call, stringEquals));
            il.Append(il.Create(OpCodes.Brtrue, trueLabel));
        }
        il.Append(il.Create(OpCodes.Ldc_I4_0));
        il.Append(falseRet);
        il.Append(trueLabel);
        il.Append(trueRet);

        var filter = new MethodDefinition("FilterLocalizationOptions", MethodAttributes.Private | MethodAttributes.Static, optionArrayType);
        filter.Parameters.Add(new ParameterDefinition("options", ParameterAttributes.None, optionArrayType));
        var filterIl = filter.Body.GetILProcessor();
        var nonNull = filterIl.Create(OpCodes.Ldarg_0);
        filterIl.Append(filterIl.Create(OpCodes.Ldarg_0));
        filterIl.Append(filterIl.Create(OpCodes.Brtrue, nonNull));
        filterIl.Append(filterIl.Create(OpCodes.Ldc_I4_0));
        filterIl.Append(filterIl.Create(OpCodes.Newarr, optionType));
        filterIl.Append(filterIl.Create(OpCodes.Ret));
        filterIl.Append(nonNull);
        filterIl.Append(filterIl.Create(OpCodes.Ldnull));
        filterIl.Append(filterIl.Create(OpCodes.Ldftn, isSupported));
        filterIl.Append(filterIl.Create(OpCodes.Newobj, predicateCtor));
        filterIl.Append(filterIl.Create(OpCodes.Call, findAll));
        filterIl.Append(filterIl.Create(OpCodes.Ret));

        service.Methods.Add(isSupported);
        service.Methods.Add(filter);
        get.Body.GetILProcessor().InsertAfter(getOptionsCall, get.Body.GetILProcessor().Create(OpCodes.Call, filter));
        Console.WriteLine("  patched LocalizationService to expose only supported cultures");
    }

    static void PatchAuthorizationCompatibility(AssemblyDefinition asm)
    {
        var mod = asm.MainModule;
        var t = mod.GetTypes().FirstOrDefault(x => x.FullName == "Emby.Server.Implementations.HttpServer.Security.AuthorizationContext");
        if (t == null) { Console.WriteLine("  auth patch: type not found"); return; }
        var startsWith = mod.ImportReference(typeof(string).GetMethod("StartsWith", new[] { typeof(string), typeof(StringComparison) })!);
        var substring = mod.ImportReference(typeof(string).GetMethod("Substring", new[] { typeof(int) })!);
        var concat = mod.ImportReference(typeof(string).GetMethod("Concat", new[] { typeof(string), typeof(string) })!);
        var helper = new MethodDefinition("NormalizeHeaderName", MethodAttributes.Private | MethodAttributes.Static, mod.TypeSystem.String);
        helper.Parameters.Add(new ParameterDefinition("name", ParameterAttributes.None, mod.TypeSystem.String));
        var il = helper.Body.GetILProcessor();
        var retName = il.Create(OpCodes.Ldarg_0);
        var checkMb = il.Create(OpCodes.Ldarg_0);
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Brfalse, retName));
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Ldstr, "X-Emby-"));
        il.Append(il.Create(OpCodes.Ldc_I4_5));
        il.Append(il.Create(OpCodes.Callvirt, startsWith));
        il.Append(il.Create(OpCodes.Brfalse, checkMb));
        il.Append(il.Create(OpCodes.Ldstr, "X-OneMovies-"));
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Ldc_I4_7));
        il.Append(il.Create(OpCodes.Callvirt, substring));
        il.Append(il.Create(OpCodes.Call, concat));
        il.Append(il.Create(OpCodes.Ret));
        il.Append(checkMb);
        il.Append(il.Create(OpCodes.Ldstr, "X-MediaBrowser-"));
        il.Append(il.Create(OpCodes.Ldc_I4_5));
        il.Append(il.Create(OpCodes.Callvirt, startsWith));
        il.Append(il.Create(OpCodes.Brfalse, retName));
        il.Append(il.Create(OpCodes.Ldstr, "X-OneMovies-"));
        il.Append(il.Create(OpCodes.Ldarg_0));
        il.Append(il.Create(OpCodes.Ldc_I4_S, (sbyte)15));
        il.Append(il.Create(OpCodes.Callvirt, substring));
        il.Append(il.Create(OpCodes.Call, concat));
        il.Append(il.Create(OpCodes.Ret));
        il.Append(retName);
        il.Append(il.Create(OpCodes.Ret));
        t.Methods.Add(helper);

        foreach (var m in t.Methods)
        {
            if (!m.HasBody) continue;
            var ins = m.Body.Instructions;
            if (m.Name == "AddValues")
            {
                var proc = m.Body.GetILProcessor();
                foreach (var i in ins.ToList())
                {
                    if (i.OpCode == OpCodes.Callvirt && i.Operand is MethodReference mr && mr.Name == "get_Name")
                        proc.InsertAfter(i, proc.Create(OpCodes.Call, helper));
                }
            }
            else if (m.Name == "GetAuthorizationDictionary")
            {
                var proc = m.Body.GetILProcessor();
                var firstStloc = ins.FirstOrDefault(i => i.OpCode == OpCodes.Stloc_0);
                if (firstStloc != null)
                {
                    var isNullOrEmpty = ins.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "IsNullOrEmpty")?.Operand as MethodReference;
                    var getHeaders = ins.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "get_Headers")?.Operand as MethodReference;
                    var getItem = ins.FirstOrDefault(i => i.Operand is MethodReference mr && mr.Name == "get_Item")?.Operand as MethodReference;
                    if (isNullOrEmpty != null && getHeaders != null && getItem != null)
                    {
                        var after = firstStloc.Next;
                        var seq = new List<Instruction>
                        {
                            proc.Create(OpCodes.Ldloc_0),
                            proc.Create(OpCodes.Call, isNullOrEmpty),
                            proc.Create(OpCodes.Brfalse, after),
                            proc.Create(OpCodes.Ldarg_0),
                            proc.Create(OpCodes.Callvirt, getHeaders),
                            proc.Create(OpCodes.Ldstr, "X-Emby-Authorization"),
                            proc.Create(OpCodes.Callvirt, getItem),
                            proc.Create(OpCodes.Stloc_0),
                        };
                        var cur = firstStloc;
                        foreach (var x in seq) { proc.InsertAfter(cur, x); cur = x; }
                    }
                }
            }
            else if (m.Name == "GetAuthorization" && m.Parameters.Count == 2)
            {
                var proc = m.Body.GetILProcessor();
                var newarr = ins.FirstOrDefault(i => i.OpCode == OpCodes.Newarr && i.Operand is TypeReference tr && tr.FullName == "System.String");
                if (newarr != null)
                {
                    var prev = newarr.Previous;
                    if (prev != null && prev.OpCode == OpCodes.Ldc_I4_2) { prev.OpCode = OpCodes.Ldc_I4_3; prev.Operand = null; }
                    var ldstrs = ins.SkipWhile(i => i != newarr).Skip(1).Where(i => i.OpCode == OpCodes.Ldstr).Take(2).ToList();
                    if (ldstrs.Count == 2)
                    {
                        ldstrs[0].Operand = "Emby";
                        ldstrs[1].Operand = "MediaBrowser";
                        var secondStelem = ins.SkipWhile(i => i != ldstrs[1]).FirstOrDefault(i => i.OpCode == OpCodes.Stelem_Ref);
                        if (secondStelem != null)
                        {
                            var seq = new List<Instruction>
                            {
                                proc.Create(OpCodes.Dup),
                                proc.Create(OpCodes.Ldc_I4_2),
                                proc.Create(OpCodes.Ldstr, "OneMovies"),
                                proc.Create(OpCodes.Stelem_Ref),
                            };
                            var cur = secondStelem;
                            foreach (var x in seq) { proc.InsertAfter(cur, x); cur = x; }
                        }
                    }
                }
            }
        }
        Console.WriteLine("  patched AuthorizationContext for legacy headers/scheme");
    }

    static void PatchPluginLoader(AssemblyDefinition asm)
    {
        var mod = asm.MainModule;
        var alcType = mod.ImportReference(typeof(System.Runtime.Loader.AssemblyLoadContext));
        var getDefault = mod.ImportReference(typeof(System.Runtime.Loader.AssemblyLoadContext).GetProperty("Default")!.GetMethod!);
        var loadFromPath = mod.ImportReference(typeof(System.Runtime.Loader.AssemblyLoadContext).GetMethod("LoadFromAssemblyPath", new[] { typeof(string) })!);
        foreach (var t in mod.GetTypes())
        foreach (var m in t.Methods)
        {
            if (m.Name != "LoadAssembly" || !m.HasBody) continue;
            var ins = m.Body.Instructions;
            for (int i = 2; i < ins.Count; i++)
            {
                if (ins[i].OpCode == OpCodes.Call && ins[i].Operand is MethodReference mr
                    && mr.DeclaringType.FullName == "System.Reflection.Assembly" && mr.Name == "Load")
                {
                    var ldArg = ins[i - 2];
                    var readBytes = ins[i - 1];
                    var loadCall = ins[i];
                    var il = m.Body.GetILProcessor();
                    il.InsertBefore(ldArg, il.Create(OpCodes.Call, getDefault));
                    il.InsertBefore(ldArg, il.Create(OpCodes.Ldarg_1));
                    il.InsertBefore(ldArg, il.Create(OpCodes.Callvirt, loadFromPath));
                    il.Remove(ldArg);
                    il.Remove(readBytes);
                    il.Remove(loadCall);
                    Console.WriteLine("  patched plugin loader LoadAssembly -> AssemblyLoadContext.Default.LoadFromAssemblyPath");
                    break;
                }
            }
        }
    }

    static void RenameTypeRef(TypeReference tr)
    {
        if (tr == null) return;
        if (tr.DeclaringType != null)
        {
            RenameTypeRef(tr.DeclaringType);
            if (tr.Name != null) tr.Name = Rename(tr.Name);
            return;
        }
        if (tr.Namespace != null) tr.Namespace = Rename(tr.Namespace);
        if (tr.Name != null) tr.Name = Rename(tr.Name);
    }

    static void RewriteCustomAttributes(Mono.Collections.Generic.Collection<CustomAttribute> attrs)
    {
        foreach (var ca in attrs)
        {
            for (int i = 0; i < ca.ConstructorArguments.Count; i++)
                ca.ConstructorArguments[i] = RewriteAttrArg(ca.ConstructorArguments[i]);
            for (int i = 0; i < ca.Fields.Count; i++)
                ca.Fields[i] = new CustomAttributeNamedArgument(ca.Fields[i].Name, RewriteAttrArg(ca.Fields[i].Argument));
            for (int i = 0; i < ca.Properties.Count; i++)
                ca.Properties[i] = new CustomAttributeNamedArgument(ca.Properties[i].Name, RewriteAttrArg(ca.Properties[i].Argument));
        }
    }

    static CustomAttributeArgument RewriteAttrArg(CustomAttributeArgument arg)
    {
        if (arg.Value is string s) return new CustomAttributeArgument(arg.Type, SmartRename(s));
        if (arg.Value is CustomAttributeArgument nested) return new CustomAttributeArgument(arg.Type, RewriteAttrArg(nested));
        if (arg.Value is CustomAttributeArgument[] arr)
            return new CustomAttributeArgument(arg.Type, arr.Select(RewriteAttrArg).ToArray());
        return arg;
    }

    static bool IsTextResource(string name)
    {
        var lower = name.ToLowerInvariant();
        return lower.EndsWith(".json") || lower.EndsWith(".html") || lower.EndsWith(".js") || lower.EndsWith(".css")
            || lower.EndsWith(".txt") || lower.EndsWith(".xml") || lower.EndsWith(".bat") || lower.EndsWith(".properties")
            || lower.EndsWith(".svg") || lower.EndsWith(".md");
    }

    static byte[] RewriteTextBytes(byte[] data)
    {
        bool bom = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF;
        var offset = bom ? 3 : 0;
        var text = Encoding.UTF8.GetString(data, offset, data.Length - offset);
        var newText = SmartRename(text);
        var bytes = Encoding.UTF8.GetBytes(newText);
        if (bom) return new byte[] { 0xEF, 0xBB, 0xBF }.Concat(bytes).ToArray();
        return bytes;
    }

    static byte[] RewriteDotNetResources(byte[] data)
    {
        using var input = new MemoryStream(data);
        using var reader = new ResourceReader(input);
        using var output = new MemoryStream();
        using (var writer = new ResourceWriter(output))
        {
            foreach (DictionaryEntry e in reader)
            {
                var key = e.Key?.ToString() ?? "";
                var value = e.Value;
                var newKey = Rename(key);
                if (value is string sv) value = SmartRename(sv);
                writer.AddResource(newKey, value);
            }
            writer.Generate();
        }
        return output.ToArray();
    }

    static void GenerateFacade(string dir, string oldName, string newName, string newPath)
    {
        var newAsm = AssemblyDefinition.ReadAssembly(newPath, new ReaderParameters { ReadSymbols = false });
        var version = newAsm.Name.Version;
        var publicTypes = new List<TypeDefinition>();
        foreach (var t in newAsm.MainModule.GetTypes())
        {
            if (t.Name == "<Module>") continue;
            if (IsVisible(t)) publicTypes.Add(t);
        }
        var facade = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition(oldName, version), oldName + ".dll", ModuleKind.Dll);
        var mod = facade.MainModule;
        var newRef = new AssemblyNameReference(newName, version);
        mod.AssemblyReferences.Add(newRef);
        var exported = new Dictionary<TypeDefinition, ExportedType>();
        foreach (var t in publicTypes)
        {
            ExportedType et;
            if (t.IsNested)
            {
                if (!exported.TryGetValue(t.DeclaringType, out var parent)) continue;
                et = new ExportedType("", t.Name, mod, newRef) { IsForwarder = true, DeclaringType = parent };
            }
            else
            {
                et = new ExportedType(t.Namespace, t.Name, mod, newRef) { IsForwarder = true };
            }
            mod.ExportedTypes.Add(et);
            exported[t] = et;
        }
        if (oldName == "Emby.Resources")
        {
            foreach (var r in newAsm.MainModule.Resources.OfType<EmbeddedResource>())
            {
                var oldResName = r.Name.Replace("OneMovies.Resources", "Emby.Resources");
                facade.MainModule.Resources.Add(new EmbeddedResource(oldResName, ManifestResourceAttributes.Public, r.GetResourceData()));
            }
        }
        facade.Write(Path.Combine(dir, oldName + ".dll"));
        Console.WriteLine($"  facade {oldName}.dll -> {newName} ({publicTypes.Count} types)");
        facade.Dispose();
        newAsm.Dispose();
    }

    static bool IsVisible(TypeDefinition t)
    {
        if (t.IsNested) return t.IsNestedPublic && IsVisible(t.DeclaringType);
        return t.IsPublic;
    }
}
