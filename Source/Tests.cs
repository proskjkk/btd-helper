namespace Helper;

static partial class Tests
{
    public static string folder, file;
    public static void Assert(bool ok, string label)
    {
        if (!ok)
            throw new Exception("FAIL " + label);
        File.AppendAllText(file, "PASS " + label + Environment.NewLine);
    }
    public static void Run(string path)
    {
        file = path;
        folder = Path.GetDirectoryName(path);
        File.WriteAllText(file, "BTD6 Helper · " + RuntimeInformation.FrameworkDescription + "\n");
        var w = new Shell(true);
        w.CheckPages();
        StrategyTests();
        VisionTests();
        ExecutionTests();
        ReliabilityChecks();
        ProfileTests();
        RecordingTests();
        StartupChecks();
        File.AppendAllText(file, "ALL PASSED\n");
    }
    static partial void StrategyTests(); static partial void VisionTests(); static partial void ExecutionTests(); static partial void RecordingTests();
    public static void Render(FrameworkElement element, int width, int height, string name)
    {
        element.Measure(new Size(width, height));
        element.Arrange(new Rect(0, 0, width, height));
        element.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        element.UpdateLayout();
        var bmp = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(element);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using var stream = File.Create(Path.Combine(folder, name + ".png"));
        png.Save(stream);
        Assert(stream.Length > 3000, "Rendered " + name + " " + width + "x" + height);
    }
}
partial class Shell
{
    public void CheckPages()
    {
        Content = null;
        for (int i = 0; i < 5; i++)
        {
            Navigate(i);
            Tests.Render(root, 1014, 751, Tabs[i]);
            Tests.Render(root, 854, 586, Tabs[i] + "Small");
            if (i == 0)
            {
                bool EmptyPane() => map.Children.Count == 1 && map.Children[0] is StackPanel panel &&
                    panel.Children[0] is Button;
                Tests.Assert(EmptyPane(), "No image shows only the screenshot picker and hint");
                var original = plan.Image;
                plan.Image = Files.Png(new WriteableBitmap(320, 200, 96, 96, PixelFormats.Bgra32, null));
                Navigate(0);
                Tests.Render(root, 1014, 751, "WithImage");
                Tests.Assert(map.Children[0] is Canvas host && host.Children[0] is Canvas area &&
                    area.Background is ImageBrush && area.Children.Count == plan.Actions.Count(a => a.Place),
                    "Loaded screenshot supports placement markers");
                plan.Image = original;
                Navigate(0);
                Tests.Render(root, 1014, 751, "WithoutImage");
                Tests.Assert(EmptyPane(), "Switching back leaves no previous screenshot, zoom bar or markers");
            }
        }
        for (int j = 1; j < 3; j++)
        {
            category = j;
            Navigate(4);
            Tests.Render(root, 1014, 751, "Settings" + j);
            if(j==1) Tests.Render(root,854,586,"GameSmall");
        }
        foreach (var size in new[] { "Minimal", "Compact" })
        {
            o.Size = size;
            var v = OverlayView();
            System.Windows.Documents.TextElement.SetFontSize(v, 14);
            v.Measure(new Size(316, double.PositiveInfinity));
            Tests.Render(v, 316, (int)Math.Ceiling(v.DesiredSize.Height), size);
        }
        o.Theme = "Light";
        o.Density = "Comfortable";
        ApplyTheme();
        root.Background = B("Base");
        Navigate(0);
        Tests.Render(root, 1014, 751, "Light");
    }
}
