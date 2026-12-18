namespace Helper;
// All screen and pointer work runs on the shared worker. No persisted file supplies input sequences.
class Live(IGameSurface game, Calibration cal, Options options, InputCoordinator coordinator)
{
    public Frame A, B;
    public Evidence Captures;
    public Reading Data;
    public Int32Rect Bounds;
    public async Task Sample(CancellationToken ct)
    {
        if(game is GameWindow window)AutoProfile.CheckWindow(cal,window);
        Bounds = game.Area();
        cal.Size(Bounds.Width, Bounds.Height);
        var first=Evidence.Next();
        var at=DateTimeOffset.UtcNow;
        A = game.Capture();
        await Task.Delay(70, ct);
        B = game.Capture();
        ct.ThrowIfCancellationRequested();
        if (Bounds != game.Area())
            throw new InvalidOperationException("Game moved.");
        Captures=new(first,Evidence.Next(),at,DateTimeOffset.UtcNow);
        Data = Reading.Stable(A, B, cal,Captures);
    }
    public bool Both(string id)
    {
        var z = cal.Get(id);
        bool a = A.Match(z), b = B.Match(z);
        Files.Check(a == b, "Control changed. Check the game.");
        return a;
    }
    public int Number(string id)
    {
        return Captures.Observe(()=>A.Read(cal,id),()=>B.Read(cal,id),
            id.StartsWith("Count /") ? "Power inventory" : "Price",true).Require().Value;
    }
    public Point Screen(Point p)
    {
        Files.Check(p.X > 0 && p.X < 1 && p.Y > 0 && p.Y < 1, "Target outside client.");
        return new(Bounds.X + Math.Floor(p.X * Bounds.Width), Bounds.Y + Math.Floor(p.Y * Bounds.Height));
    }
    public Point Tower(Step a) => cal.Get("Play area").Map(a.X, a.Y);
    public Task Transaction(CancellationToken token, Func<InputCoordinator.Lease, Task> work) => coordinator.Run(game.Device(Bounds), options.Speed, token, work);
    void CheckState(Frame f)
    {
        Files.Check(f.Read(cal,"Round")==Data.Round,"Round changed during input.");
        Files.Check(f.State(cal) == Data.State, "Game state changed during input.");
    }
    public async Task Select(Step a, Step tower, CancellationToken ct)
    {
        var id = "Selected / " + a.Id;
        Captures.CheckFresh();
        if (Both(id))
            return;
        await Transaction(ct, async lease =>
        {
            await lease.Move(Screen(Tower(tower)));
            CheckState(game.Capture());
            lease.Tap();
            await Task.Delay(260, ct);
            lease.Check();
            await Sample(ct);
            lease.Check();
            Files.Check(Both(id), "Selected monkey could not be verified.");
        });
    }
    async Task VerifyChange(string result, CancellationToken ct, InputCoordinator.Lease lease)
    {
        for (int i = 0; i < 6; i++)
        {
            await Task.Delay(170, ct);
            lease.Check();
            var after = game.Capture();
            after.State(cal);
            if (!after.Match(cal, result))
                continue;
            await Task.Delay(75, ct);
            lease.Check();
            var final = game.Capture();
            final.State(cal);
            lease.Check();
            if (final.Match(cal, result))
                return;
        }
        throw new InvalidOperationException("Result not verified. Inspect the game.");
    }
    public async Task Execute(string id, Step action, CancellationToken ct, bool power = false)
    {
        Captures.CheckFresh();
        string button = "Button / " + id, result = "Result / " + id;
        Files.Check(Both(button) && !Both(result), "Action unavailable or result already visible.");
        bool mouse = (options.Input == Methods[2] ? action?.Method : options.Input) == Methods[1];
        var shortcut = cal.Shortcuts.GetValueOrDefault(button);
        bool key = !mouse && shortcut?.Length == 1;
        if (action != null && Live.NeedsSelection(action))
            Files.Check(Both("Selected / " + id), "Wrong target before action.");
        int count = power ? Number("Count / " + id) : 0;
        if (power)
            Files.Check(count > 0 && key, "Owned power and a dedicated activation key required. No shop clicks.");
        int cost = action?.Buy == true ? Number("Price / " + id) : 0;
        await Transaction(ct, async lease =>
        {
            if (!key)
                await lease.Move(Screen(cal.Get(button).Center));
            var check = game.Capture();
            CheckState(check);
            Files.Check(check.Read(cal,"Money")==Data.Cash,"Balance changed before input.");
            Files.Check(check.Match(cal, button) && !check.Match(cal, result), "Button or result changed.");
            if (action != null)
            {
                if (action.Money > 0)
                    Files.Check(check.Read(cal, "Money") >= action.Money, "Money condition changed.");
                if (action.Buy)
                    Files.Check(check.Read(cal, "Price / " + id) == cost && check.Read(cal, "Money") >= Math.Max(action.Money, cost + options.Reserve), "Price or funds changed.");
                if (NeedsSelection(action))
                    Files.Check(check.Match(cal, "Selected / " + id), "Wrong monkey selected.");
            }
            if (power)
                Files.Check(check.Read(cal, "Count / " + id) == count, "Stock changed.");
            lease.Tap(key ? shortcut[0] : '\0');
            if (action?.Place == true)
            {
                await Task.Delay(130, ct);
                await lease.Move(Screen(Tower(action)));
                var pending = game.Capture();
                CheckState(pending);
                Files.Check(pending.Read(cal,"Money")==Data.Cash && pending.Read(cal,"Price / "+id)==cost,
                    "Price or balance changed during placement.");
                Files.Check(pending.Match(cal, "Selected / " + id), "Placement selection not verified.");
                lease.Tap();
            }
            await VerifyChange(result, ct, lease);
            if (power)
            {
                await Sample(ct);
                Files.Check(Number("Count / " + id) == count - 1, "Power usage unverified.");
            }
        });
    }
    public static bool NeedsSelection(Step a) => a.Kind == Kinds[1] || a.Kind == Kinds[2] || a.Kind == Kinds[3];
    public async Task BeginRound(CancellationToken ct)
    {
        Captures.CheckFresh();
        Files.Check(Data.State == "Between rounds" && Both("Round button"), "Start button unavailable.");
        await Transaction(ct, async l =>
        {
            await l.Move(Screen(cal.Get("Round button").Center));
            var f = game.Capture();
            CheckState(f);
            Files.Check(f.Match(cal, "Round button"), "Round button changed.");
            l.Tap();
            await Task.Delay(420, ct);
            l.Check();
            await Sample(ct);
            Files.Check(Data.State == "Playing", "Round did not start.");
        });
    }
    public async Task<bool> Collect(string name, CancellationToken token)
    {
        Captures.CheckFresh();
        var drop = B.Drop(cal, name);
        if (drop == null)
            return false;
        var z = cal.Get(name);
        var region = z with
        {
            X = drop.Value.X - z.W / 2,
            Y = drop.Value.Y - z.H / 2
        };
        Files.Check(A.Match(region), "Moving or uncertain collectible.");
        await Transaction(token, async l =>
        {
            var f = game.Capture();
            CheckState(f);
            Files.Check(f.Match(region), "Collectible moved.");
            await l.Move(Screen(drop.Value));
            await Task.Delay(180, token);
            l.Check();
            var final = game.Capture();
            final.State(cal);
            Files.Check(!final.Match(region), "Collection not verified.");
        });
        return true;
    }
}

