using System.Diagnostics;
namespace Helper;

interface IGameSurface
{
    Int32Rect Area();
    Frame Capture();
    IDesktop Device(Int32Rect bounds);
}
record GameWindow(IntPtr Handle, string Title, int Pid) : IGameSurface
{
    public IDesktop Device(Int32Rect bounds) => new NativeDesktop(this, bounds);
    public static List<GameWindow> Find()
    {
        var result = new List<GameWindow>();
        foreach (var p in Process.GetProcessesByName("BloonsTD6"))
            using (p)
            {
                if (p.MainWindowHandle != 0)
                    result.Add(new(p.MainWindowHandle, p.MainWindowTitle, p.Id));
            }
        return result;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct XY
    {
        public int X, Y;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds
    {
        public int Left, Top, Right, Bottom;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct DIB
    {
        public int Size, W, H; public short Planes, Bits; public int Compression, Bytes, X, Y, Used, Important;
    }
    [DllImport("user32")] static extern bool GetClientRect(IntPtr h, out Bounds b);
    [DllImport("user32")] static extern bool ClientToScreen(IntPtr h, ref XY point);
    [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out int id);
    [DllImport("user32")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32")] static extern IntPtr CreateDIBSection(IntPtr dc, ref DIB info, uint usage, out IntPtr ptr, IntPtr section, uint offset);
    [DllImport("gdi32")] static extern bool BitBlt(IntPtr dest, int dx, int dy, int w, int h, IntPtr src, int x, int y, uint op);
    [DllImport("user32")] static extern uint GetDpiForWindow(IntPtr hwnd);
    public uint Dpi=>GetDpiForWindow(Handle);
    public bool Fits(Calibration profile) => GetWindowThreadProcessId(Handle,out int id)!=0 && id==Pid &&
        !IsIconic(Handle) && GetClientRect(Handle,out var rect) && Dpi>0 &&
        AutoProfile.Compatible(profile.Display,rect.Right,rect.Bottom,Dpi);
    public bool Focused => GetForegroundWindow() == Handle && GetWindowThreadProcessId(Handle, out int id) != 0 && id == Pid && !IsIconic(Handle);
    public Int32Rect Area()
    {
        if (!Focused || !GetClientRect(Handle, out var b))
            throw new InvalidOperationException("Game focus lost.");
        var p = new XY();
        if (!ClientToScreen(Handle, ref p) || b.Right <= 0 || b.Bottom <= 0 || (long)b.Right * b.Bottom > 18000000)
            throw new InvalidOperationException("Invalid game window.");
        return new(p.X, p.Y, b.Right, b.Bottom);
    }
    public Frame Capture()
    {
        var r = Area();
        int w = r.Width, h = r.Height;
        var screen = GetDC(0);
        var dc = CreateCompatibleDC(screen);
        var info = new DIB { Size = 40, W = w, H = -h, Planes = 1, Bits = 32 };
        var bmp = CreateDIBSection(screen, ref info, 0, out var ptr, 0, 0);
        var old = SelectObject(dc, bmp);
        try
        {
            if (ptr == 0 || !BitBlt(dc, 0, 0, w, h, screen, r.X, r.Y, 0x00CC0020) || Area() != r)
                throw new InvalidOperationException("Screen capture failed or game moved.");
            var bytes = GC.AllocateUninitializedArray<byte>(w * h * 4);
            Marshal.Copy(ptr, bytes, 0, bytes.Length);
            if(Area()!=r)throw new InvalidOperationException("Window changed during capture.");
            return new(w, h, bytes);
        }
        finally { SelectObject(dc, old); DeleteObject(bmp); DeleteDC(dc); ReleaseDC(0, screen); }
    }
}


