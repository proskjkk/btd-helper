using Microsoft.Win32;
namespace Helper;

partial class Shell
{
    async void InspectScreenshot()
    {
        if (!Idle())
        {
            Warn("Stop active sessions before checking a screenshot.");
            return;
        }
        var dialog = new OpenFileDialog { Filter = "Game screenshot (*.png)|*.png" };
        if (dialog.ShowDialog(this) != true)
            return;
        status.Text = "Reading screenshot…";
        try
        {
            var result = await Task.Run(() => Board.Find(FrameChecks.Load(dialog.FileName)).Inspect());
            if (!Idle())
                return;
            ShowReport(result, "Screenshot");
        }
        catch (Exception ex) { Warn(ex.Message); }
    }

    void ShowReport(ScreenReport result, string sourceLabel)
    {
        status.Text = sourceLabel + "  ·  No input sent";
        var w = new Window { Owner = this, Title = "Screen reading  ·  " + sourceLabel, Background = B("Base"), Width = 735, Height = Math.Min(SystemParameters.WorkArea.Height, 675), MinWidth = 680, MinHeight = 505, WindowStartupLocation = WindowStartupLocation.CenterOwner, FontSize = 14 };
        w.SourceInitialized += (_, _) => Caption(w);
        w.Content = ReportView(result, w);
        w.ShowDialog();
    }

    internal Grid ReportView(ScreenReport r, Window window)
    {
        var grid = GridOf(null, [0, 1, -1, 1, 0]).Space(17, 13, 17, 13);
        System.Windows.Documents.TextElement.SetFontSize(grid, 14);
        grid.Background = B("Base");
        string Price(int? n) => n == null ? "Unclear" : "$" + n.Value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        Row(Icon("\uE73E", "Gold"), T("Screen reading", double.NaN, true).Space(9),
            T("Read only  ·  No game input", double.NaN, false, "Muted").Space(24)).Space(0, 0, 0, 12).At(grid);
        Line().At(grid, 0, 1);
        var body = GridOf([166, 15, -1], null).Space(0, 13, 0, 13).At(grid, 0, 2);
        var b = r.Board;
        var image = b.Frame.Bitmap();
        var strip = new CroppedBitmap(image, b.Frame.Rect(b.Region(1555, 221, 245, 702)));
        var preview = new Image { Source = strip, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top };
        Box(preview).At(body);
        var panel = Stack();
        Scroll(panel).At(body, 2);
        panel.Children.Add(Field("Money", T(Price(r.Cash), double.NaN, true)));
        panel.Children.Add(Field("Round", T(r.Round.ToString(), double.NaN, true)));
        panel.Children.Add(Field("Upgrade panel", T(r.Panel)));
        foreach (var item in r.Details)
            panel.Children.Add(Field(item.Label, T(Price(item.Amount))));
        panel.Children.Add(Line().Space(0, 9, 0, 11));
        panel.Children.Add(T("Visible shop prices", double.NaN, true));
        panel.Children.Add(Hint("Rows run from top to bottom. Check the item against the shop image."));
        var table = Table(("Row", "Row", 65), ("Left", "Left", -1), ("Right", "Right", -1));
        table.ItemsSource = r.Prices.Select((p, i) => new { Row = i + 1, Left = Price(p.Left), Right = Price(p.Right) }).ToArray();
        table.RowHeight = 29;
        table.ColumnHeaderHeight = 28;
        table.IsHitTestVisible = false;
        panel.Children.Add(table);
        if (r.Prices.Count == 0)
            panel.Children.Add(Hint("No shop prices recognized."));
        var choices = new Dictionary<string, int>();
        foreach (var item in r.Details.Take(3))
        if (item.Amount is int value)
            choices[item.Label + "   " + Price(value)] = value;
        for (int i = 0; i < r.Prices.Count; i++)
        {
            var p = r.Prices[i];
            string label = "Shop row " + (i + 1);
            if (p.Left is int l)
                choices[label + " left   " + Price(l)] = l;
            if (p.Right is int right)
                choices[label + " right   " + Price(right)] = right;
        }
        Line().At(grid, 0, 3);
        var actions = Stack().Space(0, 10).At(grid, 0, 4);
        if (Current?.Buy == true && choices.Count > 0)
        {
            var selectedStep = Current;
            var list = Pick(choices.Keys, null, 215);
            var use = Btn("Set preview price", () =>
            {
                if (list.SelectedItem is not string key || Current != selectedStep || !Idle())
                    return;
                selectedStep.Price = choices[key];
                dirty = true;
                status.Text = "Unsaved preview price  ·  " + selectedStep.Target + "  " + Price(selectedStep.Price);
                if (page == 0)
                    Navigate(0);
                window.Close();
            });
            use.IsEnabled = false;
            list.SelectionChanged += (_, _) => use.IsEnabled = list.SelectedItem != null;
            actions.Children.Add(Row(T("Editor  ·  " + selectedStep.Target, 204), list.Space(0, 0, 9), use).Space(0, 0, 0, 9));
        }
        var mapButton = Btn("Use play area as map", () =>
        {
            if (!Idle())
                return;
            if (!Yes("Replace the current strategy’s map image with the play area only? The map name and placement markers will stay unchanged."))
                return;
            plan.Image = Files.Png(new CroppedBitmap(image, b.Frame.Rect(b.Map)));
            dirty = true;
            status.Text = "Map updated  ·  Save in Editor";
            if (page == 0)
                Navigate(0);
            window.Close();
        }, "\uEB9F");
        mapButton.IsEnabled = r.Panel == "Closed";
        var close = Btn("Close", () => window.Close(), "", true);
        close.MinWidth = 85;
        close.IsCancel = true;
        var bottom = GridOf([0, -1, 0]);
        mapButton.At(bottom);
        close.At(bottom, 2);
        T(r.Panel == "Closed" ? "Map selection stays manual." : "Close the upgrade panel to use the map.", double.NaN, false, "Muted").Space(6).At(bottom, 1);
        actions.Children.Add(bottom);
        return grid;
    }
}


