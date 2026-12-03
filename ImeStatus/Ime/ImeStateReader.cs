using System.Runtime.InteropServices;

// Shared source: the extension compiles this file, and ImeProbe links to it.
namespace ImeStatus.Ime;

internal enum ImeOpenState
{
    Unknown,
    Off,
    On,
}

/// <summary>One reading of the IME state of the focused window.</summary>
/// <param name="State">Whether the IME is open. <see cref="ImeOpenState.Unknown"/> when it could not be read.</param>
/// <param name="ProcessId">Process of the foreground window, or 0 when there is none.</param>
/// <param name="FocusWindow">Window the IME was queried for.</param>
/// <param name="ConversionMode">IME conversion mode flags, for diagnostics only.</param>
/// <param name="Error">Why the state is unknown.</param>
/// <param name="ConversionModeError">Win32 error of a failed conversion mode query.</param>
internal readonly record struct ImeSnapshot(
    ImeOpenState State,
    uint ProcessId,
    nint FocusWindow,
    nint? ConversionMode,
    string? Error,
    int? ConversionModeError = null);

/// <summary>Reads the IME state of another process through its default IME window.</summary>
internal static partial class ImeStateReader
{
    private const uint WM_IME_CONTROL = 0x0283;
    private const nint IMC_GETCONVERSIONMODE = 0x0001;
    private const nint IMC_GETOPENSTATUS = 0x0005;
    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const uint TimeoutMilliseconds = 100;

    public static ImeSnapshot Read(bool includeConversionMode = false)
    {
        nint foreground = GetForegroundWindow();
        if (foreground == 0)
        {
            return new(ImeOpenState.Unknown, 0, 0, null, "no foreground window");
        }

        uint threadId = GetWindowThreadProcessId(foreground, out uint processId);

        // The focused child window can belong to a different IME context than the top-level window.
        var info = new GuiThreadInfo { Size = (uint)Marshal.SizeOf<GuiThreadInfo>() };
        nint focus = GetGUIThreadInfo(threadId, ref info) && info.Focus != 0 ? info.Focus : foreground;

        nint imeWindow = ImmGetDefaultIMEWnd(focus);
        if (imeWindow == 0)
        {
            return new(ImeOpenState.Unknown, processId, focus, null, "no IME window");
        }

        if (!TryQuery(imeWindow, IMC_GETOPENSTATUS, out nint openStatus, out int error))
        {
            return new(ImeOpenState.Unknown, processId, focus, null, $"SendMessageTimeout failed (error {error})");
        }

        ImeOpenState state = openStatus != 0 ? ImeOpenState.On : ImeOpenState.Off;
        if (!includeConversionMode)
        {
            return new(state, processId, focus, null, null);
        }

        bool hasMode = TryQuery(imeWindow, IMC_GETCONVERSIONMODE, out nint mode, out int modeError);
        return new(state, processId, focus, hasMode ? mode : null, null, hasMode ? null : modeError);
    }

    public static unsafe string GetWindowClassName(nint window)
    {
        const int Capacity = 256;
        char* buffer = stackalloc char[Capacity];
        int length = GetClassName(window, buffer, Capacity);
        return length > 0 ? new string(buffer, 0, length) : "-";
    }

    // SendMessageTimeout keeps the caller responsive when the target window is hung,
    // and its return value separates "the IME is off" (result 0) from "the query failed".
    private static bool TryQuery(nint imeWindow, nint command, out nint result, out int error)
    {
        bool succeeded = SendMessageTimeout(
            imeWindow, WM_IME_CONTROL, command, 0, SMTO_ABORTIFHUNG, TimeoutMilliseconds, out result) != 0;
        error = succeeded ? 0 : Marshal.GetLastPInvokeError();
        return succeeded;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        public uint Size;
        public uint Flags;
        public nint Active;
        public nint Focus;
        public nint Capture;
        public nint MenuOwner;
        public nint MoveSize;
        public nint Caret;
        public int CaretLeft;
        public int CaretTop;
        public int CaretRight;
        public int CaretBottom;
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint window, out uint processId);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetGUIThreadInfo(uint threadId, ref GuiThreadInfo info);

    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW")]
    private static unsafe partial int GetClassName(nint window, char* className, int maxCount);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW", SetLastError = true)]
    private static partial nint SendMessageTimeout(
        nint window, uint message, nint wParam, nint lParam, uint flags, uint timeout, out nint result);

    [LibraryImport("imm32.dll")]
    private static partial nint ImmGetDefaultIMEWnd(nint window);
}
