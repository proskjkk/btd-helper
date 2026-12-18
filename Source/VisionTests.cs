using System.Globalization;
namespace Helper;

static partial class Tests
{
    static partial void VisionTests()
    {
        var v = new DrawingVisual();
        using (var d = v.RenderOpen())
        {
            d.DrawRectangle(Brushes.Black, null, new Rect(0, 0, 640, 360));
            string s = "0123456789";
            for (int i = 0; i < s.Length; i++)
            {
                var text = new FormattedText(s[i].ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Bold"), 34, Brushes.White, 1);
                d.DrawText(text, new(i * 32, 0));
            }
            d.DrawRectangle(Brushes.Tomato, null, new Rect(420, 100, 80, 40));
            d.DrawEllipse(Brushes.Gold, null, new(460, 120), 12, 12);
        }
        var b = new RenderTargetBitmap(640, 360, 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        var f = Frame.From(b);
        Zone Z(int i, int n) => new(i * 32d / 640, 6d / 360, n * 32d / 640, 34d / 360);
        var c = new Calibration { Aspect = 640d / 360 };
        f.Learn(c, Z(0, 5), "01234");
        f.Learn(c, Z(5, 5), "56789");
        c.Areas["Money"] = Z(1, 3);
        c.Areas["Round"] = Z(4, 1);
        c.Areas["Price"] = Z(5, 3);
        Zone button = new(420d / 640, 100d / 360, 80d / 640, 40d / 360);
        c.Areas["Playing"] = button with
        {
            Pattern = f.Patch(button)
        };
        Assert(f.Read(c, "Money") == 123 && f.Read(c, "Round") == 4 && f.Read(c, "Price") == 567, "Synthetic money, round and price");
        Assert(Reading.Stable(f, f, c).State == "Playing", "Stable state and readings");
        var blank = new Frame(640, 360, new byte[640 * 360 * 4]);
        Reject(() => Reading.Stable(f, blank, c), "Reject blank second frame");
        c.Areas["Defeat"] = c.Areas["Playing"];
        Reject(() => f.State(c), "Reject defeat");
        c.Digits["2"] = c.Digits["1"];
        Reject(() => f.Read(c, "Money"), "Reject ambiguous glyph");
        Reject(() => c.Size(640, 400), "Reject changed aspect");
        Zone map = new(.1, .2, .6, .7);
        var p = map.Inverse(map.Map(.4, .7));
        Assert(Math.Abs(p.X - .4) < 1e-6 && Math.Abs(p.Y - .7) < 1e-6, "Relative map round trip");
        Assert(Frame.From(Files.Image(Files.Png(b))).W == 640, "Portable PNG round trip");
        ScriptedChecks(f);
    }
}


