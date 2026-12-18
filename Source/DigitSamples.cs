namespace Helper;

static class DigitSamples
{
    public static int Run(string folder)
    {
        string report = Path.Combine(folder, "training.log");
        File.WriteAllText(report, "");
        void Write(string line) => File.AppendAllText(report, line + "\n");
        try
        {
            var dict = new Dictionary<string, List<byte[]>>();
            foreach (int n in new[] { 1, 4 })
            {
                var f = Frame.From(Files.Image(Convert.ToBase64String(File.ReadAllBytes(Path.Combine(folder, n + ".png")))));
                var b = Board.Find(f);
                Write($"{b.Left} {b.Top} {b.Width} {b.Panel()}");
                void Label(Zone z, int size, string value)
                {
                    var parts = GlyphReader.Components(f, z, b.Scale, size);
                    Write(value + " " + string.Join(" ", parts.Select(p => $"{p.X}:{p.Y}({p.W}x{p.H})")));
                    Files.Check(parts.Count == value.Length, "Missing training glyph.");
                    for (int i = 0; i < parts.Count; i++)
                    {
                        string key = value[i].ToString();
                        if (!dict.ContainsKey(key))
                            dict[key] = new();
                        dict[key].Add(GlyphReader.Shape(f, parts[i]));
                    }
                }
                Label(b.Cash("Closed"), 27, n == 1 ? "$9999999" : "$9621488");
                Label(b.Round("Closed"), 27, "1");
                int[] y = n == 1 ? [338, 469, 600, 730, 861] : [241, 372, 503, 634, 765, 895];
                string[] values = n == 1 ? ["920", "170", "220", "320", "220", "340", "190", "255", "300", "275"] : ["2125", "340", "470", "340", "255", "175", "945", "850", "1000", "300", "210", "720"];
                for (int i = 0; i < y.Length; i++)
                for (int j = 0; j < 2; j++)
                    Label(b.Region(1578 + 111 * j, y[i] - 11, 90, 23), 20, "$" + values[2 * i + j]);
            }
            Write("Training classes " + string.Join(" ", dict.Keys));
            File.WriteAllText(Path.Combine(folder, "digits.json"), JsonSerializer.Serialize(dict));
            return 0;
        }
        catch (Exception e) { Write(e.ToString()); return 1; }
    }
}

