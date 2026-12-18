namespace Helper;

static partial class Tests
{
    public static void Reject(Action action, string label)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or JsonException) { Assert(true, label); return; }
        Assert(false, label);
    }
    static partial void StrategyTests()
    {
        var p = Plan.Sample();
        var q = new Planner(p, Modes[0]);
        int? Price(Step a) => a.Price;
        Assert(q.Pick(214, 1, 0, Price, _ => true, out _) == null, "Wait for funds");
        Assert(q.Pick(215, 1, 0, Price, _ => true, out _) == p.Actions[0], "Purchase at exact price");
        Assert(q.Pick(215, 1, 1, Price, _ => true, out _) == null, "Reserve money");
        Reject(() => q.Verify(p.Actions[0], "wrong", true), "Reject wrong target");
        Reject(() => q.Verify(p.Actions[0], "Dart A", false), "Reject failed purchase");
        Reject(() => q.Pick(999, 1, 0, _ => null, _ => true, out _), "Reject unknown price");
        p.Actions[0].Round = 10;
        p.Actions[2].Priority = 10;
        Assert(q.Pick(999, 1, 0, Price, _ => true, out _) == null, "Sequential waits");
        q = new(p, Modes[1]);
        Assert(q.Pick(999, 1, 0, Price, _ => true, out _) == p.Actions[1], "Flexible honors placement");
        q.Verify(p.Actions[1], "Ninja A", true);
        Assert(q.Candidates().First() == p.Actions[2], "Flexible priority");
        foreach (var a in p.Actions.Skip(1))
            a.Group = 2;
        q = new(p, Modes[2]);
        Assert(q.Pick(999, 1, 0, Price, _ => true, out _) == null, "Mixed group barrier");
        p.Actions[0].After = p.Actions[3].Id;
        Reject(() => Planner.Validate(p), "Reject forward dependency");
        p = Plan.Sample();
        p.Actions[1].Target = p.Actions[0].Target;
        Reject(() => Planner.Validate(p), "Reject duplicate monkey ID");
        p = Plan.Sample();
        p.Actions[1].Review = true;
        Reject(() => new Planner(p, Modes[1]), "Reject unreviewed action");
        var f = Path.Combine(folder, "roundtrip.json");
        Files.Write(f, p);
        Assert(Files.Import(f).Actions[1].Review, "Strategy JSON round trip");
        File.WriteAllText(f, "{\"script\":\"test\"}");
        Reject(() => Files.Import(f), "Reject unknown imported property");
    }
}

