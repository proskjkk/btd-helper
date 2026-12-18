namespace Helper;

static partial class Tests
{
    static partial void RecordingTests()
    {
        var p = Plan.Sample();
        var a = new Step { Kind = Kinds[6], Item = "Fast", Target = "Speed" };
        p.Actions.Add(a);
        byte[] rgb = new byte[160 * 90 * 4];
        var before = new Frame(160, 90, rgb);
        var after = new Frame(160, 90, Enumerable.Repeat((byte)200, rgb.Length).ToArray());
        var c = new Calibration();
        var z = new Zone(.2, .3, .1, .1);
        c.Areas["Button / " + a.Id] = z with
        {
            Pattern = before.Patch(z)
        };
        c.Areas["Result / " + a.Id] = z with
        {
            Pattern = after.Patch(z)
        };
        var seen = Intent.Observe(p, c, before, after, 100, 100, 3, new(.2, .5));
        Assert(seen?.Kind == Kinds[6] && !seen.Review && seen.Round == 3, "Automatic visual transition");
        Assert(Intent.Observe(p, c, before, before, 100, 100, 2, new()) == null, "Ignore unchanged frame");
        Assert(Intent.Observe(p, c, before, before, 100, 50, 3, new())?.Review == true, "Flag unidentified spending");
        var w = new Shell(true);
        w.CheckRecording();
    }
}
partial class Shell
{
    public void CheckRecording()
    {
        Navigate(1);
        Record("Record");
        Record("Hotkey");
        Tests.Assert(recorded.Count == 1 && recorded[0].Review, "Manual capture requires review");
        Record("Pause");
        Record("Hotkey");
        Tests.Assert(recorded.Count == 1, "Paused recorder ignores hotkeys");
        Record("Stop");
        manualTarget = "B";
        Record("Add");
        recordGrid.SelectedIndex = 1;
        Record("Up");
        Tests.Assert(recorded[0].Target == "B", "Reorder recording");
        Record("Delete");
        Tests.Assert(recorded.Count == 1, "Remove recorded intent");
    }
}
