using System;
using System.Threading;
using System.Threading.Tasks;
using ImeStatus.Ime;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace ImeStatus;

/// <summary>The Dock button whose title follows the IME state of the focused window.</summary>
internal sealed partial class ImeDockItem : ListItem, IDisposable
{
    // Other processes do not notify IME changes, so poll. 150 ms stays well inside the 0.5 s target.
    private const int PollingIntervalMilliseconds = 150;

    // Some windows have no IME window for a moment while focus moves (for example in Explorer).
    // Keep the last state until the failure persists, so the title does not flicker.
    private const int UnknownReadingsBeforeShown = 3;

    private const string UnknownTitle = "?";

    private readonly CancellationTokenSource _stop = new();
    private readonly Task _polling;
    private int _unknownReadings;
    private bool _disposed;

    public ImeDockItem(string commandId)
        : base(new NoOpCommand() { Id = commandId, Name = "IME Status" })
    {
        Title = UnknownTitle;
        Refresh();
        _polling = PollAsync(_stop.Token);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stop.Cancel();

        // Let a reading in progress finish so that no title update follows disposal.
        // The wait is bounded because a title update calls into the host.
        _polling.Wait(TimeSpan.FromSeconds(1));
        _stop.Dispose();
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        // PeriodicTimer never overlaps ticks, even when a hung window makes a reading slow.
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollingIntervalMilliseconds));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                Refresh();
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void Refresh()
    {
        ImeOpenState state = ImeStateReader.Read().State;
        if (state != ImeOpenState.Unknown)
        {
            _unknownReadings = 0;
        }
        else if (++_unknownReadings < UnknownReadingsBeforeShown)
        {
            return;
        }

        string title = state switch
        {
            ImeOpenState.On => "あ",
            ImeOpenState.Off => "A",
            _ => UnknownTitle,
        };

        // Setting the title notifies the host, so only do it when the text changes.
        if (title != Title)
        {
            Title = title;
        }
    }
}
