using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Microsoft.Win32;
namespace Helper;

static partial class Ui
{
    public static SolidColorBrush ColorOf(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    public static Brush B(string k) => (Brush)Application.Current.Resources[k];
    public static void Palette(ResourceDictionary res, Options o, string theme)
    {
        var light = theme == "Light" || theme == "System" && Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1)) == 1;
        string[] names = ["Base", "Field", "Control", "Line", "Edge", "Ink", "Muted", "Hover", "Alternate"];
        string[] colors = light ? ["#f6f6f7", "#ffffff", "#fcfcfc", "#dedee0", "#bcbec2", "#202124", "#525860", "#e1e2e4", "#f0f0f1"] :
            ["#242527", "#1e1f21", "#2e2f32", "#393a3d", "#515256", "#f1f1f2", "#b3b5ba", "#404145", "#28292c"];
        for (int i = 0; i < names.Length; i++)
            res[names[i]] = ColorOf(colors[i]);
        var (gold, select) = o.Accent switch
        {
            "Blue" => light ? ("#0063a7", "#cce5ff") : ("#74bfff", "#284762"),
            "Sage" => light ? ("#276649", "#cce8dc") : ("#81c9a2", "#314e42"),
            "Rose" => light ? ("#983650", "#fbdce5") : ("#ed99ac", "#623944"),
            _ => light ? ("#986410", "#f3e2ba") : ("#e7bb52", "#5b4d2c")
        };
        res["Gold"] = ColorOf(gold);
        res["Select"] = ColorOf(select);
        res["Height"] = o.Density == "Compact" ? 30d : 36d;
        res["Row"] = o.Density == "Compact" ? 34d : 41d;
    }
    public static T Ref<T>(this T e, DependencyProperty prop, string key) where T : FrameworkElement
    {
        e.SetResourceReference(prop, key);
        return e;
    }
    public static T Space<T>(this T e, double x = 0, double y = 0, double r = 0, double b = 0) where T : FrameworkElement
    {
        e.Margin = new(x, y, r, b);
        return e;
    }
    public static T At<T>(this T e, Grid parent, int col = 0, int row = 0) where T : FrameworkElement
    {
        Grid.SetColumn(e, col);
        Grid.SetRow(e, row);
        parent.Children.Add(e);
        return e;
    }
    public static T Help<T>(this T e, string hint) where T : FrameworkElement
    {
        e.ToolTip = hint;
        AutomationProperties.SetName(e, hint);
        return e;
    }
    // Negative dimensions specify proportional widths or heights, zero is auto.
    public static Grid GridOf(double[] cols = null, double[] rows = null)
    {
        var g = new Grid();
        GridLength Size(double n) => n < 0 ? new(-n, GridUnitType.Star) : n == 0 ? GridLength.Auto : new(n);
        foreach (double n in cols ?? [])
            g.ColumnDefinitions.Add(new()
            {
                Width = Size(n)
            });
        foreach (double n in rows ?? [])
            g.RowDefinitions.Add(new()
            {
                Height = Size(n)
            });
        return g;
    }
    public static GridSplitter Split(Grid g, int i, bool vertical = true)
    {
        var s = new GridSplitter
        {
            ResizeDirection = vertical ? GridResizeDirection.Columns : GridResizeDirection.Rows,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Background = Brushes.Transparent,
            ShowsPreview = true,
            Focusable = true
        };
        return s.At(g, vertical ? i : 0, vertical ? 0 : i);
    }
    public static StackPanel Stack(params UIElement[] els)
    {
        var s = new StackPanel();
        foreach (var e in els)
            if (e != null)
                s.Children.Add(e);
        return s;
    }
    public static StackPanel Row(params UIElement[] els)
    {
        var s = Stack(els);
        s.Orientation = Orientation.Horizontal;
        return s;
    }
    public static TextBlock T(string value, double width = double.NaN, bool bold = false, string color = "Ink") => new TextBlock
    {
        Text = value,
        Width = width,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
    }.Ref(TextBlock.ForegroundProperty, color);
    public static TextBlock Icon(string glyph, string color = "Ink")
    {
        var t = T(glyph, double.NaN, false, color);
        t.FontFamily = new("Segoe Fluent Icons, Segoe MDL2 Assets");
        t.FontSize = 16;
        return t;
    }
    public static TextBlock Hint(string value)
    {
        var t = T(value, double.NaN, false, "Muted");
        t.TextWrapping = TextWrapping.Wrap;
        return t.Space(0, 4, 0, 8);
    }
    public static Button Btn(string text, Action action, string glyph = "", bool primary = false)
    {
        var btn = new Button { Content = glyph == "" ? T(text) : Row(Icon(glyph), text == "" ? null : T(text).Space(8)), VerticalAlignment = VerticalAlignment.Center };
        if (primary)
            btn.Ref(Control.BackgroundProperty, "Select").Ref(Control.BorderBrushProperty, "Gold");
        if (text != "")
            AutomationProperties.SetName(btn, text);
        btn.Click += (_, _) => action();
        return btn;
    }
    public static Button Tool(string glyph, string hint, Action run)
    {
        var b = Btn("", run, glyph).Help(hint);
        b.Width = 35;
        b.Padding = new(3);
        return b;
    }
    public static TextBox Edit(string value, double w = double.NaN, Action<string> changed = null)
    {
        var t = new TextBox { Text = value, Width = w, VerticalAlignment = VerticalAlignment.Center, MaxLength = 100 };
        if (changed != null)
            t.TextChanged += (_, _) => changed(t.Text);
        return t;
    }
    public static TextBox Number(int n, double w, Action<int> changed, int min = 0, int max = 99999999)
    {
        var t = Edit(n.ToString(), w);
        int last = n;
        t.TextChanged += (_, _) => { if (int.TryParse(t.Text, out var v) && v >= min && v <= max) { last = v; changed(v); t.ClearValue(Control.BorderBrushProperty); } else t.BorderBrush = Brushes.IndianRed; };
        t.LostFocus += (_, _) => t.Text = last.ToString();
        return t;
    }
    public static ComboBox Pick(IEnumerable<string> choices, string value, double w, Action<string> changed = null, bool editable = false)
    {
        var p = new ComboBox { ItemsSource = choices.ToArray(), Width = w, IsEditable = editable, VerticalAlignment = VerticalAlignment.Center, SelectedItem = value, Text = value };
        if (editable)
        {
            string last = value;
            p.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => { if (p.Text != last) { last = p.Text; changed?.Invoke(last); } }));
        }
        else
            p.SelectionChanged += (_, _) => { if (p.SelectedItem is string s) changed?.Invoke(s); };
        return p;
    }
    public static CheckBox Check(string label, bool on, Action<bool> set)
    {
        var c = new CheckBox { Content = label, IsChecked = on, VerticalAlignment = VerticalAlignment.Center };
        c.Click += (_, _) => set(c.IsChecked == true);
        return c;
    }
    public static Border Box(UIElement child, int pad = 0) => new Border { BorderThickness = new(1), CornerRadius = new(3), Child = child, Padding = new(pad) }.Ref(Border.BorderBrushProperty, "Edge");
    public static Border Line(bool vertical = false) => new Border { Width = vertical ? 1 : double.NaN, Height = vertical ? double.NaN : 1 }.Ref(Border.BackgroundProperty, "Edge");
    public static Grid Field(string label, FrameworkElement input, double width = 165)
    {
        var g = GridOf([width, -1]);
        T(label).At(g);
        input.At(g, 1);
        AutomationProperties.SetName(input, label);
        return g.Space(0, 5, 0, 5);
    }
    public static ScrollViewer Scroll(UIElement e) => new() { Content = e, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    public static DataGrid Table(params (string, string, double)[] cols)
    {
        var t = new DataGrid { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, AutoGenerateColumns = false, CanUserReorderColumns = false, CanUserSortColumns = false, IsReadOnly = true, CanUserAddRows = false, CanUserDeleteRows = false, SelectionMode = DataGridSelectionMode.Single, SelectionUnit = DataGridSelectionUnit.FullRow };
        foreach (var (header, key, size) in cols)
            t.Columns.Add(new DataGridTextColumn { Header = header, Binding = new Binding(key), Width = new(Math.Abs(size), size < 0 ? DataGridLengthUnitType.Star : DataGridLengthUnitType.Pixel) });
        return t;
    }
    public static string Ask(Window owner, string title, string initial)
    {
        var t = Edit(initial);
        var w = new Window { Title = title, Owner = owner, Background = B("Base"), Width = 400, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, FontSize = 14 };
        var ok = Btn("OK", () => w.DialogResult = true, "", true);
        ok.IsDefault = true;
        var cancel = Btn("Cancel", () => w.DialogResult = false);
        cancel.IsCancel = true;
        w.Content = Stack(t, Row(ok, cancel).Space(0, 16)).Space(16, 16, 16, 16);
        w.Loaded += (_, _) => { t.Focus(); t.SelectAll(); };
        return w.ShowDialog() == true ? t.Text.Trim() : null;
    }
    public static void Set(TextBlock t, string s)
    {
        if (t != null && t.Text != s)
            t.Text = s;
    }
}



