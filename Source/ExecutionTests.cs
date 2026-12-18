namespace Helper;

static partial class Tests
{
    class PointerFake : IDesktop
    {
        public Point Pointer
        {
            get; set;
        }
        public bool Safe { get; set; } = true;
        public int Moves, Taps;
        public bool Steal;
        public Action OnMove;
        public void Move(Point p)
        {
            Moves++;
            OnMove?.Invoke();
            Pointer = Steal ? new(0, 200) : p;
        }
        public void Tap(char c) => Taps++;
    }
    static partial void ExecutionTests()
    {
        var p = new PointerFake();
        var input = new InputCoordinator();
        Task Motion() => input.Run(p, 500, CancellationToken.None, async lease => { await lease.Move(new(20, 0)); lease.Tap(); });
        Task.Run(Motion).GetAwaiter().GetResult();
        Assert(p.Taps == 1 && p.Moves >= 4, "Visible movement then click on fake device");
        p.Safe = false;
        Reject(() => Task.Run(Motion).GetAwaiter().GetResult(), "Pause on focus loss");
        p.Safe = true;
        p.Steal = true;
        Reject(() => Task.Run(Motion).GetAwaiter().GetResult(), "Interrupt on pointer takeover");
        Assert(p.Taps == 1, "No click after interruption");
        p.Steal = false;
        var cancel = new CancellationTokenSource();
        cancel.Cancel();
        try
        {
            input.Run(p, 500, cancel.Token, l => Task.CompletedTask).GetAwaiter().GetResult();
            Assert(false, "Cancellation");
        }
        catch (OperationCanceledException) { Assert(true, "Emergency cancellation"); }
        var pending = new TaskCompletionSource();
        var first = input.Run(p, 500, default, l => pending.Task);
        Reject(() => input.Run(p, 500, default, l => Task.CompletedTask).GetAwaiter().GetResult(), "Input transactions cannot overlap");
        pending.SetResult();
        first.GetAwaiter().GetResult();
        var use = new Usage { Used = 1, LastAbility = 5 };
        Assert(!use.PowerAllowed(12, 10, 1) && !use.PowerAllowed(8, 10, 2) && use.PowerAllowed(12, 10, 2), "Power threshold and usage cap");
        Assert(!use.AbilityAllowed(6, 2, 3) && use.AbilityAllowed(8, 2, 3), "Ability schedule");
        var sim = new Simulation { Cash = 5000 };
        foreach (int i in new[] { 0, 1, 3, 4, 2, 5, 6 })
            Assert(sim.Apply(new()
            {
                Kind = Kinds[i],
                Target = i == 5 ? "Hero" : "Dart A",
                Price = 10,
                Item = i == 6 ? "Fast" : "Top"
            }), "Simulated " + Kinds[i]);
        Assert(sim.Speed == "Fast" && !sim.Towers.ContainsKey("Dart A") && sim.Towers.ContainsKey("Hero"), "Simulation effects");
        var w = new Shell(true);
        w.CheckPlayback();
    }
}
partial class Shell
{
    public void CheckPlayback()
    {
        Navigate(2);
        ControlRun("Start");
        Tests.Assert(running, "Start simulation");
        ControlRun("Pause");
        Tests.Assert(state == "Paused" && session == null, "Pause stops worker");
        ControlRun("Stop");
        Tests.Assert(run == null && action == "—", "Stop clears queue");
        ControlRun("Start");
        for (int i = 0; i < 60 && running; i++)
            Cycle(null, assist, default).GetAwaiter().GetResult();
        Tests.Assert(state == "Complete" && run.Done.Count == 5, "End-to-end demo playback");
        EndAll();
        active[0] = active[1] = true;
        cycle = 0;
        for (int i = 0; i < 10; i++)
            Cycle(null, assist, default).GetAwaiter().GetResult();
        Tests.Assert(usage.LastAbility > 0 && log.Any(x => x.Contains("collected")) && run == null, "Independent simulated Assist");
        EndAll();
        Tests.Assert(!active.Any(x => x) && run == null, "Emergency stop clears all features");
    }
}
