using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using SkiaSharp;
using Svg.Skia;

class Program
{
    static SKSvg Svg;
    static SKRect ViewBox;
    static readonly SKColor Dark = SKColor.Parse("#0F172A");
    static readonly SKColor White = SKColors.White;
    static readonly SKColor TextDark = SKColor.Parse("#1F2937");

    static void DrawLogo(SKCanvas canvas, float x, float y, float width, float height)
    {
        float scale = Math.Min(width / ViewBox.Width, height / ViewBox.Height);
        float drawWidth = ViewBox.Width * scale;
        float drawHeight = ViewBox.Height * scale;
        canvas.Save();
        canvas.Translate(x + (width - drawWidth) / 2f, y + (height - drawHeight) / 2f);
        canvas.Scale(scale);
        canvas.DrawPicture(Svg.Picture);
        canvas.Restore();
    }

    static SKTypeface Font(float size)
    {
        return SKTypeface.FromFile("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf") ?? SKTypeface.Default;
    }

    static void SavePng(SKBitmap bitmap, string path)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = File.Create(path);
        data.SaveTo(stream);
    }

    static void SaveJpeg(SKBitmap bitmap, string path)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 95);
        using var stream = File.Create(path);
        data.SaveTo(stream);
    }

    static void DrawText(SKCanvas canvas, string text, float x, float y, float size, SKColor color)
    {
        using var paint = new SKPaint
        {
            Typeface = Font(size),
            Color = color,
            IsAntialias = true,
            TextSize = size,
        };
        canvas.DrawText(text, x, y, paint);
    }

    static void GuideThumb(string path)
    {
        using var bitmap = new SKBitmap(1238, 696);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(White);
        DrawLogo(canvas, 80, 120, 500, 424);
        DrawText(canvas, "OneMovies", 620, 330, 76, TextDark);
        DrawText(canvas, "Guide Data", 620, 430, 64, TextDark);
        SavePng(bitmap, path);
    }

    static void StudioThumb(string path)
    {
        using var bitmap = new SKBitmap(640, 360);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(Dark);
        DrawLogo(canvas, 40, 70, 180, 153);
        DrawText(canvas, "OneMovies", 240, 160, 44, White);
        DrawText(canvas, "Studio Images", 240, 220, 32, White);
        SavePng(bitmap, path);
    }

    static void DlnaLogo(string path, int size, bool jpeg)
    {
        using var bitmap = new SKBitmap(size, size);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(jpeg ? White : SKColors.Transparent);
        float inset = size * 0.12f;
        DrawLogo(canvas, inset, inset, size - inset * 2, size - inset * 2);
        if (jpeg) SaveJpeg(bitmap, path); else SavePng(bitmap, path);
    }

    static void ReplaceResource(string dllPath, Dictionary<string, byte[]> replacements, IAssemblyResolver resolver)
    {
        var temp = dllPath + ".tmp";
        using (var assembly = AssemblyDefinition.ReadAssembly(dllPath, new ReaderParameters { ReadSymbols = false, AssemblyResolver = resolver }))
        {
            var module = assembly.MainModule;
            foreach (var pair in replacements)
            {
                var existing = module.Resources.OfType<EmbeddedResource>().FirstOrDefault(r => r.Name == pair.Key);
                if (existing == null)
                {
                    Console.WriteLine($"missing resource {pair.Key} in {Path.GetFileName(dllPath)}");
                    continue;
                }
                module.Resources.Remove(existing);
                module.Resources.Add(new EmbeddedResource(pair.Key, ManifestResourceAttributes.Public, pair.Value));
            }
            assembly.Write(temp);
        }
        File.Move(temp, dllPath, true);
    }

    static void Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("usage: PluginAssets <systemDir> <logo.svg>");
            return;
        }
        var systemDir = args[0];
        var svgPath = args[1];
        Svg = new SKSvg();
        Svg.Load(svgPath);
        ViewBox = Svg.Picture.CullRect;

        var temp = Path.Combine(Path.GetTempPath(), "onemovies-plugin-assets-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        var guide = Path.Combine(temp, "EmbyGuideData.thumb.png");
        var studio = Path.Combine(temp, "StudioImages.thumb.png");
        GuideThumb(guide);
        StudioThumb(studio);
        var dlna = new Dictionary<string, string>();
        foreach (var size in new[] { 48, 120, 240 })
        {
            var png = Path.Combine(temp, $"logo{size}.png");
            var jpg = Path.Combine(temp, $"logo{size}.jpg");
            DlnaLogo(png, size, false);
            DlnaLogo(jpg, size, true);
            dlna[$"Emby.Dlna.Images.logo{size}.png"] = png;
            dlna[$"Emby.Dlna.Images.logo{size}.jpg"] = jpg;
        }

        var plugins = Path.Combine(systemDir, "plugins");
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(systemDir);
        resolver.AddSearchDirectory(plugins);
        ReplaceResource(Path.Combine(plugins, "OneMoviesGuideData.dll"), new Dictionary<string, byte[]>
        {
            ["EmbyGuideData.thumb.png"] = File.ReadAllBytes(guide),
        }, resolver);
        ReplaceResource(Path.Combine(plugins, "StudioImages.dll"), new Dictionary<string, byte[]>
        {
            ["StudioImages.thumb.png"] = File.ReadAllBytes(studio),
        }, resolver);
        ReplaceResource(Path.Combine(plugins, "OneMovies.Dlna.dll"), dlna.ToDictionary(p => p.Key, p => File.ReadAllBytes(p.Value)), resolver);
        Console.WriteLine("plugin assets updated");
    }
}
