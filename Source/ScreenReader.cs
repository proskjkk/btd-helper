namespace Helper;

// Distances in this file use the reference playfield's coordinate system.
// Locate the board first, so a title bar, desktop margins and letterboxing are not OCR input.
record Board(Frame Frame, int Left, int Top, int Width)
{
    public double Scale => Width / 1680d;
    public Zone Region(double x, double y, double w, double h) =>
        new((Left + (x - 120) * Scale) / Frame.W, (Top + (y - 78) * Scale) / Frame.H, w * Scale / Frame.W, h * Scale / Frame.H);
    public Zone Map => Region(120, 78, 1434, 970);
    public bool Green(int x, int y)
    {
        var p = Region(x, y, 1, 1).Bounds(Frame.W, Frame.H);
        int i = (p.Y * Frame.W + p.X) * 4;
        return Frame.Pixels[i] < 75 && Frame.Pixels[i + 1] > 135 && Frame.Pixels[i + 1] > Frame.Pixels[i + 2] + 55;
    }
    public bool Tan(int x, int y)
    {
        var p = Region(x, y, 1, 1).Bounds(Frame.W, Frame.H);
        int i = (p.Y * Frame.W + p.X) * 4;
        return Math.Abs(Frame.Pixels[i + 2] - 192) < 14 && Math.Abs(Frame.Pixels[i + 1] - 151) < 14 && Math.Abs(Frame.Pixels[i] - 95) < 14;
    }
    public static Board Find(Frame f)
    {
        bool Edge(int x, int y)
        {
            int p = (y * f.W + x) * 4;
            return Math.Abs(f.Pixels[p] - 59) < 4 && Math.Abs(f.Pixels[p + 1] - 92) < 4 && Math.Abs(f.Pixels[p + 2] - 122) < 4;
        }
        for (int y = 0; y < f.H / 3; y++)
        {
            for (int x = 0; x < f.W;)
            {
                if (!Edge(x, y))
                {
                    x++;
                    continue;
                }
                int start = x++;
                while (x < f.W && Edge(x, y))
                    x++;
                int width = x - start;
                if (width < 900)
                    continue;
                int top = y + 1;
                while (top < f.H && Edge(start + width / 2, top))
                    top++;
                var b = new Board(f, start, top, width);
                if (top + 970 * b.Scale > f.H + 1)
                    continue;
                if (!b.Green(1650, 103) || !b.Green(1710, 138) || !b.Tan(1788, 118))
                    continue;
                if (!Edge(start + width / 2, Math.Min(f.H - 1, top + (int)Math.Round(971 * b.Scale))))
                    continue;
                return b;
            }
        }
        throw new InvalidDataException("No supported game frame found. Use a full, unobstructed screenshot or manual calibration.");
    }

    public string Panel()
    {
        bool PanelAt(int x) => Tan(x, 119) && Tan(x, 158) && Tan(x + 18, 176) && Tan(x + 18, 452);
        bool left = PanelAt(144), right = PanelAt(1194);
        Files.Check(!left || !right, "Conflicting panel positions.");
        return left ? "Left" : right ? "Right" : "Closed";
    }
    public Zone Cash(string panel) => Region(panel == "Left" ? 809 : 430, 101, 211, 35);
    public Zone Round(string panel) => Region(panel == "Right" ? 995 : 1379, 111, 94, 33);
    public Zone Upgrade(string panel, int path) => Region(panel == "Right" ? 1430 : 380, 565 + 145 * path, 82, 23);
    // Stop before the red sell button. Three wide digits already exceed 65 px.
    public Zone Sell(string panel) => Region(panel == "Right" ? 1241 : 191, 923, 128, 25);

