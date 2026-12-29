using Lidget.Core.Formatting;
using Lidget.Core.Models;
using Lidget.Core.Storage;

namespace Lidget.Core.Resets;

/// <summary>What the popup shows about the use of a banked reset.</summary>
/// <param name="IsRunning">Whether a redemption runs now, so that the popup shows no **Use reset** button.</param>
/// <param name="Message">The result of the last redemption, or null.</param>
public sealed record ResetActivity(bool IsRunning, string? Message);

/// <summary>
/// Uses a banked reset for a client on the other side of a bus (Linux plan decision L21). A redemption can take
/// longer than a D-Bus reply, so <see cref="Start"/> returns at once, and <see cref="Activity"/> has the progress and
/// the result. The client must get the confirmation of the user first.
/// </summary>
/// <param name="latest">Returns the last snapshot of a provider, or null.</param>
/// <param name="stopping">Stops a redemption when the service stops. The saved key then protects the next try.</param>
public sealed class ResetUse(
    ResetRedemptionService redemptions,
    Func<string, ProviderSnapshot?> latest,
    Func<LidgetSettings> settings,
    Func<string, string> displayName,
    TimeProvider time,
    CancellationToken stopping)
{
    /// <summary>The time that the popup shows a result.</summary>
    public static readonly TimeSpan MessageTime = TimeSpan.FromMinutes(2);

    public const string BusyMessage = "Lidget is using a reset now. Wait for the result.";
    public const string NotAvailableMessage = "This reset is not available now. Refresh, and then try again.";

    private readonly Lock _gate = new();
    private readonly HashSet<string> _running = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Text, DateTimeOffset Until)> _messages = new(StringComparer.Ordinal);

    /// <summary>Raised when <see cref="Activity"/> of a provider changed, with the provider ID.</summary>
    public event EventHandler<string>? Changed;

    /// <summary>
    /// Starts the redemption of a reset that the last snapshot shows as usable. A second call for the same provider
    /// is refused while one runs, because it would spend another reset after the first one ends.
    /// </summary>
    /// <returns>An error text, or an empty string when the redemption started.</returns>
    public string Start(string providerId, string resetId)
    {
        if (!redemptions.CanRedeem(providerId) || !settings().IsProviderEnabled(providerId) || !IsAvailable(providerId, resetId))
        {
            return NotAvailableMessage;
        }

        lock (_gate)
        {
            if (!_running.Add(providerId))
            {
                return BusyMessage;
            }

            _messages.Remove(providerId);
        }

        Changed?.Invoke(this, providerId);
        _ = Task.Run(() => RunAsync(providerId, resetId), CancellationToken.None);
        return string.Empty;
    }

    /// <summary>The progress and the result for a provider, or null when Lidget cannot redeem its resets.</summary>
    public ResetActivity? Activity(string providerId)
    {
        if (!redemptions.CanRedeem(providerId))
        {
            return null;
        }

        lock (_gate)
        {
            var message = _messages.TryGetValue(providerId, out var last) && time.GetUtcNow() < last.Until ? last.Text : null;
            return new ResetActivity(_running.Contains(providerId), message);
        }
    }

    private bool IsAvailable(string providerId, string resetId) =>
        latest(providerId)?.Resets?.Resets?.Any(r => r.Id == resetId && r.CanUseAt(time.GetUtcNow())) == true;

    private async Task RunAsync(string providerId, string resetId)
    {
        RedeemOutcome outcome;
        try
        {
            outcome = await redemptions.RedeemAsync(providerId, resetId, stopping).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            outcome = RedeemOutcome.Unconfirmed;
        }

        lock (_gate)
        {
            _running.Remove(providerId);
            _messages[providerId] = (ResetFormat.OutcomeText(outcome, displayName(providerId)), time.GetUtcNow() + MessageTime);
        }

        Changed?.Invoke(this, providerId);
    }
}
