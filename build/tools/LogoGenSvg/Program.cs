using System;
using System.Collections.Generic;
using System.IO;
using Svg.Skia;
using SkiaSharp;

class Program
{
    static SKSvg Svg;
    static SKRect Vb;
    static readonly SKColor Bg = SKColor.Parse("#0F172A");
    static readonly SKColor Accent = SKColor.Parse("#22C55E");
    static readonly SKColor White = SKColors.White;

    static void DrawLogo(SKCanvas c, float x, float y, float w, float h)
    {
        float scale = Math.Min(w / Vb.Width, h / Vb.Height);
        float dw = Vb.Width * scale, dh = Vb.Height * scale;
        c.Save();
        c.Translate(x + (w - dw) / 2f, y + (h - dh) / 2f);
        c.Scale(scale);
        c.DrawPicture(Svg.Picture);
        c.Restore();
    }

    static void Save(SKBitmap bmp, string path)
    {
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        using var fs = File.Create(path);
        data.SaveTo(fs);
    }

    static void Icon(string path, int size)
    {
        using var bmp = new SKBitmap(size, size);
        using var c = new SKCanvas(bmp);
        c.Clear(SKColors.Transparent);
        using var bg = new SKPaint { Color = Bg, IsAntialias = true };
        float r = size * 0.22f;
        c.DrawRoundRect(new SKRoundRect(new SKRect(0, 0, size, size), r, r), bg);
        DrawLogo(c, size * 0.15f, size * 0.15f, size * 0.70f, size * 0.70f);
        Save(bmp, path);
    }

    static void Wordmark(string path, int w, int h, SKColor textColor)
    {
        using var bmp = new SKBitmap(w, h);
        using var c = new SKCanvas(bmp);
        c.Clear(SKColors.Transparent);
        float logoH = h * 0.80f;
        float logoW = Vb.Width / Vb.Height * logoH;
        float logoX = w * 0.04f;
        float logoY = (h - logoH) / 2f;
        DrawLogo(c, logoX, logoY, logoW, logoH);
        var typeface = SKTypeface.FromFile("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf");
        using var paint = new SKPaint { Typeface = typeface, Color = textColor, IsAntialias = true, TextSize = h * 0.42f };
        string text = "OneMovies";
        float avail = w - (logoX + logoW + w * 0.04f) - w * 0.03f;
        float tw = paint.MeasureText(text);
        if (tw > avail) paint.TextSize *= avail / tw;
        float textX = logoX + logoW + w * 0.04f;
        float baseline = h / 2f + paint.TextSize * 0.35f;
        c.DrawText(text, textX, baseline, paint);
        Save(bmp, path);
    }

    static void Splash(string path, int w, int h)
    {
        using var bmp = new SKBitmap(w, h);
        using var c = new SKCanvas(bmp);
        c.Clear(Bg);
        float logoW = w * 0.62f;
        float logoH = logoW * Vb.Height / Vb.Width;
        DrawLogo(c, (w - logoW) / 2f, h * 0.16f, logoW, logoH);
        var typeface = SKTypeface.FromFile("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf");
        using var paint = new SKPaint { Typeface = typeface, Color = White, IsAntialias = true, TextSize = w * 0.12f, TextAlign = SKTextAlign.Center };
        c.DrawText("OneMovies", w / 2f, h * 0.80f, paint);
        Save(bmp, path);
    }

    static void Badge(string path, int size)
    {
        using var bmp = new SKBitmap(size, size);
        using var c = new SKCanvas(bmp);
        c.Clear(SKColors.Transparent);
        DrawLogo(c, size * 0.08f, size * 0.08f, size * 0.84f, size * 0.84f);
        Save(bmp, path);
    }

    static void WriteIco(string path, string[] pngs)
    {
        using var fs = new FileStream(path, FileMode.Create);
        using var bw = new BinaryWriter(fs);
        bw.Write((short)0); bw.Write((short)1); bw.Write((short)pngs.Length);
        int offset = 6 + 16 * pngs.Length;
        foreach (var p in pngs)
        {
            var data = File.ReadAllBytes(p);
            int w = 0, h = 0;
            using (var img = SKBitmap.Decode(data)) { w = img.Width; h = img.Height; }
            bw.Write((byte)(w >= 256 ? 0 : w));
            bw.Write((byte)(h >= 256 ? 0 : h));
            bw.Write((byte)0); bw.Write((byte)0);
            bw.Write((short)1); bw.Write((short)32);
            bw.Write(data.Length); bw.Write(offset);
            offset += data.Length;
        }
        foreach (var p in pngs) bw.Write(File.ReadAllBytes(p));
    }

    static void Main(string[] args)
    {
        if (args.Length < 2) { Console.WriteLine("usage: LogoGenSvg <systemDir> <logo.svg>"); return; }
        var sys = args[0];
        var svgPath = args[1];
        var web = Path.Combine(sys, "dashboard-ui");
        Directory.CreateDirectory(Path.Combine(web, "images"));
        Svg = new SKSvg();
        Svg.Load(svgPath);
        Vb = Svg.Picture.CullRect;
        var tmp = Path.Combine(Path.GetTempPath(), "onemovies-svg-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        var sizes = new[] { 16, 32, 48, 64, 72, 96, 128, 144, 152, 192, 256, 384, 512 };
        foreach (var s in sizes) Icon(Path.Combine(tmp, $"icon-{s}.png"), s);
        foreach (var s in new[] { 72, 96, 128, 144, 152, 192, 384, 512 })
            File.Copy(Path.Combine(tmp, $"icon-{s}.png"), Path.Combine(web, "images", $"icon-{s}x{s}.png"), true);
        WriteIco(Path.Combine(web, "favicon.ico"), new[] { Path.Combine(tmp, "icon-16.png"), Path.Combine(tmp, "icon-32.png"), Path.Combine(tmp, "icon-48.png"), Path.Combine(tmp, "icon-64.png"), Path.Combine(tmp, "icon-128.png"), Path.Combine(tmp, "icon-256.png") });
        Splash(Path.Combine(web, "images", "splash.png"), 320, 460);
        Wordmark(Path.Combine(web, "modules", "themes", "logodark.png"), 1238, 377, Bg);
        Wordmark(Path.Combine(web, "modules", "themes", "logowhite.png"), 1238, 377, White);
        Badge(Path.Combine(web, "dashboard", "supporterbadge.png"), 50);
        // SVG splash with dark background
        var svgText = File.ReadAllText(svgPath);
        var idx = svgText.IndexOf('>');
        if (idx > 0)
            svgText = svgText.Substring(0, idx + 1) + "\n  <rect width=\"" + Vb.Width + "\" height=\"" + Vb.Height + "\" fill=\"#0F172A\"/>" + svgText.Substring(idx + 1);
        Directory.CreateDirectory(Path.Combine(web, "splash"));
        File.WriteAllText(Path.Combine(web, "splash", "onemovies_splash_avg.svg"), svgText);
        File.Copy(svgPath, Path.Combine(web, "images", "onemovies-logo.svg"), true);
        Console.WriteLine("logos generated from SVG");
    }
}