    // Shop rows move continuously as the list scrolls. Find baselines from the glyphs themselves.
    List<(int Y, int? Left, int? Right)> cachedRows;
    public List<(int Y, int? Left, int? Right)> Shop()
    {
        if (cachedRows != null)
            return cachedRows;
        var rows = new List<(int, int?, int?)>();
        var left = GlyphReader.Components(Frame, Region(1578, 223, 90, 698), Scale, 20);
        var right = GlyphReader.Components(Frame, Region(1689, 223, 90, 698), Scale, 20);
        var centers = left.Concat(right).Select(x => x.Y + x.H / 2).Order().ToList();
        int last = -100;
        foreach (int center in centers)
        {
            if (center - last < 22 * Scale)
                continue;
            int? Column(List<InkBox> all)
            {
                var parts = all.Where(p => Math.Abs(p.Y + p.H / 2 - center) < 4 * Scale).OrderBy(p => p.X).ToList();
                if (parts.Count < 2)
                    return null;
                try
                {
                    double expectedX=Left+((all==left ? 1622.5 : 1733.5)-120)*Scale;
                    double mid=(parts[0].X+parts[^1].X+parts[^1].W)/2d;
                    Files.Check(Math.Abs(mid-expectedX)<=4*Scale,"Shop amount is not centered.");
                    var band=new Int32Rect((int)(expectedX-44*Scale),center-(int)(9*Scale),(int)(88*Scale),(int)(18*Scale));
                    GlyphReader.CheckSurface(Frame,band,Scale);
                    int price=GlyphReader.Amount(Frame,parts,Scale,true,20);
                    Files.Check(price>0,"Price is unclear.");
                    return price;
                }
                catch (InvalidDataException) { return null; }
            }
            int? l = Column(left), r = Column(right);
            if (l == null && r == null)
                continue;
            int ry = (int)Math.Round((center - Top) / Scale + 78);
            rows.Add((ry, l, r));
            last = center;
        }
        return cachedRows = rows;
    }
    public int PriceAt(Zone price)
    {
        double x = (price.Center.X * Frame.W - Left) / Scale + 120;
        double y = (price.Center.Y * Frame.H - Top) / Scale + 78;
        if (x >= 1570 && x <= 1789)
        {
            var rows = Shop().Where(p => Math.Abs(p.Y - y) < 15).ToArray();
            Files.Check(rows.Length == 1, "The calibrated shop price moved or is unclear.");
            int? priceRead = x < 1676 ? rows[0].Left : rows[0].Right;
            return priceRead ?? throw new InvalidDataException("Shop price unreadable. Check the selected item.");
        }
        var panel = Panel();
        Files.Check(panel != "Closed" && Math.Abs(x - (panel == "Right" ? 1470 : 420)) <= 48, "Confirm the upgrade panel side and selected monkey.");
        int path = (int)Math.Round((y - 576) / 145);
        Files.Check(path >= 0 && path <= 2 && Math.Abs(y - 576 - path * 145) < 15, "Calibrate the center of the price.");
        return GlyphReader.Read(Frame, Upgrade(panel, path), Scale, true, 20);
    }
    public int Money()
    {
        var region = Cash(Panel());
        var parts = GlyphReader.Components(Frame, region, Scale, 27);
        // Snow behind a thousands separator can enter the crop from above.
        // The digits have a dark outline. Only discard a top-edge component
        // when it continues into the scenery and sits between two full digits.
        var bounds = Frame.Rect(region);
        GlyphReader.CheckSurface(Frame,bounds,Scale);
        for (int i = parts.Count - 2; i >= 2; i--)
        {
            var piece = parts[i];
            var before = parts[i - 1];
            var after = parts[i + 1];
            if (piece.Y != bounds.Y || before.H < 21 * Scale || after.H < 21 * Scale ||
                after.X - before.X - before.W >= 18 * Scale)
                continue;
            if (GlyphReader.ExtendsAbove(Frame, piece, Scale))
                parts.RemoveAt(i);
        }
        Files.Check(parts.Count >= 2 && parts[0].X - Frame.Rect(region).X < 12 * Scale, "Cash position changed. Use manual calibration.");
        return GlyphReader.Amount(Frame, parts, Scale, true, 27);
    }
    public int CurrentRound()
    {
        var region = Round(Panel());
        GlyphReader.CheckSurface(Frame,Frame.Rect(region),Scale);
        var parts = GlyphReader.Components(Frame, region, Scale, 27);
        Files.Check(parts.Count is >= 1 and <= 3 && Frame.Rect(region).X + Frame.Rect(region).Width - parts[^1].X - parts[^1].W < 10 * Scale, "Round display moved. Use manual calibration.");
        return GlyphReader.Amount(Frame, parts, Scale, false, 27);
    }
    public ScreenReport Inspect(Calibration overrides=null)
    {
        var panel = Panel();
        int Number(string field,Func<int> read)=>overrides?.Corrections.Contains(field)==true ? Frame.Read(overrides,field) : read();
        int cash=Number("Money",Money), round=Number("Round",CurrentRound);
        Files.Check(round > 0 && round <= 9999, "Round is uncertain.");
        var result = new ScreenReport(this, panel, cash, round);
        if (panel != "Closed")
        {
            foreach (var i in Enumerable.Range(0, 3))
            {
                var region = Upgrade(panel, i);
                result.Add(new[] { "Top upgrade", "Middle upgrade", "Bottom upgrade" }[i], region, 20);
            }
            result.Add("Sell value", Sell(panel), 22);
        }
        result.Prices.AddRange(Shop());
        return result;
    }
}
class ScreenReport(Board board, string panel, int cash, int round)
{
    public Board Board => board;
    public string Panel => panel;
    public int Cash => cash;
    public int Round => round;
    public List<(string Label, int? Amount)> Details = new();
    public List<(int Y, int? Left, int? Right)> Prices = new();
    public void Add(string label, Zone region, int height)
    {
        int? number = null;
        try
        {
            number = GlyphReader.Read(board.Frame, region, board.Scale, true, height);
        }
        catch (InvalidDataException) { }
        Details.Add((label, number));
    }
    public override string ToString() => $"Money {Cash} | Round {Round} | Panel {Panel} | " +
        (Details.Count > 0 ? string.Join(", ", Details.Select(x => x.Label + " " + x.Amount)) + " | " : "") + "Shop " +
        string.Join(", ", Prices.Select(p => $"{p.Left}/{p.Right}"));
}
record InkBox(int X, int Y, int W, int H, int Area);
static class GlyphReader
{
    public static bool ExtendsAbove(Frame frame, InkBox box, double scale)
    {
        int depth = Math.Max(2, (int)Math.Round(3 * scale));
        if (box.Y < depth) return false;
        int connected = 0;
        for (int x = box.X; x < box.X + box.W; x++)
        {
            int y = box.Y;
            while (y >= box.Y - depth && Ink(frame, x, y)) y--;
            if (y < box.Y - depth) connected++;
        }
        return connected >= Math.Max(2, box.W / 4);
    }
    static bool Ink(Frame f, int x, int y)
    {
        int a = (y * f.W + x) * 4;
        return f.Pixels[a] >= 202 && f.Pixels[a + 1] >= 202 && f.Pixels[a + 2] >= 202;
    }
    public static List<InkBox> Components(Frame f, Zone z, double scale, int expected)
    {
        var r = f.Rect(z);
        int w = r.Width, h = r.Height;
        var seen = new bool[w * h];
        var todo = new Queue<int>();
        var list = new List<InkBox>();
        for (int pos = 0; pos < seen.Length; pos++)
        {
            if (seen[pos])
                continue;
            int x0 = pos % w, y0 = pos / w;
            if (!Ink(f, x0 + r.X, y0 + r.Y))
                continue;
            int left = x0, right = x0, top = y0, bottom = y0, count = 0;
            todo.Enqueue(pos);
            seen[pos] = true;
            while (todo.Count > 0)
            {
                int k = todo.Dequeue(), x = k % w, y = k / w;
                left = Math.Min(x, left);
                right = Math.Max(x, right);
                top = Math.Min(y, top);
                bottom = Math.Max(y, bottom);
                count++;
                for (int ny = Math.Max(0, y - 1); ny <= Math.Min(y + 1, h - 1); ny++)
                    for (int nx = Math.Max(0, x - 1); nx <= Math.Min(x + 1, w - 1); nx++)
                    {
                        int a = ny * w + nx;
                        if (seen[a] || !Ink(f, nx + r.X, ny + r.Y))
                            continue;
                        todo.Enqueue(a);
                        seen[a] = true;
                    }
            }
            int gh = bottom - top + 1, gw = right - left + 1;
            if (gh < expected * .51 * scale || gh > expected * 1.26 * scale || gw < expected * .30 * scale || gw > expected * 1.05 * scale || count < .12 * Math.Pow(expected * scale, 2))
                continue;
            list.Add(new(left + r.X, top + r.Y, gw, gh, count));
        }
        return list.OrderBy(p => p.X).ToList();
    }
    // Store coverage features, not the supplied screen images. Supersampling reduces edge jitter.
    public static byte[] Shape(Frame f, InkBox b)
    {
        var values = new byte[193];
        for (int row = 0; row < 16; row++)
        for (int col = 0; col < 12; col++)
        {
            int filled = 0;
            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
                if (Ink(f, b.X + (col * 8 + 2 * i + 1) * b.W / 96, b.Y + (row * 8 + 2 * j + 1) * b.H / 128))
                    filled++;
            values[row * 12 + col] = (byte)filled;
        }
        values[192] = (byte)Math.Round(b.W * 100d / b.H);
        return values;
    }
    static readonly Lazy<Dictionary<string, List<byte[]>>> Examples = new(() =>
    {
        using var data = typeof(GlyphReader).Assembly.GetManifestResourceStream("GameDigits");
        return JsonSerializer.Deserialize<Dictionary<string, List<byte[]>>>(data);
    });
    static double Diff(byte[] a, byte[] b)
    {
        double total = 0;
        for (int i = 0; i < 192; i++)
            total += Math.Abs(a[i] - b[i]);
        return total / (192 * 16) + Math.Abs(a[192] - b[192]) * .003;
    }
    public static string Classify(Frame f, InkBox box)
    {
        var shape = Shape(f, box);
        var best = Examples.Value.Select(pair => (pair.Key, Distance: pair.Value.Min(g => Diff(shape, g)))).OrderBy(i => i.Distance).Take(2).ToArray();
        Files.Check(best[0].Distance < .124 && best[1].Distance - best[0].Distance > .024,
            "A digit is unclear. Check the display.");
        return best[0].Key;
    }
    // A flat block spanning most of a digit cannot be explained by its thin outline.
    // Ignore alpha: BitBlt does not guarantee meaningful alpha bytes.
    internal static void CheckSurface(Frame f,Int32Rect area,double scale)
    {
        int span=Math.Max(5,(int)Math.Round(8*scale));
        int depth=Math.Max(6,(int)Math.Round(11*scale));
        int[] runs=new int[area.Width];
        for(int y=0;y<area.Height;y++)
        {
            int horizontal=0;
            for(int x=0;x<area.Width;x++)
            {
                int i=4*((area.Y+y)*f.W+area.X+x);
                bool dark=f.Pixels[i]<32 && f.Pixels[i+1]<32 && f.Pixels[i+2]<32;
                runs[x]=dark ? runs[x]+1 : 0;
                horizontal=runs[x]>=depth ? horizontal+1 : 0;
                Files.Check(horizontal<span,"Number covered. Clear the display and try again.");
            }
        }
    }
    public static int Amount(Frame f, List<InkBox> parts, double scale, bool currency, int expected)
    {
        Files.Check(parts.Count > (currency ? 1 : 0) && parts.Count <= 9, "Unclear digit count.");
        string digits = "";
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            var label = Classify(f, p);
            if (i == 0 && currency)
            {
                Files.Check(label == "$", "Currency mark missing.");
                continue;
            }
            Files.Check(label != "$" && p.H >= expected * .79 * scale && p.H <= expected * 1.15 * scale, "Clipped number.");
            if (i > 0)
            {
                var prev = parts[i - 1];
                int gap = p.X - prev.X - prev.W;
                Files.Check(gap >= 0 && gap < .68 * expected * scale && Math.Abs(p.Y + p.H / 2 - prev.Y - prev.H / 2) < .21 * expected * scale, "Ambiguous digit spacing.");
            }
            // On this HUD the currency glyph is followed by groups of three.
            // A missing suffix shifts a surviving separator out of its group.
            if(currency && expected==27 && i>1)
            {
                int space=p.X-parts[i-1].X-parts[i-1].W;
                bool group=(parts.Count-i)%3==0;
                Files.Check(group ? space>=8*scale : space<8*scale,"Incomplete money grouping.");
            }
            digits += label;
        }
        Files.Check(digits.Length <= 8 && (digits.Length == 1 || digits[0] != '0'), "Invalid digits.");
        return int.Parse(digits);
    }
    public static int Read(Frame f, Zone region, double scale, bool currency, int height)
    {
        var parts=Components(f,region,scale,height);
        var band=f.Rect(region);
        // The sell amount is left aligned with variable padding before the currency mark.
        if(height==22 && parts.Count>0) { band.Width-=parts[0].X-band.X; band.X=parts[0].X; }
        CheckSurface(f,band,scale);
        if(height==20 && parts.Count>0)
            Files.Check(Math.Abs((parts[0].X+parts[^1].X+parts[^1].W)/2d-region.Center.X*f.W)<5*scale,"Unclear upgrade price.");
        return Amount(f,parts,scale,currency,height);
    }
}







