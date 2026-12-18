using System.Diagnostics;
using System.Windows.Interop;
namespace Helper;

interface IDesktop
{
    Point Pointer
    {
        get;
    }
    bool Safe
    {
        get;
    }
    void Move(Point point);
    void Tap(char key);
}
sealed class NativeDesktop(GameWindow window, Int32Rect original) : IDesktop
{
    [DllImport("user32")] static extern bool GetCursorPos(out GameWindow.XY p);
    [DllImport("user32")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern IntPtr WindowFromPoint(GameWindow.XY point);
    [DllImport("user32")] static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct INPUT
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public ushort Key;
        [FieldOffset(12)] public uint KeyFlags;
        [FieldOffset(20)] public uint MouseFlags;
    }
    public Point Pointer => GetCursorPos(out var p) ? new(p.X, p.Y) : throw new InvalidOperationException("Pointer unavailable.");
    public bool Safe => window.Focused && window.Area() == original && !new[] { 1, 2, 4, 16, 17, 18, 91, 92 }.Any(v => GetAsyncKeyState(v) < 0);
    public void Move(Point p)
    {
        if (!SetCursorPos((int)p.X, (int)p.Y))
            throw new InvalidOperationException("Mouse movement failed.");
    }
    public void Tap(char key)
    {
        if (!Safe)
            throw new InvalidOperationException("Input interrupted.");
        INPUT down, up;
        if (key == '\0')
        {
            if (!GetCursorPos(out var p) || WindowFromPoint(p) != window.Handle)
                throw new InvalidOperationException("Target obstructed.");
            down = new()
            {
                MouseFlags = 2
            };
            up = new()
            {
                MouseFlags = 4
            };
        }
        else
        {
            Files.Check(char.IsAsciiLetterOrDigit(key) && GetAsyncKeyState(key) >= 0, "Key unavailable.");
            down = new()
            {
                Type = 1,
                Key = key
            };
            up = new()
            {
                Type = 1,
                Key = key,
                KeyFlags = 2
            };
        }
        // Down and up enter the Windows queue in a single call. Release a partial send.
        uint n = SendInput(2, [down, up], 40);
        if (n != 2)
        {
            if (n == 1)
                SendInput(1, [up], 40);
            throw new InvalidOperationException("Windows rejected input.");
        }
    }
}
class InputCoordinator
{
    int busy;
    public bool Busy => Volatile.Read(ref busy) != 0;
    public async Task Run(IDesktop device, int speed, CancellationToken token, Func<Lease, Task> body)
    {
        if (Interlocked.CompareExchange(ref busy, 1, 0) != 0)
            throw new InvalidOperationException("Another input transaction is active.");
        try
        {
            var lease = new Lease(device, speed, token);
            lease.Check();
            await body(lease);
        }
        finally { Volatile.Write(ref busy, 0); }
    }
    public class Lease(IDesktop device, int speed, CancellationToken token)
    {
        Point expected = device.Pointer;
        public void Check()
        {
            token.ThrowIfCancellationRequested();
            if (!device.Safe)
                throw new InvalidOperationException("Lost focus, window changed or controls in use.");
            if ((expected - device.Pointer).Length > 1.5)
                throw new InvalidOperationException("Mouse takeover detected.");
        }
        public async Task Move(Point to)
        {
            Check();
            var from = expected;
            var delta = to - from;
            int steps = Math.Max(1, (int)Math.Ceiling(delta.Length * 100 / speed));
            Files.Check(steps < 2000, "Move exceeds time limit.");
            for (int i = 1; i <= steps; i++)
            {
                await Task.Delay(10, token).ConfigureAwait(false);
                Check();
                var p = from + delta * (i / (double)steps);
                token.ThrowIfCancellationRequested();
                expected = new(Math.Round(p.X), Math.Round(p.Y));
                device.Move(expected);
            }
            Check();
        }
        public void Tap(char key = '\0')
        {
            Check();
            device.Tap(key);
        }
    }
}
partial class Shell
{
    [DllImport("user32")] static extern bool RegisterHotKey(IntPtr window, int id, uint mods, uint key);
    [DllImport("user32")] static extern bool UnregisterHotKey(IntPtr window, int id);
    bool hooked;
    partial void SetupKeys()
    {
        if (test)
            return;
        var h = new WindowInteropHelper(this).Handle;
        if (!hooked)
        {
            HwndSource.FromHwnd(h).AddHook(KeyMessage);
            hooked = true;
        }
        UnregisterHotKey(h, 1);
        UnregisterHotKey(h, 2);
        UnregisterHotKey(h, 3);
        bool Register(int id, string value) => Enum.TryParse<Key>(value, out var k) && k >= Key.F1 && k <= Key.F11 && RegisterHotKey(h, id, 0x4000, (uint)KeyInterop.VirtualKeyFromKey(k));
        keysOk = Register(1, o.Stop) && Register(2, o.Recovery) && Register(3, o.Record);
        UnregisterHotKey(h, 3);
        if (!keysOk)
        {
            status.Text = "Shortcut conflict · Change keys in Settings";
            emergency.Text = "Live input unavailable";
        }
        else
            emergency.Text = "Emergency stop   " + o.Stop;
    }
    IntPtr KeyMessage(IntPtr hwnd, int msg, IntPtr id, IntPtr l, ref bool handled)
    {
        if (msg == 0x312)
        {
            handled = true;
            if (id == 1)
            {
                EndAll();
                status.Text = "Emergency stop  ·  All features off";
                Log("Emergency stop");
            }
            if (id == 2)
            {
                if (o.Through)
                {
                    o.Through = false;
                    o.Show = true;
                }
                else
                    o.Show = !o.Show;
                ShowOverlay();
                SaveOptions();
                if (page == 2)
                    Navigate(2);
            }
            if (id == 3)
                Record("Hotkey");
        }
        return 0;
    }
}
