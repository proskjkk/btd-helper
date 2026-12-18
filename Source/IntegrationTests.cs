using System.Windows.Interop;
namespace Helper;

static partial class Tests
{
    class SurfaceFake(Frame before, Frame after, int required) : IGameSurface, IDesktop
    {
        public int Taps;
        public Action OnTap;
        public List<char> Keys = new();
        public Point Pointer { get; set; } = new(460, 120);
        public bool Safe => true;
        public Int32Rect Area() => new(0, 0, before.W, before.H);
        public Frame Capture() => Taps >= required ? after : before;
        public IDesktop Device(Int32Rect rect) => this;
        public void Tap(char key)
        {
            Taps++;
            Keys.Add(key);
            OnTap?.Invoke();
        }
        public void Move(Point p) => Pointer = p;
    }
    static void ScriptedChecks(Frame f)
    {
        Zone Z(int i, int n) => new(i * 32d / 640, 6d / 360, n * 32d / 640, 34d / 360);
        var c = new Calibration { Aspect = 640d / 360 };
        f.Learn(c, Z(0, 5), "01234");
        f.Learn(c, Z(5, 5), "56789");
        c.Areas["Play area"] = new(0, 0, 1, 1);
        c.Areas["Money"] = Z(6, 3);
        c.Areas["Round"] = Z(4, 1);
        var after = new Frame(f.W, f.H, (byte[])f.Pixels.Clone());
        for (int y = 200; y < 235; y++)
            for (int x = 345; x < 400; x++)
                for (int i = 0; i < 3; i++)
                    after.Pixels[(y * f.W + x) * 4 + i] = 255;
        Zone z = new(420d / 640, 100d / 360, 80d / 640, 40d / 360), result = new(345d / 640, 200d / 360, 55d / 640, 35d / 360);
        var button = c.Areas["Playing"] = z with
        {
            Pattern = f.Patch(z)
        };
        var target = result with
        {
            Pattern = after.Patch(result)
        };
        for (int i = 0; i < 7; i++)
        {
            var a = new Step { Kind = Kinds[i], Item = "Top", X = .71875, Y = 1d / 3 };
            var id = a.Id;
            c.Areas["Selected / " + id] = button;
            c.Areas["Price / " + id] = Z(1, 2);
            c.Areas["Button / " + id] = button;
            c.Areas["Result / " + id] = target;
            if (i % 2 == 0)
                c.Shortcuts["Button / " + id] = "D";
            var fake = new SurfaceFake(f, after, a.Place ? 2 : 1);
            var live = new Live(fake, c, new(), new());
            Task.Run(async () => { await live.Sample(default); await live.Execute(id, a, default); }).GetAwaiter().GetResult();
            Assert(fake.Taps == (a.Place ? 2 : 1) && fake.Keys[0] == (i % 2 == 0 ? 'D' : '\0'), "Scripted screen adapter verifies " + a.Kind);
        }
        using var canceled=new CancellationTokenSource();
        var stopped=new SurfaceFake(f,after,1){OnTap=canceled.Cancel};
        var trial=new Live(stopped,c,new(),new());
        var speed=new Step{Kind=Kinds[6]};
        c.Areas["Button / "+speed.Id]=button;
        c.Areas["Result / "+speed.Id]=target;
        try { Task.Run(async()=>{await trial.Sample(default);await trial.Execute(speed.Id,speed,canceled.Token);}).GetAwaiter().GetResult();
              Assert(false,"Cancellation after tap"); }
        catch(OperationCanceledException){Assert(stopped.Taps==1,"Stop during verification sends no second input");}
        var plan = Plan.Sample();
        var placement = plan.Actions[0];
        c.Bindings[placement.Id] = c.Signature(plan, placement);
        c.CheckStep(plan, placement);
        placement.X += .01;
        Reject(() => c.CheckStep(plan, placement), "Reject stale placement calibration");
        var demo = new SurfaceFake(f, after, 1);
        var engine = new Live(demo, c, new(), new());
        string power = "Power / Demo";
        c.Areas["Button / " + power] = button;
        c.Areas["Result / " + power] = target;
        c.Areas["Count / " + power] = Z(2, 1);
        Task.Run(() => engine.Sample(default)).GetAwaiter().GetResult();
        Reject(() => Task.Run(() => engine.Execute(power, null, default, true)).GetAwaiter().GetResult(), "Reject power without activation key");
        Assert(demo.Taps == 0, "Power path sends no shop clicks");
        c.Shortcuts["Button / " + power] = "P";
        Reject(() => Task.Run(() => engine.Execute(power, null, default, true)).GetAwaiter().GetResult(), "Reject unverified power inventory change");
        Assert(demo.Taps == 1 && demo.Keys[0] == 'P', "No blind power retry on failure");
    }
    static void StartupChecks()
    {
        var w = new Shell(true) { ShowActivated = false, ShowInTaskbar = false, Opacity = 0, WindowStartupLocation = WindowStartupLocation.Manual, Left = -16000, Top = -16000 };
        w.Show();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        Assert(w.IsLoaded && new WindowInteropHelper(w).Handle != 0, "Native window startup without game, hotkeys or input");
        w.CheckEditor();
        w.Close();
        var dir = Path.Combine(folder, "sandbox-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(dir, "settings.json");
        Files.Write(path, new Options { Theme = "Light" });
        Files.Write(path, new Options { Stop = "F10" });
        Assert(Files.Read<Options>(path).Stop == "F10" && Directory.GetFiles(dir).Length == 1, "Atomic settings replacement in test directory");
        var profile = new Calibration();
        profile.Areas.Add("Test", new(.25, .25, .5, .5, [1, 2, 3]));
        Files.Write(path, profile);
        Assert(Files.Read<Calibration>(path).Get("Test").Pattern.SequenceEqual(new byte[] { 1, 2, 3 }), "Calibration JSON round trip");
    }
}
partial class Shell
{
    public void CheckEditor()
    {
        Tests.Assert(!dirty && editTable.Items.Count == 5, "Clean populated initial editor");
        Mutate(2);
        Tests.Assert(plan.Actions.Count == 6 && plan.Actions[2].Target != "Ninja A", "Duplicate placement allocates unique ID");
        Mutate(5);
        Tests.Assert(selected == 3, "Editor moves action");
        Mutate(3);
        Tests.Assert(plan.Actions.Count == 5, "Editor deletes action");
        Store(new Plan { Name = "Test copy" });
        Tests.Assert(plans.Count == 2 && plan.Name == "Test copy", "Create and select strategy");
        Store(new Plan { Name = "Renamed" }, "Test copy");
        Tests.Assert(plans.Count == 2 && plan.Name == "Renamed", "Rename strategy");
    }
}
