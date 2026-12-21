using System.Runtime.InteropServices;
using System.Windows.Threading;
namespace WindowBookConsole;
public sealed class XboxController : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Gamepad { public ushort Buttons; public byte LeftTrigger, RightTrigger; public short LeftX, LeftY, RightX, RightY; }
    [StructLayout(LayoutKind.Sequential)]
    private struct State { public uint Packet; public Gamepad Pad; }
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    private static extern uint GetState(uint index, out State state);

    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(85) };
    private readonly Action<string> callback;
    private ushort previous;
    private DateTime lastAxis = DateTime.MinValue;
    private const ushort Up=0x0001, Down=0x0002, Left=0x0004, Right=0x0008, A=0x1000, B=0x2000, X=0x4000, Y=0x8000;

    public XboxController(Action<string> onInput)
    {
        callback = onInput;
        timer.Tick += (_, _) => Poll();
        timer.Start();
    }
    private void Poll()
    {
        if (GetState(0, out var state) != 0) return;
        ushort b = state.Pad.Buttons;
        foreach (var item in new (ushort mask, string name)[] { (A,"A"),(B,"B"),(X,"X"),(Y,"Y"),(Up,"UP"),(Down,"DOWN"),(Left,"LEFT"),(Right,"RIGHT") })
            if ((b & item.mask) != 0 && (previous & item.mask) == 0) callback(item.name);
        var now = DateTime.UtcNow;
        if (now - lastAxis > TimeSpan.FromMilliseconds(190))
        {
            if (state.Pad.LeftY > 16000) { callback("UP"); lastAxis=now; }
            else if (state.Pad.LeftY < -16000) { callback("DOWN"); lastAxis=now; }
            else if (state.Pad.LeftX < -16000) { callback("LEFT"); lastAxis=now; }
            else if (state.Pad.LeftX > 16000) { callback("RIGHT"); lastAxis=now; }
        }
        previous = b;
    }
    public void Dispose() => timer.Stop();
}
