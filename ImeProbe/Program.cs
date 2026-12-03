using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using ImeStatus.Ime;

const int PollingIntervalMilliseconds = 100;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("IME の状態を表示します。変化したときだけ1行出ます。Ctrl+C で終了します。");
Console.WriteLine("時刻          表示  プロセス / フォーカス中のウィンドウクラス / 変換モード（取得失敗時は理由）");

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

string? previous = null;
using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollingIntervalMilliseconds));
try
{
    do
    {
        string line = Describe(ImeStateReader.Read(includeConversionMode: true));
        if (line != previous)
        {
            previous = line;
            string time = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
            Console.WriteLine($"{time}  {line}");
        }
    }
    while (await timer.WaitForNextTickAsync(stop.Token));
}
catch (OperationCanceledException)
{
}

static string Describe(ImeSnapshot snapshot)
{
    string label = snapshot.State switch
    {
        ImeOpenState.On => "あ",
        ImeOpenState.Off => "A ",
        _ => "? ",
    };

    string window = snapshot.FocusWindow == 0 ? "-" : ImeStateReader.GetWindowClassName(snapshot.FocusWindow);
    string detail = snapshot.Error
        ?? (snapshot.ConversionMode is { } mode
            ? $"conv=0x{mode:X4}"
            : $"conv=- (SendMessageTimeout failed, error {snapshot.ConversionModeError})");

    return $"{label}  {GetProcessName(snapshot.ProcessId)} / {window} / {detail}";
}

static string GetProcessName(uint processId)
{
    if (processId == 0)
    {
        return "-";
    }

    try
    {
        using var process = Process.GetProcessById((int)processId);
        return process.ProcessName;
    }
    catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception)
    {
        return $"pid {processId}";
    }
}
