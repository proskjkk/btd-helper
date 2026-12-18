using System.Windows.Interop;
namespace Helper;

static class Intent
{
    public static Step Observe(Plan p, Calibration c, Frame before, Frame after, int cashBefore, int cashAfter, int round, Point pointer)
    {
        var matches = p.Actions.Where(a => before.Match(c, "Button / " + a.Id) && !before.Match(c, "Result / " + a.Id) && after.Match(c, "Result / " + a.Id)).ToArray();
        if (matches.Length == 0 && cashAfter >= cashBefore)
            return null;
        if (matches.Length != 1)
            return Unknown(round, pointer, matches.Length == 0 ? "Spending observed · choose action" : "Several possible actions");
        var candidate = Copy(matches[0]);
        candidate.Round = round;
        candidate.Money = 0;
        candidate.After = "";
        bool target = !Live.NeedsSelection(candidate) || before.Match(c, "Selected / " + candidate.Id);
        bool price = !candidate.Buy;
        if (candidate.Buy)
            try
            {
                candidate.Price = before.Read(c, "Price / " + candidate.Id);
                price = candidate.Price > 0;
            }
            catch (InvalidDataException) { candidate.Price = 0; }
        candidate.Review = !target || !price || candidate.Place || candidate.Review;
        if (candidate.Place && Inside(pointer))
        {
            candidate.X = pointer.X;
            candidate.Y = pointer.Y;
        }
        candidate.Note = candidate.Review ? "Check target, price and position" : "Visual transition matched";
        return candidate;
    }
    public static bool Inside(Point p) => p.X >= 0 && p.X <= 1 && p.Y >= 0 && p.Y <= 1;
    public static Step Unknown(int round, Point point, string why) => new() { Review = true, Note = why, Target = "Unidentified", Item = "Choose item", Round = round, X = Math.Clamp(point.X, 0, 1), Y = Math.Clamp(point.Y, 0, 1) };
}
partial class Shell
{
    CancellationTokenSource recorder;
    Task recordTask = Task.CompletedTask;
    string manualKind = Kinds[0], manualItem = "Dart", manualTarget = "Dart A";
    int replayIndex;
    partial void EndRecording()
    {
        recorder?.Cancel();
        recorder = null;
        recStatus = "Stopped";
        if (!test && hooked)
            UnregisterHotKey(new WindowInteropHelper(this).Handle, 3);
    }
    partial void RefreshRecording()
    {
        if (recordGrid == null)
            return;
        var old = recordGrid.SelectedIndex;
        recordGrid.ItemsSource = recorded.Select((a, i) => new { N = i + 1, a.Kind, a.Target, a.Round, a.Note, Flag = a.Review ? "Review" : "Matched" }).ToArray();
        if (recorded.Count != 0)
            recordGrid.SelectedIndex = old < 0 ? recorded.Count - 1 : Math.Min(old, recorded.Count - 1);
    }
    void AppendIntent(Step a)
    {
        if (recorded.Count >= 1000)
        {
            EndRecording();
            Paint();
            Warn("Recording limit reached.");
            return;
        }
        if (recorded.Any(x => x.Id == a.Id))
        {
            a.Id = Guid.NewGuid().ToString("N");
            a.Review = true;
        }
        if (a.Place && recorded.Any(x => x.Place && x.Target == a.Target))
            a.Review = true;
        if (Live.NeedsSelection(a) && !recorded.Any(x => x.Place && x.Target == a.Target))
            a.Review = true;
        a.Note = DateTime.Now.ToString("HH:mm:ss") + "  " + a.Note;
        recorded.Add(a);
        RefreshRecording();
        if (recordGrid != null)
        {
            recordGrid.SelectedIndex = recorded.Count - 1;
            recordGrid.ScrollIntoView(recordGrid.SelectedItem);
        }
        status.Text = source + "  ·  Recorded " + recorded.Count + "  ·  " + (a.Review ? "Needs review" : a.Label);
    }
    partial void Record(string cmd) => Guard(() =>
    {
        var i = recordGrid?.SelectedIndex ?? -1;
        switch (cmd)
        {
            case "New":
                if (recorded.Count > 0 && !Yes("Clear this recording?"))
                    return;
                EndRecording();
                recorded.Clear();
                replayIndex = 0;
                Paint();
                return;
            case "Record":
                if (recStatus == "Recording")
                    return;
                if (transitioning || diagnostic || !owner.Completion.IsCompleted || !recordTask.IsCompleted || hasMacro || active.Any(x => x))
                {
                    Warn("Stop the player and Assist before recording.");
                    return;
                }
                if(Blocked(3)!=""){Warn(Blocked(3));return;}
                if (live && (game == null || !cal.Areas.ContainsKey("Play area")))
                {
                    Warn("Select and calibrate the game in Settings.");
                    return;
                }
                if (recordMode == "Manual hotkey" && !test && !RegisterHotKey(new WindowInteropHelper(this).Handle, 3, 0x4000, (uint)KeyInterop.VirtualKeyFromKey(Enum.Parse<Key>(o.Record))))
                {
                    Warn("Recording shortcut is already in use.");
                    return;
                }
                recStatus = "Recording";
                recorder = new();
                Paint();
                status.Text = source + "  ·  " + (recordMode == "Manual hotkey" ? "Press " + o.Record + " to capture" : "Automatic recording");
                if (recordMode == "Automatic" && !test)
                    recordTask = ObserveLoop(recorder.Token);
                return;
            case "Stop":
            case "Pause":
                EndRecording();
                if (cmd == "Pause")
                    recStatus = "Paused";
                Paint();
                status.Text = "Recorder  ·  " + recStatus;
                return;
            case "Hotkey":
                if (recStatus != "Recording" || recordMode != "Manual hotkey")
                    return;
                CaptureIntent(true);
                return;
            case "Add":
                CaptureIntent(false);
                return;
            case "Up":
            case "Down":
                int j = i + (cmd == "Up" ? -1 : 1);
                if (i < 0 || j < 0 || j >= recorded.Count)
                    return;
                (recorded[i], recorded[j]) = (recorded[j], recorded[i]);
                RefreshRecording();
                recordGrid.SelectedIndex = j;
                return;
            case "Delete":
                if (i >= 0)
                {
                    recorded.RemoveAt(i);
                    RefreshRecording();
                }
                return;
            case "Save":
            case "Review":
                if (recorded.Count == 0)
                {
                    Warn("Record or add at least one intent first.");
                    return;
                }
                EndRecording();
                if (!CanLeave())
                    return;
                var name = Ask(this, "Recording name", plan.Map + " recording");
                if (name == null)
                    return;
                Files.Check(!plans.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)) && !string.IsNullOrWhiteSpace(name), "Choose a new strategy name.");
                var p = new Plan { Name = name, Map = plan.Map, Mode = o.Mode, Image = plan.Image, Actions = Copy(recorded) };
                if (cmd == "Save")
                {
                    Files.Check(!p.Actions.Any(x => x.Review), "Review flagged actions in Editor first.");
                    Store(p);
                    return;
                }
                plan = p;
                mode = p.Mode;
                selected = Math.Max(0, p.Actions.FindIndex(x => x.Review));
                dirty = true;
                Navigate(0);
                status.Text = "Recording draft  ·  Review, then save";
                return;
        }
    });
    void CaptureIntent(bool hotkey)
    {
        if(recordTask.IsCompleted || !hotkey) {
            var task=CaptureAsync(hotkey);
            if(hotkey)recordTask=task;
        }
    }
    async Task CaptureAsync(bool hotkey)
    {
        try
        {
            var a = new Step { Kind = manualKind, Item = manualItem, Target = manualTarget, Review = true, Note = "Manual · check details" };
            if (live && hotkey)
            {
                var token = recorder.Token;
                var g = game;
                var r = g.Area();
                var point = new NativeDesktop(g, r).Pointer;
                var p = cal.Get("Play area").Inverse(new((point.X - r.X) / r.Width, (point.Y - r.Y) / r.Height));
                if (a.Place)
                    Files.Check(Intent.Inside(p), "Point inside the calibrated play area.");
                a.X = Math.Clamp(p.X, 0, 1);
                a.Y = Math.Clamp(p.Y, 0, 1);
                try
                {
                    a.Round = await Task.Run(() => g.Capture().Read(cal, "Round"), token);
                }
                catch (InvalidDataException) { }
                if (token.IsCancellationRequested)
                    return;
            }
            else if (!live)
            {
                a.X = Current?.X ?? .5;
                a.Y = Current?.Y ?? .5;
                a.Note = "Simulation · check position";
            }
            AppendIntent(a);
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { if(!hotkey || recStatus=="Recording")status.Text = e.Message; }
    }
    async Task ObserveLoop(CancellationToken token)
    {
        try
        {
            if (!live)
            {
                var fixture = Plan.Sample();
                while (replayIndex < fixture.Actions.Count)
                {
                    await Task.Delay(950, token);
                    token.ThrowIfCancellationRequested();
                    var a = fixture.Actions[replayIndex++];
                    a.Round = 1 + replayIndex;
                    a.Note = "Demo event";
                    AppendIntent(a);
                }
                EndRecording();
                Paint();
                status.Text = "Simulation  ·  End of demo events";
                return;
            }
            var reference = Copy(plan);
            var resolved=AutoProfile.Resolve(cal,reference);
            var observer = new Live(game, resolved, o, coordinator);
            Frame previous = null;
            int cash = 0;
            status.Text = "Switch to the game within 4 seconds.";
            await Task.Delay(4000, token);
            while (!token.IsCancellationRequested)
            {
                var a = await Task.Run(async () =>
                {
                    await observer.Sample(token);
                    var area = observer.Bounds;
                    var pt = new NativeDesktop(game, area).Pointer;
                    var pointer = cal.Get("Play area").Inverse(new((pt.X - area.X) / area.Width, (pt.Y - area.Y) / area.Height));
                    return previous == null ? null : Intent.Observe(reference, resolved, previous, observer.B, cash, observer.Data.Cash, observer.Data.Round, pointer);
                }, token);
                token.ThrowIfCancellationRequested();
                if (a != null)
                    AppendIntent(a);
                previous = observer.B;
                cash = observer.Data.Cash;
                await Task.Delay(o.Interval, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception e) { if (!token.IsCancellationRequested) { EndRecording(); recStatus = "Paused"; Paint(); status.Text = "Recording paused · " + e.Message; Log(status.Text); } }
    }
}

