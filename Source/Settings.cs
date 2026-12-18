using System.Windows.Interop;
namespace Helper;

partial class Shell
{
    Grid Settings()
    {
        var g = GridOf([209, 1, -1], [-1, 1, 62]);
        var list = Stack().Space(12, 18, 8).At(g);
        string[] names = ["Appearance", "Game & Controls", "Automation"], symbols = ["\uE790", "\uE7FC", "\uE713"];
        for (int i = 0; i < 3; i++)
        {
            int n = i;
            var b = Btn(names[n], () => { category = n; Navigate(4); });
            b.Content = Row(Icon(symbols[i], category == n ? "Gold" : "Ink"), T(names[i]).Space(12));
            b.Height = 42;
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Margin = new(0, 0, 0, 3);
            b.BorderThickness = new(2, 0, 0, 0);
            b.Background = category == n ? B("Select") : Brushes.Transparent;
            b.BorderBrush = category == n ? B("Gold") : Brushes.Transparent;
            list.Children.Add(b);
        }
        Line(true).At(g, 1);
        var s = Stack().Space(24, 14, 26, 14);
        s.MaxWidth = 605;
        s.HorizontalAlignment = HorizontalAlignment.Left;
        s.Width = 545;
        void Add(FrameworkElement el) => s.Children.Add(el);
        void Choice(string key, string[] choices, string value, Action<string> change) => Add(Field(key, Pick(choices, value, double.NaN, change), 188));
        var d = draft;
        if (category == 0)
        {
            Choice("Theme", Themes, d.Theme, v => d.Theme = v);
            Choice("Accent color", ["Muted gold", "Blue", "Sage", "Rose"], d.Accent, v => d.Accent = v);
            Choice("Interface density", ["Compact", "Comfortable"], d.Density, v => d.Density = v);
            Add(Line().Space(0, 15, 0, 12));
            Add(Check("Show overlay", d.Show, b => d.Show = b));
            Add(Check("Follow application theme", d.Follow, b => { d.Follow = b; Navigate(4); }).Space(0, 6, 0, 6));
            if (!d.Follow)
                Choice("Overlay theme", Themes, d.OverlayTheme, v => d.OverlayTheme = v);
            Choice("Overlay size", ["Minimal", "Compact"], d.Size, v => d.Size = v);
            Choice("Position", ["Top right", "Top left", "Bottom right", "Bottom left", "Custom"], d.Position, v => d.Position = v);
            var slider = new Slider { Minimum = 35, Maximum = 100, Width = 280, Value = d.Opacity, TickFrequency = 1, IsSnapToTickEnabled = true };
            var label = T(d.Opacity + "%");
            slider.ValueChanged += (_, _) => { d.Opacity = (int)slider.Value; label.Text = d.Opacity + "%"; };
            Add(Field("Opacity", Row(slider, label.Space(12)), 188).Space(0, 12, 0, 12));
            Add(Row(Check("Lock position", d.Locked, b => d.Locked = b), Check("Click through overlay", d.Through, b => d.Through = b).Space(28)));
            Add(Hint("Drag the overlay title to move it. " + d.Recovery + " restores interaction or toggles visibility."));
        }
        else if (category == 1)
        {
            GameOptions(s);
            Add(Field("Mouse speed (pixels/s)", Number(d.Speed, 140, v => d.Speed = v, 120, 5000), 188));
            Choice("Input method", Methods, d.Input, v => d.Input = v);
            Add(Line().Space(0, 12, 0, 12));
            var keys = Enumerable.Range(1, 11).Select(n => "F" + n).ToArray();
            Choice("Emergency stop", keys, d.Stop, v => d.Stop = v);
            Add(Disclosure("Keyboard shortcuts",Stack(
                Field("Recover overlay",Pick(keys,d.Recovery,double.NaN,v=>d.Recovery=v),188),
                Field("Record intent",Pick(keys,d.Record,double.NaN,v=>d.Record=v),188))));
            Add(Advanced());
        }
        else
        {
            Choice("Default execution", Modes, d.Mode, v => d.Mode = v);
            Choice("Round progression", Progression, d.Rounds, v => d.Rounds = v);
            Add(Field("Cash reserve · 0 off", Number(d.Reserve, 140, v => d.Reserve = v), 188));
            Add(Disclosure("Advanced performance",Stack(Field("Read interval (ms)",Number(d.Interval,140,v=>d.Interval=v,150,3000),188),
                Hint("Shorter intervals increase processor use. Input still requires consistent readings."))));
            Add(Line().Space(0, 12, 0, 12));
            Add(T("On recognition or input failure", double.NaN, true));
            Add(Hint("Always pause. Check the game before resuming. Failed actions are never skipped or retried automatically."));
        }
        Scroll(s).At(g, 2);
        Grid.SetColumnSpan(Line().At(g, 0, 1), 3);
        var buttons = Row(Btn("Apply", Apply, "", true), Btn("Cancel", () => { draft = Copy(o); Navigate(4); }), Btn("Reset defaults", () => { draft = new(); Navigate(4); }));
        foreach (Button b in buttons.Children)
            b.MinWidth = 94;
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        buttons.Space(0, 0, 10).At(g, 2, 2);
        return g;
    }
    void Apply()
    {
        if(preferencesBlocked) { Warn("Repair settings.json before applying changes."); return; }
        if (new[] { draft.Stop, draft.Recovery, draft.Record }.Distinct().Count() != 3)
        {
            Warn("Choose three different shortcuts.");
            return;
        }
        if (engaged)
        {
            Warn("Stop playback, recording and assistance before applying settings.");
            return;
        }
        var old = o;
        o = Copy(draft);
        keysOk = true;
        SetupKeys();
        if (!keysOk)
        {
            o = old;
            SetupKeys();
            Warn("A shortcut is unavailable. Choose a different key.");
            return;
        }
        rounds = o.Rounds;
        ApplyTheme();
        SaveOptions();
        Navigate(4);
        ShowOverlay();
        status.Text = "Settings applied  ·  " + source;
    }
    bool keysOk;
    partial void GameOptions(StackPanel panel);
    [DllImport("user32")] static extern int GetWindowLong(IntPtr h, int key);
    [DllImport("user32")] static extern int SetWindowLong(IntPtr h, int key, int value);
    [DllImport("user32")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint mode);
    Grid OverlayView()
    {
        var grid = GridOf(null, [0, 1, 0]);
        Palette(grid.Resources, o, o.Follow ? o.Theme : o.OverlayTheme);
        grid.Ref(Panel.BackgroundProperty, "Base");
        var header = Row(Icon("\uE80A", "Gold").Space(12, 0, 8), T("BTD6 Helper", 176, true), Tool(o.Locked ? "\uE72E" : "\uE785", "Lock position", () => { o.Locked = !o.Locked; ShowOverlay(); SaveOptions(); }).Space(),
            Tool("\uE711", "Hide overlay", () => { o.Show = false; ShowOverlay(); SaveOptions(); }).Space()).Space(0, 4, 0, 4).At(grid);
        header.Background = Brushes.Transparent;
        header.MouseLeftButtonDown += (_, e) => { if (!o.Locked && overlay != null) { overlay.DragMove(); o.Left = overlay.Left; o.Top = overlay.Top; o.Position = "Custom"; SaveOptions(); } };
        Line().At(grid, 0, 1);
        var body = Stats(out mini).Space(13, 6, 9, 12).At(grid, 0, 2);
        if (o.Size == "Minimal")
            mini[4].Visibility = mini[5].Visibility = Visibility.Collapsed;
        body.Children.Add(Transport(true).Space(0, 9, 0, 0));
        if (o.Size == "Compact")
        {
            body.Children.Add(Line().Space(0, 12, 0, 8));
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                var toggle=Check(assistNames[i], active[i], b => ToggleAssist(n, b));
                toggle.IsEnabled=active[i] || Blocked(i)=="";
                if(!toggle.IsEnabled)toggle.ToolTip=Blocked(i);
                body.Children.Add(toggle);
            }
        }
        UpdateStats();
        return grid;
    }
    void ShowOverlay()
    {
        if (test)
            return;
        if (!o.Show)
        {
            overlay?.Close();
            overlay = null;
            mini = null;
            return;
        }
        if (overlay == null)
        {
            overlay = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, ShowActivated = false, Width = 318, SizeToContent = SizeToContent.Height, FontSize = 14, Title = "BTD6 Helper overlay" };
            overlay.SourceInitialized += (_, _) => { var h = new WindowInteropHelper(overlay).Handle; SetWindowDisplayAffinity(h, 0x11); SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000000); };
            overlay.Closed += (_, _) => { overlay = null; mini = null; };
        }
        overlay.Content = Box(OverlayView());
        overlay.Opacity = o.Opacity / 100.0;
        overlay.Show();
        overlay.UpdateLayout();
        var hwnd = new WindowInteropHelper(overlay).Handle;
        int style = GetWindowLong(hwnd, -20);
        SetWindowLong(hwnd, -20, o.Through && keysOk ? style | 0x80020 : style & ~0x20);
        var area = SystemParameters.WorkArea;
        overlay.Left = o.Position == "Custom" ? Math.Clamp(o.Left, SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 318) : o.Position.EndsWith("right") ? area.Right - 335 : area.Left + 16;
        overlay.Top = o.Position == "Custom" ? Math.Clamp(o.Top, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - overlay.ActualHeight) : o.Position.StartsWith("Top") ? area.Top + 16 : area.Bottom - overlay.ActualHeight - 16;
    }
}

