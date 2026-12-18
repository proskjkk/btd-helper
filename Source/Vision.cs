namespace Helper;

record Zone(double X, double Y, double W, double H, byte[] Pattern = null)
{
    public Int32Rect Bounds(int w, int h) => new((int)Math.Round(X * w), (int)Math.Round(Y * h), Math.Max(1, (int)Math.Round(W * w)), Math.Max(1, (int)Math.Round(H * h)));
    public Point Center => new(X + W / 2, Y + H / 2);
    public Point Map(double x, double y) => new(X + x * W, Y + y * H);
    public Point Inverse(Point p) => new((p.X - X) / W, (p.Y - Y) / H);
}
class Calibration
{
    public int Version;
    public DisplayProfile Display;
    public InterfaceProfile Interface;
    public Dictionary<string,ShopReference> Shop=new();
    public HashSet<string> Corrections=new();
    public string ActionEvidence="Not verified";
    public string Origin = "Manual";
    public double Aspect;
    public bool TrackBoard;
    public Dictionary<string, Zone> Areas = new();
    public Dictionary<string, List<byte[]>> Digits = new();
    public Dictionary<string, string> Shortcuts = new();
    public Zone Get(string id) => Areas.TryGetValue(id, out var z) ? z : throw new InvalidOperationException("Missing control. Continue game setup.");
    public void Size(int w, int h)
    {
        if(Display!=null) Files.Check(AutoProfile.Compatible(Display,w,h,0),"Window size or recognition library changed. Repeat automatic setup.");
        Files.Check(w >= 300 && h >= 200 && Aspect > 0 && Math.Abs((double)w / h / Aspect - 1) < .012, "Client aspect ratio changed. Recalibrate.");
    }
    public Dictionary<string, string> Bindings = new();
    public string Signature(Plan p, Step a) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new
        {
            p.Map,
            a.Id,
            a.Target,
            a.Kind,
            a.Item,
            a.X,
            a.Y
        })));
    public void CheckStep(Plan p, Step a)
    {
        Files.Check(Bindings.GetValueOrDefault(a.Id) == Signature(p, a), "Recalibrate the edited action for " + a.Target + ".");
    }
    public static string[] Basic = ["Play area", "Money", "Round", "Round limit", "Playing", "Between rounds", "Round button", "Victory", "Defeat", "Banana", "Crate"];
}
class Frame
{
    public readonly long Identity=Evidence.Next();
    public readonly DateTimeOffset At=DateTimeOffset.UtcNow;
    Board cachedBoard;
    public readonly int W, H; public readonly byte[] Pixels;
    public Frame(int w, int h, byte[] pixels)
    {
        W = w;
        H = h;
        Pixels = pixels;
    }
    public static Frame From(BitmapSource b)
    {
        var converted = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0);
        var bytes = new byte[b.PixelWidth * b.PixelHeight * 4];
        converted.CopyPixels(bytes, b.PixelWidth * 4, 0);
        return new(b.PixelWidth, b.PixelHeight, bytes);
    }
    public BitmapSource Bitmap()
    {
        var b = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgr32, null, Pixels, W * 4);
        b.Freeze();
        return b;
    }
    public Int32Rect Rect(Zone z)
    {
        var r = z.Bounds(W, H);
        Files.Check(r.X >= 0 && r.Y >= 0 && r.Width > 0 && r.Height > 0 && r.X + r.Width <= W + 1 && r.Y + r.Height <= H + 1, "Region outside game.");
        r.Width = Math.Min(W - r.X, r.Width);
        r.Height = Math.Min(H - r.Y, r.Height);
        return r;
    }
    // Fixed-size RGB samples keep the reference independent of physical pixel dimensions.
    public byte[] Patch(Zone z)
    {
        var r = Rect(z);
        const int n = 24;
        byte[] result = new byte[n * n * 3];
        int i = 0;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int a = ((r.Y + (2 * y + 1) * r.Height / (2 * n)) * W + r.X + (2 * x + 1) * r.Width / (2 * n)) * 4;
                for (int c = 0; c < 3; c++)
                    result[i++] = Pixels[a + c];
            }
        return result;
    }
    public bool Match(Zone z)
    {
        if (z?.Pattern == null)
            return false;
        var sample = Patch(z);
        int sum = 0, large = 0;
        for (int i = 0; i < sample.Length; i++)
        {
            var diff = Math.Abs(z.Pattern[i] - sample[i]);
            sum += diff;
            if (diff > 48)
                large++;
        }
        return sum < sample.Length * 11 && large < sample.Length * .055;
    }
    public bool Match(Calibration c, string key) => c.Areas.TryGetValue(key, out var z) && Match(z);
    public string State(Calibration c)
    {
        c.Size(W, H);
        bool win=Match(c,"Victory"), loss=Match(c,"Defeat");
        Files.Check(!win || !loss,"Conflicting end states.");
        if(win || loss) throw new GameEnded(win ? "Victory" : "Defeat");
        var running = Match(c, "Playing");
        var idle = Match(c, "Between rounds");
        if (running == idle)
            throw new InvalidOperationException("Unknown or conflicting game state.");
        return idle ? "Between rounds" : "Playing";
    }
    // Label connected vertical runs of bright, low-saturation glyphs. Skip small comma marks.
    public List<byte[]> Glyphs(Zone zone)
    {
        var r = Rect(zone);
        bool Ink(int x, int y)
        {
            int a = ((y + r.Y) * W + x + r.X) * 4;
            return Pixels[a] >= 178 && Pixels[a + 1] >= 178 && Pixels[a + 2] >= 178;
        }
        bool Has(int x)
        {
            for (int y = 0; y < r.Height; y++)
                if (Ink(x, y))
                    return true;
            return false;
        }
        var list = new List<byte[]>();
        int pos = 0;
        while (pos < r.Width)
        {
            if (!Has(pos))
            {
                pos++;
                continue;
            }
            int start = pos, top = r.Height, bottom = -1;
            while (pos < r.Width && Has(pos))
            {
                for (int y = 0; y < r.Height; y++)
                    if (Ink(pos, y))
                    {
                        top = Math.Min(top, y);
                        bottom = Math.Max(bottom, y);
                    }
                pos++;
            }
            int gh = bottom - top + 1, gw = pos - start;
            if (gh < r.Height * .32 && bottom > r.Height * .65)
                continue;
            Files.Check(gh >= 6 && gh >= r.Height * .45 && gw < gh * 1.4 && list.Count < 8, "Unclear or merged digits.");
            var glyph = new byte[217];
            glyph[216] = (byte)Math.Round(gw * 100d / gh);
            for (int j = 0; j < 18; j++)
                for (int i = 0; i < 12; i++)
                    glyph[j * 12 + i] = (byte)(Ink(start + (2 * i + 1) * gw / 24, top + (2 * j + 1) * gh / 36) ? 1 : 0);
            list.Add(glyph);
        }
        Files.Check(list.Count > 0, "No readable digits.");
        return list;
    }
    public void Learn(Calibration cal, Zone z, string digits)
    {
        var parts = Glyphs(z);
        Files.Check(digits.Length == parts.Count && digits.All(char.IsAsciiDigit), "Label each digit exactly. Exclude symbols.");
        for (int i = 0; i < parts.Count; i++)
        {
            var key = digits[i].ToString();
            if (!cal.Digits.TryGetValue(key, out var items))
                items = cal.Digits[key] = new();
            if (items.Count >= 32)
                items.RemoveAt(0);
            items.Add(parts[i]);
        }
    }
    static double Distance(byte[] a, byte[] b)
    {
        int diff = 0;
        for (int i = 0; i < 216; i++)
            diff += a[i] ^ b[i];
        return diff / 216d + Math.Abs(a[216] - b[216]) * .003;
    }
    public int Read(Calibration c, string id)
    {
        if (c.TrackBoard && !c.Corrections.Contains(id) && (id == "Round" || id == "Money" || id.StartsWith("Price /")))
        {
            var board = cachedBoard ??= Board.Find(this);
            if(c.Display!=null){
                c.Size(W,H);
                Files.Check(board.Map==(c.Get("Play area") with {Pattern=null}),"Layout shifted. Repeat automatic setup.");
            }
            Files.Check(Math.Abs(board.Width - W) <= 2 && board.Left <= 1, "Unexpected desktop margins.");
            return id switch
            {
                "Round" => board.CurrentRound(),
                "Money" => board.Money(),
                _ => board.PriceAt(c.Get(id))
            };
        }
        Files.Check(c.Digits.Count == 10, "Teach digits 0 to 9 before screen reading.");
        int value = 0;
        foreach (var part in Glyphs(c.Get(id)))
        {
            var scores = c.Digits.Select(k => (k.Key, Score: k.Value.Min(p => Distance(part, p)))).OrderBy(q => q.Score).Take(2).ToArray();
            Files.Check(scores[0].Score < .115 && scores[1].Score - scores[0].Score > .031, "Uncertain digits in " + id + ".");
            value = checked(value * 10 + int.Parse(scores[0].Key));
        }
        return value;
    }
    public Point? Drop(Calibration c, string id)
    {
        var z = c.Get(id);
        var area = Rect(c.Get("Play area"));
        var size = Rect(z);
        int sx = Math.Max(1, size.Width / 12), sy = Math.Max(1, size.Height / 12);
        // Reject most offsets using a few interior samples before comparing the full template.
        for (int y = area.Y; y + size.Height <= area.Y + area.Height; y += sy)
            for (int x = area.X; x + size.Width <= area.X + area.Width; x += sx)
            {
                int error = 0;
                for (int j = 6; j <= 18; j += 6)
                {
                    int i = ((y + (2 * j + 1) * size.Height / 48) * W + x + 25 * size.Width / 48) * 4;
                    for (int ch = 0; ch < 3; ch++)
                        error += Math.Abs(Pixels[i + ch] - z.Pattern[(j * 24 + 12) * 3 + ch]);
                }
                if (error > 125)
                    continue;
                var candidate = z with
                {
                    X = (double)x / W,
                    Y = (double)y / H
                };
                if (Match(candidate))
                    return candidate.Center;
            }
        return null;
    }
}
record Reading(int Cash, int Round, int Limit, string State)
{
    public static Reading Read(Frame f, Calibration c) => new(f.Read(c, "Money"), f.Read(c, "Round"), c.Areas.ContainsKey("Round limit") ? f.Read(c, "Round limit") : 0, f.State(c));
    public static Reading Stable(Frame a, Frame b, Calibration c, Evidence captures=null)
    {
        // Pure fixture comparisons may reuse one bitmap. Live supplies capture sequence numbers.
        var evidence=captures ?? new Evidence(Evidence.Next(),Evidence.Next(),DateTimeOffset.UtcNow,DateTimeOffset.UtcNow);
        var state=evidence.Compare(a.State(c),b.State(c),"Game state");
        Observation<int?> Get(string key) => evidence.Observe(()=>a.Read(c,key),()=>b.Read(c,key),key,key!="Money");
        var money=Get("Money");
        var round=Get("Round");
        int limit=c.Areas.ContainsKey("Round limit") ? Get("Round limit").Require().Value : 0;
        int r=round.Require().Value;
        Files.Check(limit==0 || r<=limit,"Round exceeds the game limit.");
        return new(money.Require().Value,r,limit,state.Require());
    }
}


