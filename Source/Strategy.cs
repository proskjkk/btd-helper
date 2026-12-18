using Microsoft.Win32;
namespace Helper;

static class Files
{
    public static string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BTD6 Helper");
    public static T Read<T>(string file)
    {
        if (new FileInfo(file).Length > 64 * 1024 * 1024)
            throw new InvalidDataException("File exceeds 64 MB.");
        return JsonSerializer.Deserialize<T>(File.ReadAllText(file), Json) ?? throw new InvalidDataException("Empty file.");
    }
    public static void Write<T>(string file, T data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        var tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(data, Json);
            if (bytes.Length > 64 * 1024 * 1024)
                throw new InvalidDataException("File exceeds 64 MB.");
            File.WriteAllBytes(tmp, bytes);
            File.Move(tmp, file, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    public static void Check(bool ok, string error)
    {
        if (!ok)
            throw new InvalidDataException(error);
    }
    public static BitmapSource Image(string data)
    {
        using var m = new MemoryStream(Convert.FromBase64String(data));
        var decoder = new PngBitmapDecoder(m, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnDemand);
        var frame = decoder.Frames[0];
        Check((long)frame.PixelWidth * frame.PixelHeight <= 16000000, "Map exceeds 16 megapixels.");
        var bitmap = new WriteableBitmap(frame);
        bitmap.Freeze();
        return bitmap;
    }
    public static string Png(BitmapSource bitmap)
    {
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        png.Save(stream);
        return Convert.ToBase64String(stream.ToArray());
    }
    public static Plan Import(string path)
    {
        var p = Read<Plan>(path);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
        foreach (string k in new[] { "Name", "Version", "Map", "Mode", "Actions" })
            Check(doc.RootElement.TryGetProperty(k, out _), "Missing " + k);
        foreach (var row in doc.RootElement.GetProperty("Actions").EnumerateArray())
            foreach (string k in new[] { "Kind", "Target", "Id", "Item", "X", "Y" })
                Check(row.TryGetProperty(k, out _), "Missing " + k);
        Planner.Validate(p, false);
        if (p.Image != "")
            Image(p.Image);
        return p;
    }
}
class Planner
{
    public Plan Plan; public string Mode;
    public HashSet<string> Done = new();
    public Dictionary<string, List<string>> Needs = new();
    public Planner(Plan plan, string mode)
    {
        Plan = plan;
        Mode = mode;
        Needs = Validate(plan, true, mode);
    }
    public static Dictionary<string, List<string>> Validate(Plan p, bool play = false, string mode = null)
    {
        void Check(bool ok, string error) => Files.Check(ok, error);
        bool Name(string s) => !string.IsNullOrWhiteSpace(s) && s.Length <= 100 && !s.Any(char.IsControl);
        Check(p.Version == 1 && Name(p.Name) && Name(p.Map) && Modes.Contains(p.Mode) && p.Image != null && p.Image.Length < 24000000, "Invalid strategy, map, version or image.");
        Check(p.Actions != null && p.Actions.Count <= 1000 && (!play || p.Actions.Count > 0), "Use 1 to 1,000 actions for playback.");
        var links = new Dictionary<string, List<string>>();
        var last = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var paths = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
        var sold = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ids = new HashSet<string>();
        bool hero = false;
        int group = 0;
        foreach (var a in p.Actions)
        {
            Check(a != null && Guid.TryParseExact(a.Id, "N", out _) && ids.Add(a.Id) && Kinds.Contains(a.Kind) && Name(a.Target) && Name(a.Item) && a.Note != null && a.Note.Length < 512 && Methods.Take(2).Contains(a.Method), "Invalid action, target or identifier.");
            Check(a.X is >= 0 and <= 1 && a.Y is >= 0 and <= 1 && new[] { a.Price, a.Round, a.Money, a.Priority, a.Group }.All(v => v >= 0 && v <= 99999999) && a.Group > 0, "Invalid coordinates, condition or group.");
            Check(!play || !a.Review, "Review " + a.Target + " in Editor first.");
            Check(a.After == "" || a.After != null && a.After != a.Id && ids.Contains(a.After), "Dependencies must point to earlier actions.");
            Check((mode ?? p.Mode) != "Mixed" || a.Group >= group, "Mixed groups must be in increasing order.");
            group = a.Group;
            var deps = links[a.Id] = new();
            if (a.After != "")
                deps.Add(a.After);
            if (a.Place)
            {
                Check(!paths.ContainsKey(a.Target), "Use a unique monkey ID for " + a.Target + ".");
                if (a.Kind == Kinds[5])
                {
                    Check(!hero, "Only one hero placement is supported.");
                    hero = true;
                }
                paths.Add(a.Target, new int[3]);
                last[a.Target] = a.Id;
            }
            else if (a.Kind == Kinds[1] || a.Kind == Kinds[2] || a.Kind == Kinds[3])
            {
                Check(last.ContainsKey(a.Target) && !sold.Contains(a.Target), "Place " + a.Target + " before " + a.Label + ".");
                deps.Add(last[a.Target]);
                last[a.Target] = a.Id;
                if (a.Kind == Kinds[2])
                    sold.Add(a.Target);
                if (a.Kind == Kinds[1])
                {
                    int path = Array.IndexOf(new[] { "Top", "Middle", "Bottom" }, a.Item);
                    Check(path >= 0, "Choose an upgrade path.");
                    var levels = paths[a.Target];
                    levels[path]++;
                    Check(levels.Max() <= 5 && levels.Count(x => x > 2) <= 1 && levels.Count(x => x > 0) <= 2, "Invalid upgrade path on " + a.Target + ".");
                }
            }
        }
        return links;
    }
    public IEnumerable<Step> Candidates()
    {
        var pending = Plan.Actions.Where(a => !Done.Contains(a.Id)).ToList();
        if (pending.Count == 0)
            return [];
        if (Mode == Modes[0])
            return pending.Take(1);
        return pending.Where(a => (Mode != Modes[2] || a.Group == pending[0].Group) && Needs[a.Id].All(Done.Contains)).OrderByDescending(a => a.Priority);
    }
    public Decision Decide(int money, int round, int reserve, Func<Step, Inspection> inspect)
    {
        Decision waiting = null, selection = null;
        foreach(var a in Candidates())
        {
            if(round < a.Round || money < a.Money)
            {
                waiting ??= new(Eligibility.Waiting,a,round<a.Round ? "Round ≥ "+a.Round : "Money ≥ "+a.Money);
                continue;
            }
            var info = inspect(a);
            var answer = new Decision(info.Status,a,info.Reason);
            if(info.Status == Eligibility.Waiting) { waiting ??= answer; continue; }
            if(info.Status == Eligibility.Uninspected) { selection ??= answer; continue; }
            if(info.Status != Eligibility.Eligible) return answer;
            if(a.Buy && info.Price is not > 0)
                return new(Eligibility.Uncertain,a,"Check the price for "+a.Target);
            long need = a.Buy ? (long)info.Price.Value + reserve : 0;
            if(money < need) { waiting ??= new(Eligibility.Waiting,a,"Money ≥ "+need); continue; }
            return selection ?? answer;
        }
        return selection ?? waiting ?? new(Eligibility.Complete,null,"Strategy complete");
    }
    public Step Pick(int money, int round, int reserve, Func<Step,int?> price, Func<Step,bool> ready, out string why)
    {
        var d=Decide(money,round,reserve,a=>ready(a) ? new(Eligibility.Eligible,a.Buy ? price(a) : null,"") :
            new(Eligibility.Waiting,null,a.Item+" ready"));
        why=d.Reason;
        if(d.Status==Eligibility.Uncertain) throw new InvalidOperationException(why);
        return d.Status==Eligibility.Eligible ? d.Step : null;
    }
    public void Verify(Step a, string observedTarget, bool changed)
    {
        if (!changed || observedTarget != a.Target || !Candidates().Contains(a))
            throw new InvalidOperationException("Action unverified. Inspect " + a.Target + ".");
        Done.Add(a.Id);
    }
}
partial class Shell
{
    class Prefs
    {
        public Options Settings = new(); public AssistPreferences Assist = new();
    }
    string FileFor(string name) => Path.Combine(Files.Home, name);
    string Saved => "strategies.json";
    bool preferencesBlocked,strategiesBlocked;
    partial void LoadLocal()
    {
        if (test) return;
        ReadLocalData();
    }
    void ReadLocalData()
    {
        try
        {
            if (File.Exists(FileFor("settings.json")))
            {
                var data = Files.Read<Prefs>(FileFor("settings.json"));
                o = data.Settings;
                assist = data.Assist;
                Files.Check(o != null && assist != null && Themes.Contains(o.Theme) && Methods.Contains(o.Input) && Modes.Contains(o.Mode) && Progression.Contains(o.Rounds) && new[]{o.Stop,o.Record,o.Recovery}.All(k=>Enum.TryParse<Key>(k,out var value) && value>=Key.F1 && value<=Key.F11) && o.Interval is >= 150 and <= 3000 && o.Speed is >= 120 and <= 5000 && o.Opacity is >= 35 and <= 100 && assist.Limit is >= 1 and <= 99, "Invalid preferences.");
            }
        }
        catch(Exception e) { preferencesBlocked=true; o=new(); assist=new(); Warn("Preferences preserved on disk. "+e.Message); }
        try {
            if(File.Exists(FileFor("calibration.json"))) cal=Profiles.Read(FileFor("calibration.json"));
        }
        catch(Exception e) { Warn("Game setup needs updating. "+e.Message); }
        try {
            if (File.Exists(FileFor(Saved)))
            {
                var items = Files.Read<List<Plan>>(FileFor(Saved));
                foreach (var p in items) {
                    Planner.Validate(p);
                    if(p.Image!="") Files.Image(p.Image);
                }
                if (items.Count > 0)
                {
                    plans = items;
                    plan = Copy(items[0]);
                    selected = 0;
                    status.Text = "Simulation  ·  " + plan.Name;
                }
            }
        }
        catch (Exception ex) { strategiesBlocked=true; Warn("Strategies preserved on disk. Repair the file before saving. "+ex.Message); }
        plan = Copy(plan);
    }
    partial void SaveOptions()
    {
        if(preferencesBlocked) { status.Text="Settings file needs repair · Changes not saved"; return; }
        if (!test)
            Guard(() => Files.Write(FileFor("settings.json"), new Prefs { Settings = o, Assist = assist }));
    }
    partial void WriteLog(string item)
    {
        if (!test)
            try
            {
                Directory.CreateDirectory(Files.Home);
                var f = FileFor("activity.log");
                if (File.Exists(f) && new FileInfo(f).Length > 1000000)
                    File.Move(f, f + ".old", true);
                File.AppendAllText(f, item + "\n");
            }
            catch (IOException) { }
    }
    bool CanLeave() => !dirty || Yes("Discard unsaved changes to " + plan.Name + "?");
    void SelectPlan(Plan item)
    {
        if (!hasMacro)
        {
            state = "Stopped";
            run = null;
            action = next = waiting = "—";
        }
        plan = Copy(item);
        selected = 0;
        dirty = false;
        mode = plan.Mode;
        Navigate(page);
        status.Text = source + "  ·  " + plan.Name;
    }
    partial void Switch(string name)
    {
        if (plan.Name == name)
            return;
        if (engaged)
        {
            Warn("End the active session before switching strategies.");
            Navigate(page);
            return;
        }
        if (CanLeave())
            SelectPlan(plans.First(p => p.Name == name));
        else
            Navigate(page);
    }
    void SavePlans(List<Plan> items) { Files.Check(!strategiesBlocked,"Repair the saved strategy file first."); Files.Write(FileFor(Saved),items); }
    void Store(Plan item, string replace = null)
    {
        Planner.Validate(item);
        var items = plans.Where(p => p.Name != replace).ToList();
        Files.Check(!items.Any(p => string.Equals(item.Name, p.Name, StringComparison.OrdinalIgnoreCase)), "This name already exists.");
        items.Insert(0, Copy(item));
        if (!test)
            SavePlans(items);
        plans = items;
        SelectPlan(item);
    }
    partial void Manage(string cmd) => Guard(() =>
    {
        if (engaged && cmd != "Save" && cmd != "Export")
        {
            Warn("End the active session before changing strategies.");
            return;
        }
        switch (cmd)
        {
            case "Export":
                {
                    Planner.Validate(plan);
                    var d = new SaveFileDialog { Filter = "Strategy (*.json)|*.json", FileName = "Strategy.json" };
                    if (d.ShowDialog(this) == true)
                    { Files.Write(d.FileName, plan); status.Text="Strategy exported · Game setup stays on this PC"; }
                    break;
                }
            case "Import":
                {
                    if (!CanLeave())
                        return;
                    var d = new OpenFileDialog { Filter = "Strategy (*.json)|*.json" };
                    if (d.ShowDialog(this) != true)
                        return;
                    var item = Files.Import(d.FileName);
                    var name = Ask(this, "Import strategy as", item.Name);
                    if (name == null)
                        return;
                    item.Name = name;
                    Store(item);
                    status.Text="Imported · Check local setup before live use";
                    break;
                }
            case "Save":
                Store(plan, plan.Name);
                status.Text = "Saved  ·  " + plan.Name;
                break;
            case "Delete":
                {
                    if (!Yes("Delete " + plan.Name + " and its unsaved changes?"))
                        return;
                    var items = plans.Where(x => x.Name != plan.Name).ToList();
                    if (items.Count == 0)
                        items.Add(new()
                        {
                            Name = "Untitled",
                            Mode = o.Mode
                        });
                    SavePlans(items);
                    plans = items;
                    SelectPlan(items[0]);
                    break;
                }
            default:
                {
                    if (cmd == "New" && !CanLeave())
                        return;
                    var name = Ask(this, cmd + " strategy", cmd == "New" ? "Untitled" : plan.Name + (cmd == "Duplicate" ? " copy" : ""));
                    if (name == null)
                        return;
                    var p = cmd == "New" ? new Plan { Mode = o.Mode } : Copy(plan);
                    p.Name = name;
                    Store(p, cmd == "Rename" ? plan.Name : null);
                    break;
                }
        }
    });
    partial void MapImage() => Guard(() =>
    {
        var dialog = new OpenFileDialog { Filter = "PNG screenshot|*.png" };
        if (dialog.ShowDialog(this) != true)
            return;
        Files.Check(new FileInfo(dialog.FileName).Length < 17000000, "Map image exceeds 17 MB.");
        var data = Convert.ToBase64String(File.ReadAllBytes(dialog.FileName));
        Files.Image(data);
        plan.Image = data;
        dirty = true;
        Navigate(0);
    });
}
