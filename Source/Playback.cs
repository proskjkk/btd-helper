namespace Helper;

class Simulation
{
    public int Cash = 480, Round = 1, Tick;
    public string Speed = "Normal";
    public Dictionary<string, string> Towers = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Events = new();
    public void Advance()
    {
        Tick++;
        Cash += 75;
        if (Tick % 7 == 0)
            Round++;
    }
    public bool Apply(Step a)
    {
        if (a.Buy && (a.Price <= 0 || Cash < a.Price))
            return false;
        if (a.Place && !Towers.TryAdd(a.Target, a.Item))
            return false;
        if (Live.NeedsSelection(a) && !Towers.ContainsKey(a.Target))
            return false;
        if (a.Kind == Kinds[1])
            Towers[a.Target] += " / " + a.Item;
        if (a.Kind == Kinds[2])
            Towers.Remove(a.Target);
        if (a.Kind == Kinds[3])
            Towers[a.Target] += " → " + a.Item;
        if (a.Kind == Kinds[6])
            Speed = a.Item;
        if (a.Buy)
            Cash -= a.Price;
        Events.Add(a.Label + " " + a.Target);
        return true;
    }
}
class Usage
{
    public int Used, LastAbility = -1;
    public bool PowerAllowed(int round, int from, int limit) => round >= from && Used < limit;
    public bool AbilityAllowed(int round, int from, int interval) => round >= from && (interval == 0 || LastAbility < 0 || round >= LastAbility + interval);
}
partial class Shell
{
    readonly InputCoordinator coordinator = new();
    Planner run;
    Simulation sim = new();
    Usage usage = new();
    readonly SessionOwner owner = new();
    CancellationTokenSource session => owner.Source;
    bool review, pendingInput, continueRounds;
    bool queueComplete => run != null && run.Done.Count == run.Plan.Actions.Count;
    bool ShouldStartRound(string observed) => running && rounds == Progression[1] &&
        observed == "Between rounds" && (!queueComplete || continueRounds);
    string playerLabel => review ? "Needs review" : state == "Complete" || (running && queueComplete) ? "Strategy complete" : state;
    bool live => source == sources[1];
    bool running => state == "Running";
    bool hasMacro => running || state == "Paused" || review;
    bool engaged => hasMacro || active.Any(v => v) || recStatus != "Stopped";
    string[] reasons = ["", "", ""];
    bool confirmedPower;
    int cycle;
    void Paint()
    {
        if (page is 2 or 3 or 1)
            Navigate(page);
        UpdateStats();
        ShowOverlay();
    }
    partial void RefreshQueue()
    {
        if (queue == null)
            return;
        var q = run?.Plan ?? plan;
        var upcoming = hasMacro ? run?.Candidates().FirstOrDefault() : null;
        queue.ItemsSource = q.Actions.Select((a, i) => new { N = i + 1, a.Label, a.Target, a.Condition, Result = run?.Done.Contains(a.Id) == true ? "Verified" : review ? "Check game" : a.Review ? "Review" : upcoming == a ? "Next" : "Pending" }).ToArray();
    }
    partial void ChangeSource(string s)
    {
        if (s == source)
            return;
        if (transitioning || diagnostic || engaged || !recordTask.IsCompleted || !owner.Completion.IsCompleted)
        {
            Warn("End the current session before switching source.");
            Navigate(page);
            return;
        }
        source = s;
        state = "Stopped";
        run = null;
        money = round = action = waiting = next = "—";
        status.Text = live ? "Calibrated game  ·  Input off" : "Simulation  ·  No game input";
        Paint();
    }
    bool ConfirmLive(string task)
    {
        if (!live)
            return true;
        if (!keysOk || game == null || (!cal.TrackBoard && cal.Digits.Count != 10) || !cal.Areas.ContainsKey("Play area"))
        {
            Warn("Set up the game window, calibration, and global shortcuts in Settings first.");
            return false;
        }
        return Yes("Enable experimental live " + task + "? External automation may violate Ninja Kiwi’s rules.\n\nUse only an authorized environment. Verify the calibration and switch to the game within 4 seconds. Move your mouse to interrupt input or press " + o.Stop + " to stop all features.");
    }
    void ValidateProfile(Plan p)
    {
        var cal=AutoProfile.Resolve(this.cal,p);
        foreach (var a in p.Actions)
        {
            cal.CheckStep(p, a);
            cal.Get("Button / " + a.Id);
            cal.Get("Result / " + a.Id);
            if (a.Place || Live.NeedsSelection(a))
                cal.Get("Selected / " + a.Id);
            if (a.Buy)
                cal.Get("Price / " + a.Id);
        }
    }
    bool transitioning;
    // Dialogs pump dispatcher messages. Drain before showing one so an old cycle
    // cannot progress underneath a confirmation or consume a second power.
    async void Transition(Action command)
    {
        if(transitioning || diagnostic) { status.Text="Wait for the current operation."; return; }
        if(pendingInput || coordinator.Busy) { Pause("Interrupted input. Inspect the game."); return; }
        transitioning=true;
        var generation=stopGeneration;
        owner.Cancel();
        try
        {
            await owner.Completion;
            if(generation!=stopGeneration) return;
            Guard(command);
            if(generation==stopGeneration && !test && owner.Source==null && (running || active.Any(x=>x)))
                Restart();
        }
        finally { transitioning=false; }
    }
    partial void ControlRun(string cmd)
    {
        if(cmd=="Start") { if(!running && !review) Transition(()=>RunCommand(cmd)); return; }
        stopGeneration++;
        Guard(()=>RunCommand(cmd));
    }
    void RunCommand(string cmd)
    {
        if (cmd == "Pause")
        {
            if (running)
                Pause("Paused by user");
            return;
        }
        if (cmd == "Stop")
        {
            if (!hasMacro && state != "Complete")
                return;
            if ((pendingInput || coordinator.Busy) && active.Any(x => x))
                Pause("Transaction interrupted by Stop.");
            owner.Cancel();
            review = pendingInput = false;
            state = "Stopped";
            run = null;
            action = waiting = next = "—";
            Log("Player stopped");
            Restart();
            Paint();
            return;
        }
        if (running || review) return;
        if(Blocked()!=""){ Warn(Blocked());return; }
        if (pendingInput || coordinator.Busy) { Pause("Input interrupted. Inspect the game."); return; }
        if (!recordTask.IsCompleted || recStatus != "Stopped")
        {
            Warn("Stop recording first.");
            return;
        }
        if (state == "Paused")
        {
            if (live)
                ValidateProfile(run.Plan);
            if (!Yes("Resume this session only after checking the last action and game state? If it may already have succeeded, stop instead."))
                return;
        }
        else
        {
            var fresh = new Planner(Copy(plan), mode);
            if (live)
                ValidateProfile(fresh.Plan);
            else
                Files.Check(!plan.Actions.Any(a => a.Buy && a.Price <= 0), "Enter preview prices for purchases in Editor.");
            if (!test && !Yes("Confirm " + plan.Map + " and start a fresh " + (live ? "game" : "simulation") + " with " + fresh.Plan.Actions.Count + " actions?"))
                return;
            run = fresh;
            if (!active.Any(x => x))
                sim = new();
        }
        if (!ConfirmLive("playback"))
        {
            if (state != "Paused")
                run = null;
            return;
        }
        confirmedPower=false;
        state = "Running";
        action = run.Done.Count + "/" + run.Plan.Actions.Count;
        next = run.Candidates().FirstOrDefault()?.Label ?? "—";
        Log(source + " · " + run.Mode + " · " + run.Plan.Name);
        Restart();
        Paint();
    }
    void Pause(string why)
    {
        review |= pendingInput || coordinator.Busy;
        if(review) { state="Needs review"; why="Inspect game, then stop and start fresh. " + why; }
        else if (hasMacro) state = "Paused";
        for (int i = 0; i < 3; i++)
            if (active[i])
            {
                active[i] = false;
                reasons[i] = "Paused · " + why;
            }
        owner.Cancel();
        confirmedPower = false;
        waiting = why;
        status.Text = "Paused  ·  " + why;
        status.ToolTip = why;
        Log(why);
        Paint();
    }
    partial void EndAll()
    {
        stopGeneration++;
        review = pendingInput = false;
        owner.Cancel();
        state = "Stopped";
        run = null;
        Array.Fill(active, false);
        Array.Fill(reasons, "");
        confirmedPower = false;
        usage = new();
        sim = new();
        money = round = action = next = waiting = "—";
        EndRecording();
        status.Text = source + "  ·  All features off";
        if (IsLoaded || test)
            Paint();
    }
    partial void EndRecording();
    partial void ToggleAssist(int n, bool on) => Transition(()=>ChangeAssist(n,on));
    void ChangeAssist(int n,bool on)
    {
        if (pendingInput || coordinator.Busy || review)
        {
            Pause("Input interrupted by Assist change. Inspect the game.");
            return;
        }
        if (on)
        {
            if (!recordTask.IsCompleted || recStatus != "Stopped" || state == "Paused")
            {
                Warn("Stop recording or paused playback first.");
                Paint();
                return;
            }
            if (n == 0 && !assist.Bananas && !assist.Crates)
            {
                Warn("Choose bananas or crates.");
                Paint();
                return;
            }
            if (n == 2)
            {
                if (usage.Used >= assist.Limit)
                {
                    Warn("Session limit reached. End the session before starting another.");
                    Paint();
                    return;
                }
                if (!Yes("Enable " + assist.Power + " from round " + assist.PowerRound + "? Limit " + assist.Limit + " this session. " + (live ? "Only owned powers with a calibrated key can be used." : "Simulation only.")))
                {
                    Paint();
                    return;
                }
            }
            if(Blocked(n)!=""){Warn(Blocked(n));Paint();return;}
            if (!ConfirmLive(assistNames[n]))
            {
                Paint();
                return;
            }
        }
        active[n] = on;
        reasons[n] = "";
        confirmedPower = false;
        Log(assistNames[n] + (on ? " enabled · " + source : " disabled"));
        Restart();
        Paint();
    }
    void Restart()
    {
        owner.Cancel();
        if (!running && !active.Any(x => x))
        {
            status.Text = source + "  ·  " + state;
            return;
        }
        confirmedPower=false;
        waiting = "—";
        status.ToolTip = null;
        status.Text = live ? "Switch to the game  ·  4 seconds" : "Simulation  ·  No game input";
        if (!test)
            owner.Replace(Loop);
    }
    async Task Loop(CancellationToken ct)
    {
        try
        {
            if (live)
                await Task.Delay(4000, ct);
            var reader = live ? new Live(game, AutoProfile.Resolve(cal,run?.Plan??plan), Copy(o), coordinator) : null;
            var cfg = Copy(assist);
            while (!ct.IsCancellationRequested && (running || active.Any(x => x)))
            {
                await Cycle(reader, cfg, ct);
                await Task.Delay(live ? o.Interval : 500, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (GameEnded ex) when (!ct.IsCancellationRequested)
        {
            EndAll();
            state = "Game ended";
            status.Text = state + " · " + ex.Message;
            Log(status.Text);
            Paint();
        }
        catch (Exception ex) { if (!ct.IsCancellationRequested) Pause(ex.Message); }
    }
    async Task Cycle(Live reader, AssistPreferences cfg, CancellationToken ct)
    {
        bool real = reader != null;
        if (real)
            await Task.Run(() => reader.Sample(ct), ct);
        else
            sim.Advance();
        ct.ThrowIfCancellationRequested();
        cycle++;
        int cash = real ? reader.Data.Cash : sim.Cash, r = real ? reader.Data.Round : sim.Round, limit = real ? reader.Data.Limit : 80;
        money = "$" + cash;
        round = r + (limit > 0 ? "/" + limit : "");
        Set(status, real ? "Game focused  ·  " + reader.Data.State : "Simulation  ·  No game input");
        bool used = false;
        if (running)
        {
            var planner = run;
            int reserve=o.Reserve;
            var deferred=new HashSet<string>();
            Decision Choose() => planner.Decide(cash,r,reserve,a =>
            {
                if(!real) return a.Kind == Kinds[4] && sim.Tick % 3 != 0
                    ? new(Eligibility.Waiting,null,"Waiting for ability")
                    : new(Eligibility.Eligible,a.Buy ? a.Price : null,"");
                if(deferred.Contains(a.Id)) return new(Eligibility.Waiting,null,"Waiting for "+a.Target+" · Check funds");
                if(Live.NeedsSelection(a) && !reader.Both("Selected / "+a.Id))
                    return new(Eligibility.Uninspected,null,"Select "+a.Target);
                if(!reader.Both("Button / "+a.Id))
                    return a.Kind==Kinds[4] && reader.Both("Result / "+a.Id)
                        ? new(Eligibility.Waiting,null,"Waiting for ability")
                        : new(Eligibility.Uncertain,null,"Cannot verify the control for "+a.Target);
                return new(Eligibility.Eligible,a.Buy ? reader.Number("Price / "+a.Id) : null,"");
            });
            var choice = real ? await Task.Run(Choose,ct) : Choose();
            ct.ThrowIfCancellationRequested();
            while(choice.Status == Eligibility.Uninspected)
            {
                var select = choice.Step;
                var tower = planner.Plan.Actions.First(x=>x.Place && string.Equals(x.Target,select.Target,StringComparison.OrdinalIgnoreCase));
                pendingInput=true;
                await Task.Run(()=>reader.Select(select,tower,ct),ct);
                ct.ThrowIfCancellationRequested();
                pendingInput=false;
                cash=reader.Data.Cash; r=reader.Data.Round;
                money="$"+cash;
                round=r+(reader.Data.Limit>0 ? "/"+reader.Data.Limit : "");
                choice=await Task.Run(Choose,ct);
                ct.ThrowIfCancellationRequested();
                if(choice.Status==Eligibility.Uninspected)
                {
                    Files.Check(deferred.Add(select.Id) && choice.Step.Id!=select.Id,"Selection uncertain. Inspect the target.");
                    ct.ThrowIfCancellationRequested();
                }
            }
            if(choice.Status is Eligibility.Invalid or Eligibility.Uncertain)
                throw new InvalidOperationException(choice.Reason);
            var chosen=choice.Status==Eligibility.Eligible ? choice.Step : null;
            waiting = choice.Reason;
            next = choice.Step is Step display ? display.Label + " " + display.Target : "—";
            if (chosen != null)
            {
                bool success;
                if (real)
                {
                    pendingInput=true;
                    await Task.Run(() => reader.Execute(chosen.Id, chosen, ct), ct);
                    ct.ThrowIfCancellationRequested();
                    pendingInput=false;
                    success = true;
                }
                else
                {
                    success = sim.Apply(chosen);
                    money = "$" + sim.Cash;
                }
                planner.Verify(chosen, chosen.Target, success);
                used = true;
                Log("Verified · " + chosen.Label + " " + chosen.Target);
                action = planner.Done.Count + "/" + planner.Plan.Actions.Count;
                var following = planner.Candidates().FirstOrDefault();
                next = following == null ? "—" : following.Label + " " + following.Target;
                if (following == null)
                {
                    if(!(continueRounds && rounds==Progression[1])) state = "Complete";
                    waiting = "—";
                    Log("Strategy complete");
                    Paint();
                }
                RefreshQueue();
            }
            else if (real && ShouldStartRound(reader.Data.State))
            {
                pendingInput=true;
                await Task.Run(() => reader.BeginRound(ct), ct);
                ct.ThrowIfCancellationRequested();
                used = true;
                pendingInput=false;
                Log("Round started");
            }
            else if (!real && rounds == Progression[1] && sim.Tick % 7 == 0)
                Log("Simulation · Started round " + r);
        }
        UpdateStats();
        if (used || !active.Any(x => x))
            return;
        // Rotate the first eligible helper to keep frequent drops from blocking abilities.
        for (int j = 0; j < 3; j++)
        {
            int n = (cycle + j) % 3;
            if (!active[n])
                continue;
            if (n == 0)
            {
                bool drop = false;
                foreach (var name in new[] { "Banana", "Crate" })
                {
                    if (name == "Banana" ? !cfg.Bananas : !cfg.Crates)
                        continue;
                    pendingInput=real;
                    drop = real ? await Task.Run(() => reader.Collect(name, ct), ct) : cycle % 4 == 0;
                    ct.ThrowIfCancellationRequested();
                    pendingInput=false;
                    if (drop)
                    {
                        Log(source + " · " + name + (real ? " disappeared · collection unconfirmed" : " collected"));
                        break;
                    }
                }
                if (drop)
                    return;
                continue;
            }
            bool power = n == 2;
            if (power ? !usage.PowerAllowed(r, cfg.PowerRound, cfg.Limit) : !usage.AbilityAllowed(r, cfg.StartRound, cfg.Repeat))
                continue;
            string id = power ? "Power / " + cfg.Power : "Ability / " + cfg.Ability;
            if (real)
            {
                bool ready = await Task.Run(() =>
                {
                    if (!reader.Both("Button / " + id))
                    {
                        if (reader.Both("Result / " + id))
                            return false;
                        throw new InvalidOperationException("Cannot identify " + id);
                    }
                    if (power)
                        Files.Check(reader.Number("Count / " + id) > 0, "Power unavailable.");
                    return true;
                }, ct);
                ct.ThrowIfCancellationRequested();
                if (!ready)
                    continue;
            }
            else if (!power && cycle % 5 != 0)
                continue;
            if (power && cfg.Confirm && !confirmedPower)
            {
                if (!Yes("Use " + cfg.Power + " once? " + usage.Used + " of " + cfg.Limit + " used. " + (real ? "Switch back to the game in 4 seconds." : "Simulation only.")))
                {
                    ct.ThrowIfCancellationRequested();
                    active[2] = false;
                    Paint();
                    return;
                }
                ct.ThrowIfCancellationRequested();
                confirmedPower = true;
                if (real)
                {
                    await Task.Delay(4000, ct);
                    return;
                }
            }
            if (power)
            {
                usage.Used++;
                confirmedPower = false;
            }
            pendingInput=real;
            if (real)
                await Task.Run(() => reader.Execute(id, null, ct, power), ct);
            ct.ThrowIfCancellationRequested();
            pendingInput=false;
            if (power && page == 3)
                Navigate(3);
            if (!power)
                usage.LastAbility = r;
            Log(source + " · Activated " + id);
            if (power && usage.Used >= cfg.Limit)
            {
                active[2] = false;
                reasons[2] = "Session limit reached";
                Paint();
            }
            return;
        }
    }
}

