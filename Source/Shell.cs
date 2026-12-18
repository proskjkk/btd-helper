using System.Windows.Interop;
using System.Windows.Documents;
namespace Helper;

partial class Shell : Window
{
    Options o = new(), draft;
    Plan plan = Plan.Sample();
    List<Plan> plans = new();
    bool test, dirty;
    int page, selected = 1, category;
    Grid root = GridOf(null, [48, -1, 38]);
    ContentControl workspace = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    StackPanel nav = Row();
    TextBlock status = T("Simulation  ·  Demo data"), emergency = T(""), info = T("");
    Window overlay;
    TextBlock[] metrics, mini;
    string state = "Stopped", next = "—", waiting = "—", money = "—", round = "—", action = "—";
    bool[] active = new bool[3];
    string mode = "Sequential", rounds = Progression[0], source = "Simulation", recordMode = "Manual hotkey";
    string[] sources = ["Simulation", "Calibrated game"];
    DataGrid queue, recordGrid;
    ListBox history;
    List<string> log = new();
    List<Step> recorded = new();
    string recStatus = "Stopped";
    string[] assistNames = ["Auto Collect Bananas", "Auto Activate Abilities", "Auto Activate Powers"];
    AssistPreferences assist = new();
    class AssistPreferences
    {
        public string Ability = "Ability 1", Power = "Power 1";
        public int StartRound = 1, Repeat, PowerRound = 10, Limit = 1;
        public bool Confirm = true, Bananas = true, Crates = true;
    }
    public Shell(bool testing = false)
    {
        test = testing;
        var res = Application.Current.Resources;
        res.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/BTD6 Helper;component/Theme.xaml", UriKind.Relative) });
        plans.Add(plan);
        LoadLocal();
        if(!test)SelectWindow(AutoProfile.Choose(GameWindow.Find(),null));
        mode = plan.Mode;
        rounds = o.Rounds;
        Title = "BTD6 Helper";
        Width = Math.Min(1030, SystemParameters.WorkArea.Width);
        Height = Math.Min(795, SystemParameters.WorkArea.Height);
        MinWidth = 870;
        MinHeight = 630;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new("Segoe UI");
        FontSize = 14;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        ApplyTheme();
        var bar = GridOf([-1, 0, 0]);
        bar.Ref(Panel.BackgroundProperty, "Base");
        Row(Icon("\uEA3B", "Gold").Space(0, 0, 10), status).Space(17).At(bar);
        info.Space(0, 0, 18).At(bar, 1);
        Row(Line(true).Space(0, 8, 18, 8), emergency).Space(0, 0, 17).At(bar, 2);
        nav.Space(14, 0, 0, 1).At(root);
        Line().At(root).VerticalAlignment = VerticalAlignment.Bottom;
        workspace.At(root, 0, 1);
        bar.At(root, 0, 2);
        Line().At(root, 0, 2).VerticalAlignment = VerticalAlignment.Top;
        root.Ref(Panel.BackgroundProperty, "Base");
        TextElement.SetFontSize(root, 14);
        TextElement.SetFontFamily(root, FontFamily);
        Content = root;
        SourceInitialized += (_, _) => { if (!test) { Caption(this); SetupKeys(); } };
        Loaded += (_, _) => { if (!test) ShowOverlay(); };
        bool drained=false, closing=false;
        Closing += async (_, e) => {
            if(drained) return;
            if(closing) { e.Cancel=true; return; }
            if (!test && (dirty || recorded.Count > 0) && !Yes("Close and discard unsaved strategy changes and the recording buffer?")) { e.Cancel = true; return; } closing=true; EndAll(); overlay?.Close();
            if(!owner.Completion.IsCompleted || !recordTask.IsCompleted) {
                e.Cancel=true; IsEnabled=false;
                await Task.WhenAll(owner.Completion,recordTask);
                drained=true;
                _ = Dispatcher.BeginInvoke(new Action(Close));
            }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (e.Key == Key.S)
                {
                    Manage("Save");
                    e.Handled = true;
                }
                if (e.Key == Key.Tab)
                {
                    Navigate((page + 1) % 5);
                    e.Handled = true;
                }
            }
        };
        Navigate(0);
    }
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int len);
    static void Caption(Window w)
    {
        int dark = ((SolidColorBrush)B("Base")).Color.R < 128 ? 1 : 0;
        DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 20, ref dark, 4);
    }
    void ApplyTheme()
    {
        Palette(Application.Current.Resources, o, o.Theme);
        root.Background = B("Base");
        this.Ref(BackgroundProperty, "Base").Ref(ForegroundProperty, "Ink");
        emergency.Text = "Emergency stop   " + o.Stop;
        if (IsLoaded && !test)
            Caption(this);
    }
    void Navigate(int i)
    {
        if (i != 4 || page != 4)
            draft = Copy(o);
        page = i;
        nav.Children.Clear();
        for (int j = 0; j < 5; j++)
        {
            int n = j;
            var b = Btn(Tabs[n], () => Navigate(n));
            b.Content = Row(Icon(Icons[n], n == page ? "Gold" : "Ink"), T(Tabs[n], double.NaN, n == page).Space(9));
            b.MinWidth = 108;
            b.Padding = new(16, 0, 16, 0);
            b.Height = 46;
            b.Background = Brushes.Transparent;
            b.BorderThickness = new(0, 0, 0, 2);
            b.BorderBrush = n == page ? B("Gold") : Brushes.Transparent;
            b.Margin = new(0);
            nav.Children.Add(b);
        }
        metrics = null;
        queue = null;
        history = null;
        recordGrid = null;
        workspace.Content = i switch
        {
            0 => Editor(),
            1 => Recorder(),
            2 => Player(),
            3 => Assistance(),
            _ => Settings()
        };
        UpdateStats();
    }
    int stopGeneration;
    bool Yes(string s)
    {
        var previous = stopGeneration;
        return !test && MessageBox.Show(this, s, Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes && previous == stopGeneration;
    }
    void Warn(string s)
    {
        status.Text = s;
        if (!test)
            MessageBox.Show(this, s, Title, MessageBoxButton.OK, MessageBoxImage.Information);
    }
    void Guard(Action a)
    {
        try
        {
            a();
        }
        catch (Exception e) { Warn(e.Message); }
    }
    void Log(string s)
    {
        var item = DateTime.Now.ToString("HH:mm:ss") + "   " + s;
        log.Insert(0, item);
        if (log.Count > 100)
            log.RemoveAt(100);
        history?.Items.Refresh();
        WriteLog(item);
    }
    StackPanel Library(bool shortBar = false)
    {
        var p = Pick(plans.Select(x => x.Name).Append(plan.Name).Distinct(), plan.Name, shortBar ? 205 : 231, s => Switch(s)).Help("Select a strategy");
        return Row(T("Strategy", 70), p.Space(0, 0, 12), Btn("New", () => Manage("New"), "\uE7C3"), Btn("Save", () => Manage("Save"), "\uE74E"),
           Tool("\uE712", "Rename, duplicate or delete strategy", Menu), Line(true).Space(4, 2, 14, 2),
           Btn("Import", () => Manage("Import"), "\uE896"), Btn("Export", () => Manage("Export"), "\uE898"));
    }
    void Menu()
    {
        var m = new ContextMenu { Background = B("Base"), Foreground = B("Ink") };
        foreach (var s in new[] { "Rename", "Duplicate", "Delete" })
        {
            var item = new MenuItem { Header = s };
            item.Click += (_, _) => Manage(s);
            m.Items.Add(item);
        }
        m.IsOpen = true;
    }
    Grid Surface(UIElement toolbar, UIElement body)
    {
        var g = GridOf(null, [0, 1, -1]);
        ((FrameworkElement)toolbar).Space(17, 13, 14, 12).At(g);
        Line().At(g, 0, 1);
        ((FrameworkElement)body).Space(16, 12, 16, 14).At(g, 0, 2);
        return g;
    }
    Grid Editor()
    {
        var top = Stack(Library(), Row(T("Map", 70), Pick(Maps, plan.Map, 231, s => { if (plan.Map != s) { plan.Map = s; dirty = true; } }, true).Space(0, 0, 20),
            T("Execution", 83), Pick(Modes, plan.Mode, 164, s => { mode = plan.Mode = s; dirty = true; }).Space(0, 0, 20),
            plan.Image.Length == 0 ? null : Btn("Change image", () => MapImage(), "\uEB9F")).Space(0, 12));
        var body = GridOf(null, [-1, 14, 192]);
        body.RowDefinitions[0].MinHeight = 154;
        body.RowDefinitions[2].MinHeight = 174;
        var panes = GridOf([-44, 14, -56]);
        panes.At(body);
        panes.ColumnDefinitions[0].MinWidth = 230;
        panes.ColumnDefinitions[2].MinWidth = 435;
        Split(panes, 1);
        Split(body, 1, false);
        var canvas = GridOf();
        Box(canvas).At(panes);
        var side = GridOf([-1, 54]);
        side.At(panes, 2);
        var table = Table(("#", "N", 43), ("Action", "Label", -1), ("Target", "Target", -1.36), ("Condition", "Condition", -1.5));
        table.At(side);
        var tools = Stack();
        Scroll(tools).At(side, 1);
        tools.HorizontalAlignment = HorizontalAlignment.Right;
        string[] cmds = ["Add action", "Edit action", "Duplicate action", "Delete action", "Move up", "Move down"];
        string[] glyphs = ["\uE710", "\uE70F", "\uE8C8", "\uE74D", "\uE70E", "\uE70D"];
        for (int k = 0; k < 6; k++)
        {
            int n = k;
            tools.Children.Add(Tool(glyphs[k], cmds[k], () => Mutate(n)).Space(0, 0, 0, 7));
        }
        var details = GridOf();
        Box(details).At(body, 0, 2);
        BindEditor(canvas, table, details);
        return Surface(top, body);
    }
    StackPanel Stats(out TextBlock[] labels)
    {
        var s = Stack();
        labels = Enumerable.Range(0, 6).Select(i => T("", double.NaN, i == 0, i == 0 ? "Gold" : "Ink").Space(0, 2, 0, 2)).ToArray();
        foreach (var l in labels)
            s.Children.Add(l);
        return s;
    }
    void UpdateStats()
    {
        string[] values = [playerLabel + "  ·  " + source, "Money: " + money, "Round: " + round, "Action: " + action, "Next: " + next, "Waiting: " + waiting];
        foreach (var set in new[] { metrics, mini })
            if (set != null)
                for (int i = 0; i < 6; i++)
                {
                    if (set[i].Text != values[i])
                    {
                        Set(set[i], values[i]);
                        set[i].ToolTip = values[i];
                    }
                }
    }
    StackPanel Transport(bool small = false)
    {
        var start=Btn(state == "Paused" ? "Resume" : "Start", () => ControlRun("Start"), "\uE768", true);
        start.IsEnabled=!review && !running && Blocked()=="";
        return Row(start, Btn("Pause", () => ControlRun("Pause"), "\uE769"), Btn("Stop", () => ControlRun("Stop"), "\uE71A"));
    }
    Grid Player()
    {
        var top = Stack(Library(true), Row(T("Execution", 79), Pick(Modes, mode, 128, s => mode = s), T("Rounds", 66).Space(16), Pick(Progression, rounds, 190, s => { rounds = s; Navigate(2); }),
          T("Source", 64).Space(16), SourcePicker()).Space(0, 12));
        top.IsEnabled = !hasMacro;
        var body = GridOf([-36, 15, -64], [-1, 14, 155]);
        body.ColumnDefinitions[0].MinWidth = 300;
        var left = Stack(Transport(), Readiness(-1), Stats(out metrics).Space(0, 12, 0, 10), Check("Show overlay", o.Show, b => { o.Show = b; ShowOverlay(); SaveOptions(); }), Hint("Start with a fresh game. External automation may violate Ninja Kiwi’s rules."));
        if(rounds==Progression[1]) {
            var follow=Check("Continue rounds after strategy",continueRounds,b=>{continueRounds=b;Navigate(2);});
            follow.IsEnabled=!hasMacro;
            left.Children.Add(follow);
        }
        Scroll(left).At(body);
        Split(body, 1);
        Split(body, 1, false);
        queue = Table(("#", "N", 44), ("Action", "Label", -1), ("Target", "Target", -1), ("Condition", "Condition", -1.4), ("Status", "Result", -1));
        queue.At(body, 2);
        RefreshQueue();
        var bottom = GridOf(null, [30, -1]);
        bottom.At(body, 0, 2);
        Grid.SetColumnSpan(bottom, 3);
        T("Activity", double.NaN, true).At(bottom);
        history = new ListBox { ItemsSource = log, Background = B("Field"), Foreground = B("Ink"), BorderBrush = B("Edge"), Padding = new(5) };
        history.At(bottom, 0, 1);
        return Surface(top, body);
    }
    ComboBox SourcePicker() => Pick(sources, source, 170, s => ChangeSource(s));
    Grid Recorder()
    {
        var recordButton=Btn("Record", () => Record("Record"), "\uEA3B", true);
        recordButton.IsEnabled=Blocked(3)=="";
        var head = Stack(Row(T("Strategy", 73), Pick(plans.Select(x => x.Name).Append(plan.Name).Distinct(), plan.Name, 213, s => Switch(s)), T("Map", 50).Space(18), Pick(Maps, plan.Map, 183, s => { plan.Map = s; dirty = true; }, true),
            Pick(new[] { "Manual hotkey", "Automatic" }, recordMode, 164, s => { if (recStatus == "Stopped") recordMode = s; Navigate(1); }).Space(18)),
            Row(SourcePicker().Space(0, 0, 12), recordButton, Btn("Pause", () => Record("Pause"), "\uE769"),
            Btn("Stop", () => Record("Stop"), "\uE71A"), T(recStatus, double.NaN, true, "Gold").Space(10)).Space(0, 12));
        head.Children.Add(Readiness(3));
        if (recordMode == "Manual hotkey")
            head.Children.Add(Row(T("Intent", 73), Pick(Kinds, manualKind, 176, v => manualKind = v), T("Item").Space(16, 0, 8), Edit(manualItem, 155, v => manualItem = v), T("Target ID").Space(16, 0, 8), Edit(manualTarget, 152, v => manualTarget = v)).Space(0, 12));
        else
            head.Children.Add(Hint(live ? "Experimental · Detects calibrated strategy transitions only." : "Simulation replays five labeled demo events. No game input is sent."));
        var body = GridOf(null, [0, -1, 0]);
        Hint("Use " + o.Record + " to capture at the pointer. Review uncertain actions in Editor before saving. Only confirmed actions can play.").At(body);
        recordGrid = Table(("#", "N", 45), ("Action", "Kind", -1), ("Target", "Target", -1), ("Round", "Round", 80), ("Observation", "Note", -2), ("Status", "Flag", 116));
        recordGrid.At(body, 0, 1);
        RefreshRecording();
        Row(Btn("New recording", () => Record("New"), "\uE710"), Btn("Add intent", () => Record("Add"), "\uE70F"), Tool("\uE70E", "Move up", () => Record("Up")), Tool("\uE70D", "Move down", () => Record("Down")), Tool("\uE74D", "Remove", () => Record("Delete")),
            Btn("Review in Editor", () => Record("Review"), "\uE8A5", true), Btn("Save as…", () => Record("Save"), "\uE74E")).Space(0, 12).At(body, 0, 2);
        return Surface(head, body);
    }
    Grid Assistance()
    {
        var s = Stack();
        string[] desc = ["Move the pointer over matching drops. Automatically collecting farms need no input.", "Use one selected ability when ready, or repeat from a chosen round.", "Use owned consumables only. BTD6 Helper never buys or replenishes powers."];
        for (int i = 0; i < 3; i++)
        {
            int n = i;
            var check = Check(assistNames[i], active[i], b => ToggleAssist(n, b));
            check.FontWeight = FontWeights.SemiBold;
            check.IsEnabled=active[i] || !live || Blocked(i)=="";
            s.Children.Add(Row(check, T(active[i] ? "Running · " + source : reasons[i] != "" ? reasons[i] : "Disabled", double.NaN, false, active[i] ? "Gold" : "Muted").Space(18)).Space(0, 6));
            s.Children.Add(Hint(desc[i]).Space(25, 3, 0, 8));
            var configuration = (i == 0 ? Row(Check("Bananas", assist.Bananas, b => assist.Bananas = b), Check("Farm crates", assist.Crates, b => assist.Crates = b).Space(25)) :
                i == 1 ? Row(T("Ability", 75), Edit(assist.Ability, 160, v => assist.Ability = v), T("From round").Space(22, 0, 10), Number(assist.StartRound, 64, v => assist.StartRound = v, 1),
                T("Repeat every").Space(22, 0, 10), Number(assist.Repeat, 60, v => assist.Repeat = v), T("rounds  ·  0 when ready").Space(8)) :
                Stack(Row(T("Power", 75), Edit(assist.Power, 160, v => assist.Power = v), T("From round").Space(22, 0, 10), Number(assist.PowerRound, 64, v => assist.PowerRound = v, 1),
                T("Session limit").Space(22, 0, 10), Number(assist.Limit, 60, v => assist.Limit = v, 1, 99), T("Used " + usage.Used).Space(14)),
                Check("Confirm each use", assist.Confirm, b => assist.Confirm = b).Space(0, 10))).Space(25, 0, 0, 15);
            configuration.IsEnabled = !active.Any(x => x);
            s.Children.Add(configuration);
            if(live)s.Children.Add(Readiness(n));
            s.Children.Add(Line().Space(0, 4, 0, 10));
        }
        s.Children.Add(Row(Btn("Save preferences", () => { SaveOptions(); Navigate(3); }, "\uE74E"), Btn("End session", () => EndAll()), T("External automation may violate Ninja Kiwi’s rules.").Space(8)));
        return Surface(Row(T("Source", 70), SourcePicker(), T("Works independently of the Player.", double.NaN, false, "Muted").Space(18)), Scroll(s));
    }
    partial void LoadLocal(); partial void SaveOptions(); partial void WriteLog(string item);
    partial void Manage(string cmd); partial void Switch(string name); partial void Mutate(int cmd); partial void MapImage();
    partial void BindEditor(Grid canvas, DataGrid table, Grid details);
    partial void RefreshQueue(); partial void ControlRun(string cmd); partial void ChangeSource(string s); partial void ToggleAssist(int n, bool on);
    partial void Record(string cmd); partial void RefreshRecording(); partial void EndAll(); partial void SetupKeys();
}



