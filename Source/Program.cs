global using System;
global using System.IO;
global using System.Linq;
global using System.Collections.Generic;
global using System.Threading;
global using System.Threading.Tasks;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
global using System.Windows.Input;
global using System.Windows.Threading;
global using System.Runtime.InteropServices;
global using System.Text.Json;
namespace Helper;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--learn-fixtures")
            return DigitSamples.Run(args[1]);
        if (args.Length == 3 && args[0] == "--check-frames")
            return FrameChecks.Run(args[1], args[2]);
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        if (args.Length == 2 && args[0] == "--test")
        {
            try
            {
                Tests.Run(Path.GetFullPath(args[1]));
                return 0;
            }
            catch (Exception ex) { File.AppendAllText(args[1], ex.ToString()); return 1; }
        }
        try
        {
            return app.Run(new Shell());
        }
        catch (Exception ex) { MessageBox.Show(ex.ToString(), "BTD6 Helper"); return 1; }
    }
}



