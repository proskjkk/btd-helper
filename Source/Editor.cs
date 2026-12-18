using System.Windows.Shapes;
namespace Helper;

partial class Shell
{
    DataGrid editTable; Grid map, properties;
    BitmapSource mapBitmap; string currentImage;
    double zoom = 1, cx = .5, cy = .5;
    Step Current => plan.Actions.ElementAtOrDefault(selected);
    partial void BindEditor(Grid canvas, DataGrid table, Grid details)
    {
        editTable = table;
        map = canvas;
        properties = details;
        map.ClipToBounds = true;
        map.Background = B("Field");
        if (plan.Image != currentImage)
        {
            currentImage = plan.Image;
            mapBitmap = plan.Image == "" ? null : Files.Image(plan.Image);
            zoom = 1;
        }
        map.SizeChanged += (_, _) => DrawMap();
        table.SelectionChanged += (_, _) => { if (table.SelectedIndex < 0) return; selected = table.SelectedIndex; ShowDetails(); DrawMap(); };
        table.MouseDoubleClick += (_, _) => Mutate(1);
        table.PreviewKeyDown += (_, e) => { if (e.Key == Key.Delete) { Mutate(3); e.Handled = true; } if (e.Key == Key.Insert) { Mutate(0); e.Handled = true; } };
        RefreshEditor();
        ShowDetails();
        DrawMap();
    }
    bool refreshing;
    void RefreshEditor()
    {
        if (refreshing)
            return;
        refreshing = true;
        selected = Math.Clamp(selected, 0, Math.Max(0, plan.Actions.Count - 1));
        editTable.ItemsSource = plan.Actions.Select((a, i) => new { N = i + 1, a.Label, Target = a.Target + (a.Kind == Kinds[1] ? " · " + a.Item : ""), a.Condition }).ToArray();
        editTable.SelectedIndex = plan.Actions.Count == 0 ? -1 : selected;
        if (editTable.SelectedItem != null)
            editTable.ScrollIntoView(editTable.SelectedItem);
        refreshing = false;
    }
    void Change(bool details = false)
    {
        dirty = true;
        status.Text = "Unsaved changes  ·  " + source;
        RefreshEditor();
        DrawMap();
        if (details)
            ShowDetails();
    }
    partial void Mutate(int cmd)
    {
        var list = plan.Actions;
        var a = Current;
        if (cmd != 0 && a == null)
            return;
        switch (cmd)
        {
            case 0:
            case 2:
                {
                    var b = cmd == 0 ? new Step { Group = a?.Group ?? 1 } : Copy(a);
                    b.Id = Guid.NewGuid().ToString("N");
                    if (b.Place)
                    {
                        int n = 1;
                        while (list.Any(x => x.Place && x.Target == b.Target))
                            b.Target = b.Item + " " + (++n);
                        if (cmd == 2)
                        {
                            b.X = Math.Min(.98, b.X + .05);
                            b.Y = Math.Min(.98, b.Y + .05);
                        }
                    }
                    selected = list.Count == 0 ? 0 : selected + 1;
                    list.Insert(selected, b);
                    break;
                }
            case 1:
                Advanced(a);
                return;
            case 3:
                if (list.Any(x => x.After == a.Id || a.Place && x != a && x.Target == a.Target))
                {
                    Warn("Remove or relink dependent actions first.");
                    return;
                }
                list.RemoveAt(selected);
                break;
            default:
                int n2 = selected + (cmd == 4 ? -1 : 1);
                if (n2 < 0 || n2 >= list.Count)
                    return;
                (list[n2], list[selected]) = (a, list[n2]);
                selected = n2;
                break;
        }
        Change(true);
    }
    string[] Items(Step a) => Array.IndexOf(Kinds, a.Kind) switch
    {
        0 => ["Dart", "Ninja", "Alchemist", "Boomerang", "Sniper", "Banana Farm", "Wizard", "Monkey Village"],
        1 => ["Top", "Middle", "Bottom"],
        2 => ["Sell"],
        3 => ["First", "Last", "Close", "Strong"],
        4 => ["Ability 1", "Ability 2"],
        5 => ["Quincy", "Gwendolin", "Obyn"],
        _ => ["Fast", "Normal"]
    };
    void Advanced(Step a)
    {
        var b = Copy(a);
        var w = new Window { Owner = this, Title = "Action " + (selected + 1) + "  ·  " + a.Label, Width = 474, SizeToContent = SizeToContent.Height, Background = B("Base"), FontSize = 14, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var ok = Btn("Apply", () => w.DialogResult = true, "", true);
        ok.IsDefault = true;
        var previous = plan.Actions.Take(selected).ToArray();
        var panel = Stack(Field("Monkey ID or target", Edit(b.Target, double.NaN, v => b.Target = v)),
            Field("Item or command", Pick(Items(b), b.Item, double.NaN, v => b.Item = v, true)),
            Field("Input override", Pick(Methods.Take(2), b.Method, double.NaN, v => b.Method = v)),
            Field("Priority", Number(b.Priority, 110, v => b.Priority = v)), Field("Mixed group", Number(b.Group, 110, v => b.Group = v, 1)),
            Field("After action", Pick(new[] { "None" }.Concat(previous.Select((x, i) => (i + 1) + "  " + x.Label + " " + x.Target)), a.After == "" ? "None" : previous.Select((x, i) => (i + 1) + "  " + x.Label + " " + x.Target).ElementAtOrDefault(Array.FindIndex(previous, x => x.Id == a.After)), double.NaN, v => b.After = v == "None" ? "" : previous[int.Parse(v.Split(' ')[0]) - 1].Id)),
            Hint("Higher priority runs first within an eligible group. Use one row for each upgrade tier."),
            Hint(a.Note), Check("Needs manual review", b.Review, v => b.Review = v), Row(ok, Btn("Cancel", () => w.DialogResult = false)).Space(0, 14));
        w.Content = panel.Space(17, 13, 17, 17);
        if (w.ShowDialog() != true)
            return;
        RenameLinks(a, b.Target);
        plan.Actions[selected] = b;
        Change(true);
    }
    void RenameLinks(Step a, string target)
    {
        if (a.Place)
            foreach (var b in plan.Actions.Where(x => !x.Place && x.Target == a.Target))
                b.Target = target;
    }
    void ShowDetails()
    {
        if (refreshing)
            return;
        properties.Children.Clear();
        var a = Current;
        if (a == null)
        {
            Btn("Add first action", () => Mutate(0), "\uE710", true).Space(18).At(properties).HorizontalAlignment = HorizontalAlignment.Left;
            return;
        }
        var g = GridOf([-42, 1, -34, 1, -24]).At(properties);
        Line(true).At(g, 1);
        Line(true).At(g, 3);
        var left = Stack(T("Action details  (#" + (selected + 1) + ")", double.NaN, true).Space(0, 0, 0, 6)).Space(14, 11, 14, 6).At(g);
        var center = Stack(T("Condition", double.NaN, true).Space(0, 0, 0, 6)).Space(18, 11, 16, 6).At(g, 2);
        var right = Stack(T(a.Buy ? "Preview price" : "Execution", double.NaN, true).Space(0, 0, 0, 10)).Space(16, 11, 12, 6).At(g, 4);
        left.Children.Add(Field("Action", Pick(Kinds, a.Kind, double.NaN, v =>
        {
            a.Kind = v;
            a.Item = Items(a)[0];
            a.Price = 0;
            if (!a.Place)
                a.Target = plan.Actions.Take(selected).LastOrDefault(x => x.Place)?.Target ?? a.Item;
            Change(true);
        }), 80));
        var targets = plan.Actions.Where(x => x.Place).Select(x => x.Target).Distinct().ToArray();
        left.Children.Add(Field("Target", Pick(targets, a.Target, double.NaN, v => { if (v != a.Target) { RenameLinks(a, v); a.Target = v; Change(); } }, true), 80));
        if (a.Place)
        {
            var w = mapBitmap?.PixelWidth ?? 1024;
            var h = mapBitmap?.PixelHeight ?? 768;
            left.Children.Add(Field("Position", Row(T("X", 20), Number((int)Math.Round(a.X * w), 63, n => { a.X = (double)n / w; Change(); }, 0, w), T("Y", 20).Space(10), Number((int)Math.Round(a.Y * h), 63, n => { a.Y = (double)n / h; Change(); }, 0, h),
                mapBitmap == null ? null : Tool("\uE81D", "Center map on placement", () => { cx = a.X; cy = a.Y; zoom = 1.5; DrawMap(); }).Space(9)), 80));
        }
        else
            left.Children.Add(Field("Command", Pick(Items(a), a.Item, double.NaN, v => { a.Item = v; Change(); }, true), 80));
        void Gate(string label, int n, Action<int> set, int max = 99999999)
        {
            var field = Number(n, double.NaN, v => { set(v); Change(); }, 0, max);
            field.IsEnabled = n > 0;
            var line = GridOf([-54, -46]).Space(0, 5, 0, 5);
            Check(label, n > 0, b => { field.IsEnabled = b; field.Text = (b ? 1 : 0).ToString(); }).At(line);
            field.At(line, 1);
            center.Children.Add(line);
            if (max == 0)
                line.IsEnabled = false;
        }
        Gate("Money ≥", a.Money, n => a.Money = n);
        Gate("Round ≥", a.Round, n => a.Round = n);
        Gate("After action", Math.Max(0, plan.Actions.FindIndex(x => x.Id == a.After) + 1), n => a.After = n > 0 ? plan.Actions[n - 1].Id : "", selected);
        if (a.Buy)
        {
            var price = Number(a.Price, 84, n => { a.Price = n; Change(); });
            price.Help("Preview price only. Live purchases require a screen reading.");
            right.Children.Add(Row(price, Tool("\uE72C", "Read calibrated price", () => ReadPrice(a)).Space(9)));
        }
        if (a.Place)
            right.Children.Add(Pick(Items(a), a.Item, double.NaN, v => { a.Item = v; Change(); }, true).Help("Monkey or hero type").Space(0, 10));
        right.Children.Add(Btn(a.Review ? "Review action" : "More options", () => Advanced(a), "\uE70F", a.Review).Space(0, 10));
    }
    partial void ReadPrice(Step step);
    void DrawMap()
    {
        if (map == null || map.ActualWidth < 1 || map.ActualHeight < 1)
            return;
        map.Children.Clear();
        double w = map.ActualWidth, h = map.ActualHeight;
        if (mapBitmap == null)
        {
            var open = Btn("Open map screenshot", MapImage, "\uEB9F");
            open.HorizontalAlignment = HorizontalAlignment.Center;
            var hint = Hint("Choose a PNG of the playable area.");
            hint.TextAlignment = TextAlignment.Center;
            var prompt = Stack(open, hint.Space(0, 9, 0, 0)).At(map);
            prompt.HorizontalAlignment = HorizontalAlignment.Center;
            prompt.VerticalAlignment = VerticalAlignment.Center;
            return;
        }
        double aspect = mapBitmap.Width / mapBitmap.Height;
        double mw = Math.Min(w, h * aspect) * zoom, mh = mw / aspect;
        double Offset(double a, double b, double center) => b < a ? (a - b) / 2 : Math.Clamp(a / 2 - center * b, a - b, 0);
        var c = new Canvas { Width = mw, Height = mh, Background = new ImageBrush(mapBitmap) };
        var host = new Canvas { ClipToBounds = true }.At(map);
        host.Children.Add(c);
        Canvas.SetLeft(c, Offset(w, mw, cx));
        Canvas.SetTop(c, Offset(h, mh, cy));
        int index = 0;
        foreach (var a in plan.Actions.Where(x => x.Place))
        {
            var label = T((++index).ToString(), double.NaN, true);
            label.Foreground = Brushes.White;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.FontSize = 17;
            var marker = new Border { Background = ColorOf("#E01C1D20"), BorderBrush = B("Gold"), BorderThickness = new(a == Current ? 4 : 2), Width = 35, Height = 35, CornerRadius = new(20), Child = label, Cursor = Cursors.Hand, ToolTip = a.Target };
            Canvas.SetLeft(marker, mw * a.X - 17);
            Canvas.SetTop(marker, mh * a.Y - 17);
            c.Children.Add(marker);
            marker.MouseLeftButtonDown += (_, e) => { e.Handled = true; editTable.SelectedIndex = plan.Actions.IndexOf(a); };
        }
        c.MouseLeftButtonDown += (_, e) => { var p = e.GetPosition(c); if (Current?.Place == true) { Current.X = Math.Clamp(p.X / mw, 0, 1); Current.Y = Math.Clamp(p.Y / mh, 0, 1); Change(true); } else { cx = p.X / mw; cy = p.Y / mh; DrawMap(); } };
        void Scale(double scale)
        {
            zoom = Math.Clamp(scale, 1, 4);
            DrawMap();
        }
        c.MouseWheel += (_, e) => { var p = e.GetPosition(c); cx = p.X / mw; cy = p.Y / mh; Scale(zoom + Math.Sign(e.Delta) * .25); };
        var toolbar = Row(Tool("\uE740", "Fit map", () => Scale(1)), Btn((zoom * 100) + "%", () => Scale(1)), Tool("\uE738", "Zoom out", () => Scale(zoom - .25)).Space(), Tool("\uE710", "Zoom in", () => Scale(zoom + .25)).Space()).Space(9, 0, 0, 8).At(map);
        toolbar.VerticalAlignment = VerticalAlignment.Bottom;
        toolbar.HorizontalAlignment = HorizontalAlignment.Left;
    }
}

