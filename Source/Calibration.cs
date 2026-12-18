using Microsoft.Win32;
namespace Helper;

partial class Shell
{
    Calibration cal = new();
    GameWindow game;
    string AbilityKey => "Ability / " + assist.Ability;
    string PowerKey => "Power / " + assist.Power;
    bool Idle() => !transitioning && !engaged && owner.Completion.IsCompleted && recordTask.IsCompleted;
    async Task<(Frame, Frame)> Pair()
    {
        Files.Check(Idle(), "Stop active features before taking a diagnostic capture.");
        var g = game ?? throw new InvalidOperationException("Select the game window first.");
        status.Text = "Switch to the game within 3 seconds.";
        var generation=stopGeneration;
        await Task.Delay(3000);
        Files.Check(Idle() && game==g && generation==stopGeneration,"Screen check canceled.");
        return await Task.Run(() => { var a = g.Capture(); Thread.Sleep(90); return (a, g.Capture()); });
    }
    static ScreenReport CompareScreens(Frame a,Frame b)
    {
        Files.Check(a.W==b.W && a.H==b.H,"Window size changed between captures.");
        var x = Board.Find(a).Inspect();
        var y = Board.Find(b).Inspect();
        Files.Check(x.Board.Map==y.Board.Map,"Play area moved between captures.");
        var evidence=Evidence.For(a,b);
        var differences=new List<string>();
        void Note<T>(Observation<T> observation) { if(observation.Status!=ReadStatus.Valid) differences.Add(observation.Reason); }
        Note(evidence.Number(x.Cash,y.Cash,"Money"));
        Note(evidence.Number(x.Round,y.Round,"Round",true));
        Note(evidence.Compare(x.Panel,y.Panel,"Panel"));
        if(!x.Prices.SequenceEqual(y.Prices)) differences.Add("Shop prices changed.");
        if(!x.Details.SequenceEqual(y.Details)) differences.Add("Upgrade or sell values changed.");
        Files.Check(differences.Count==0,string.Join("\n",differences)+"\nRead only · No input sent.");
        evidence.CheckFresh();
        return y;
    }
    async void TestScreen()
    {
        if(diagnostic)return;
        diagnostic=true;
        var selectedWindow=game;
        checkedGame=null; pricesChecked=false;
        lastReading="Checking…";
        try
        {
            var (a, b) = await Pair();
            Files.Check(game==selectedWindow && Idle(),"Repeat the check for the selected window.");
            if (cal.TrackBoard || cal.Areas.Count == 0)
            {
                var report = await Task.Run(() =>
                {
                    if(cal.Corrections.Count>0){
                        var evidence=Evidence.For(a,b);
                        ScreenReport Read(Frame f)=>Board.Find(f).Inspect(cal);
                        var x=Read(a); var y=Read(b);
                        evidence.Number(x.Cash,y.Cash,"Money").Require();
                        evidence.Number(x.Round,y.Round,"Round",true).Require();
                        Files.Check(x.Panel==y.Panel && x.Prices.SequenceEqual(y.Prices) && x.Details.SequenceEqual(y.Details),"Screen changed. Repeat the check.");
                        return y;
                    }
                    return CompareScreens(a,b);
                });
                if (Idle() && selectedWindow==game){
                    if(cal.TrackBoard) {
                        AutoProfile.CheckWindow(cal,game);
                        cal.Size(b.W,b.H);
                        Files.Check(Profiles.Validated(report) && (cal.Get("Play area") with {Pattern=null})==report.Board.Map,"Layout changed. Repeat setup.");
                    }
                    checkedGame=game;
                    RememberPrices(report,false);
                    lastReading="Two captures agreed";
                    ShowReport(report, "Two captures");
                }
                return;
            }
            var r = await Task.Run(() => Reading.Stable(a, b, cal, Evidence.For(a,b)));
            if(!Idle() || selectedWindow!=game)return;
            checkedGame=game;
            lastReading="Manual check passed";
            Warn("Money $" + r.Cash + "  ·  Round " + r.Round + "  ·  " + r.State);
        }
        catch (Exception e) { lastReading="Needs review"; Warn(e.Message); }
        finally { diagnostic=false; if(page==4) Navigate(4); }
    }
    partial void ReadPrice(Step step) => ReadPriceAsync(step);
    async void ReadPriceAsync(Step a)
    {
        try
        {
            cal.CheckStep(plan, a);
            var (x, y) = await Pair();
            var profile=AutoProfile.Resolve(cal,plan);
            var id = "Price / " + a.Id;
            var n = await Task.Run(() =>
            {
                var price = x.Read(profile, id);
                Files.Check(price == y.Read(profile, id) && x.Match(profile, "Button / " + a.Id) && y.Match(profile, "Button / " + a.Id), "Price or item uncertain.");
                return price;
            });
            if (Current == a && page == 0)
            {
                a.Price = n;
                Change(true);
            }
            status.Text = "Detected price  ·  $" + n;
        }
        catch (Exception e) { Warn(e.Message); }
    }
    async void OpenCalibration(bool capture,string focusKey=null)
    {
        if (!Idle())
        {
            Warn("End all active sessions before calibration.");
            return;
        }
        try
        {
            Frame f;
            if (capture)
            {
                var pair = await Pair();
                f = pair.Item2;
            }
            else
            {
                var dialog = new OpenFileDialog { Filter = "Full game client (*.png)|*.png" };
                if (dialog.ShowDialog(this) != true)
                    return;
                f = await Task.Run(() => Frame.From(Files.Image(Convert.ToBase64String(File.ReadAllBytes(dialog.FileName)))));
            }
            if (!Idle())
                return;
            var board = await Task.Run(() => { try { return Board.Find(f); } catch (InvalidDataException) { return null; } });
            if (Idle())
                Calibrate(f, board,focusKey);
        }
        catch (Exception e) { Warn(e.Message); }
    }
    void Calibrate(Frame f, Board board, string focusKey=null,Calibration candidate=null)
    {
        var local = Copy(candidate??cal);
        if(focusKey=="Play area" && candidate!=null)
        {
            local.TrackBoard=false;
            local.Display=null;local.Interface=null;local.Shop.Clear();local.Corrections.Clear();local.Origin="Manual";
        }
        if(candidate==null && board!=null && focusKey is "Round" or "Money" &&
           board.Left==0 && board.Width==f.W && Math.Abs(f.H-2*board.Top-970*board.Scale)<=4 && cal.Areas.Count==0)
            local=Profiles.Layout(new(),(double)f.W/f.H,board.Map);
        if(local.Display!=null && !AutoProfile.Compatible(local.Display,f.W,f.H,0)){
            if(!Yes("Window size changed. Start a new profile? The previous file will be backed up."))return;
            local=new();
        }
        if (local.Aspect != 0 && Math.Abs((double)f.W / f.H / local.Aspect - 1) > .012)
        {
            if (!Yes("Aspect ratio changed. Start a new calibration? Saving replaces the old profile."))
                return;
            local = new();
        }
        local.Aspect = (double)f.W / f.H;
        var w = new Window { Title = "Screen calibration", Owner = this, Width = Math.Min(1100, SystemParameters.WorkArea.Width), Height = Math.Min(780, SystemParameters.WorkArea.Height), MinWidth = 800, MinHeight = 540, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = B("Base"), FontSize = 14 };
        bool supported = board != null && Math.Abs(board.Width - f.W) <= 2 && board.Left <= 1 && Math.Abs(f.H-2*board.Top-970*board.Scale)<=4;
        var grid = GridOf(null, [0, -1, 0, 0, 0, 0]);
        w.Content = grid.Space(15, 12, 15, 12);
        var names = Calibration.Basic.ToDictionary(x => x, x => x);
        void Add(string id, string display, params string[] namesOfParts)
        {
            foreach (var part in namesOfParts)
                names[part + " / " + display] = part + " / " + id;
        }
        foreach (var (a, i) in plan.Actions.Select((v, i) => (v, i)))
            Add(a.Id, "#" + (i + 1) + " " + a.Label + " " + a.Target, "Button", "Price", "Selected", "Result");
        Add(AbilityKey, AbilityKey, "Button", "Result");
        Add(PowerKey, PowerKey, "Button", "Count", "Result");
        var view = new Canvas { Background = new ImageBrush(f.Bitmap()), Width = f.W, Height = f.H };
        var vb = new Viewbox { Child = view, Stretch = Stretch.Uniform };
        Box(vb).At(grid, 0, 1);
        var rect = new System.Windows.Shapes.Rectangle { Stroke = Brushes.Gold, StrokeThickness = Math.Max(2, f.W / 600), Fill = ColorOf("#20FFCC33") };
        view.Children.Add(rect);
        Point start = new();
        Zone selection = null;
        var msg = Hint("Drag a rectangle. For numbers, include digits only. For a button, include its distinctive artwork.");
        msg.At(grid, 0, 2);
        var label = Edit("", 100);
        var key = Edit("", 54).Help("Optional letter or number for this button");
        void Show(Zone z)
        {
            selection = z;
            rect.Visibility = z == null ? Visibility.Hidden : Visibility.Visible;
            if (z == null)
                return;
            Canvas.SetLeft(rect, z.X * f.W);
            Canvas.SetTop(rect, z.Y * f.H);
            rect.Width = z.W * f.W;
            rect.Height = z.H * f.H;
        }
        var role = Pick(names.Keys, names.FirstOrDefault(x=>x.Value==focusKey).Key ?? "Play area", 310);
        string Id() => names[(string)role.SelectedItem];
        void Refresh()
        {
            Show(local.Areas.GetValueOrDefault(Id()));
            key.Text = local.Shortcuts.GetValueOrDefault(Id(), "");
            label.Clear();
        }
        role.SelectionChanged += (_, _) => Refresh();
        Refresh();
        view.MouseLeftButtonDown += (_, e) => { start = e.GetPosition(view); view.CaptureMouse(); };
        view.MouseMove += (_, e) => { if (!view.IsMouseCaptured) return; var p = e.GetPosition(view); double x = Math.Clamp(p.X, 0, f.W), y = Math.Clamp(p.Y, 0, f.H); Show(new(Math.Min(x, start.X) / f.W, Math.Min(y, start.Y) / f.H, Math.Abs(start.X - x) / f.W, Math.Abs(start.Y - y) / f.H)); };
        view.MouseLeftButtonUp += (_, _) => view.ReleaseMouseCapture();
        void Safe(Action act)
        {
            try
            {
                act();
            }
            catch (Exception e) { msg.Text = e.Message; }
        }
        void SaveRegion()
        {
            Files.Check(selection != null && selection.W * f.W >= 4 && selection.H * f.H >= 4, "Select a region first.");
            var z = selection;
            string id = Id();
            var step = plan.Actions.FirstOrDefault(a => id.EndsWith(" / " + a.Id));
            if (step != null)
            {
                string signature = local.Signature(plan, step);
                if (local.Bindings.GetValueOrDefault(step.Id) != signature)
                {
                    foreach (string part in new[] { "Button", "Price", "Selected", "Result" })
                    {
                        var name = part + " / " + step.Id;
                        local.Areas.Remove(name);
                        local.Shortcuts.Remove(name);
                    }
                    local.Bindings[step.Id] = signature;
                }
            }
            if (key.Text.Length > 0)
                Files.Check(key.Text.Length == 1 && char.IsAsciiLetterOrDigit(key.Text[0]) && id.StartsWith("Button / "), "Choose one letter or digit for a button.");
            bool number = id is "Money" or "Round" or "Round limit" || id.StartsWith("Price /") || id.StartsWith("Count /");
            if (number && label.Text != "" && (!local.TrackBoard || id == "Round limit" || id.StartsWith("Count /")))
                f.Learn(local, z, label.Text);
            if(local.TrackBoard && (id is "Money" or "Round")){
                Files.Check(label.Text.Length>0,"Enter the digits shown for this field.");
                f.Learn(local,z,label.Text);
                local.Corrections.Add(id);
                if(local.Interface is {} u)local.Interface=id=="Money"?u with {MoneyStatus=FieldState.Detected}:u with {RoundStatus=FieldState.Detected};
            }
            var patch = f.Patch(z);
            if (!number && id != "Play area")
                Files.Check(patch.Distinct().Count() > 10, "Choose a distinctive part of the image.");
            if(id=="Play area" && local.Areas.TryGetValue(id,out var prior) && (prior with {Pattern=null})!=(z with {Pattern=null})) {
                local=new Calibration{Aspect=(double)f.W/f.H};
                msg.Text="Layout changed · previous control references cleared.";
            }
            local.Areas[id] = z with
            {
                Pattern = patch
            };
            if (key.Text != "")
                local.Shortcuts[id] = key.Text.ToUpperInvariant();
            else
                local.Shortcuts.Remove(id);
            msg.Text = "Region set  ·  Learned digits " + string.Join(" ", local.Digits.Keys.Order()) + "  ·  Save profile to keep changes.";
        }
        Row(T("Region", 64), role, T("Button key").Space(16, 0, 8), key, Btn("Remove", () => { if(Id()=="Play area")local=new Calibration{Aspect=(double)f.W/f.H}; else {local.Areas.Remove(Id()); local.Shortcuts.Remove(Id()); local.Corrections.Remove(Id());} Refresh(); }).Space(12)).Space(0, 0, 0, 10).At(grid);
        Row(T("Digits shown").Space(0, 0, 10), label.Space(0, 0, 10), Btn("Set region", () => Safe(SaveRegion), "\uE73E", true),
            Btn("Test region", async () => { try { var id = Id(); var snapshot = Copy(local); msg.Text = await Task.Run(() => id is "Money" or "Round" or "Round limit" || id.StartsWith("Price /") || id.StartsWith("Count /") ? "Read " + f.Read(snapshot, id) : f.Match(snapshot.Get(id)) ? "Visual match" : "No match"); } catch (Exception e) { msg.Text = e.Message; } }),
            Btn("Use play area as map", () => Safe(() => { var crop = new CroppedBitmap(f.Bitmap(), f.Rect(local.Get("Play area"))); plan.Image = Files.Png(crop); dirty = true; msg.Text = "Map added to your current strategy. Save it in Editor."; }))).At(grid, 0, 3);
        Row(Btn("Save profile", () => Safe(() => { Files.Check(!local.TrackBoard || supported, "Tracking requires an unobstructed game client, without desktop margins."); Files.Check(Idle(),"Stop active sessions first."); if(local.TrackBoard)AutoProfile.ManualLayout(local,board);
            Profiles.Save(FileFor("calibration.json"), local); cal = local; checkedGame=null; lastReading="Test again after changes"; w.DialogResult = true; }), "\uE74E", true), Btn("Cancel", () => w.Close()), Hint("Manual mode needs examples of digits 0–9.")).Space(0, 12).At(grid, 0, 4);
        var auto = Check("Track detected regions except corrected numbers", local.TrackBoard, b =>
        {
            local.TrackBoard = b;
            if(!b)local.Corrections.Clear();
            if(!b){local.Display=null;local.Interface=null;local.Shop.Clear();local.Origin="Manual";}
            if (b && supported)
            {
                local=Profiles.Layout(local,(double)f.W/f.H,board.Map);
                role.SelectedItem = "Play area";
                Refresh();
                msg.Text = "Play area detected. Game states, action controls and results still require calibration.";
            }
        });
        auto.IsEnabled = supported || local.TrackBoard;
        Row(auto, Hint(supported ? "Use the built-in digit library for this layout." : "Capture the full game client to enable tracking.").Space(16)).Space(0, 10).At(grid, 0, 5);
        w.ShowDialog();
        Navigate(4);
    }
}




