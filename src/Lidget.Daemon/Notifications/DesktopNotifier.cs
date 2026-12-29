using System.Collections.Concurrent;
using Lidget.Core.Notifications;
using Microsoft.Extensions.Logging;
using Tmds.DBus.Protocol;

namespace Lidget.Daemon.Notifications;

/// <summary>
/// Shows a <see cref="UsageNotification"/> with <c>org.freedesktop.Notifications</c>, which KDE Plasma shows as a
/// notification. A new notification with the same tag replaces the old one, as on Windows. A click opens the popup.
/// </summary>
public sealed class DesktopNotifier(DBusConnection connection, ILogger<DesktopNotifier> logger)
{
    /// <summary>The name of the desktop file that <c>lidget setup</c> writes. KDE groups the notifications under it.</summary>
    public const string DesktopEntry = "io.github.Stebulous.Lidget";

    /// <summary>The icon name. <c>lidget setup</c> installs the icon, and <c>metadata.json</c> of the widget uses the same name.</summary>
    public const string Icon = "io.github.stebulous.lidget";

    private const string Service = "org.freedesktop.Notifications";
    private const string ServicePath = "/org/freedesktop/Notifications";

    /// <summary>The action of a click on the notification itself. The specification sets this name.</summary>
    private const string DefaultAction = "default";

    private static readonly string[] Actions = [DefaultAction, "Open Lidget"];

    private readonly ConcurrentDictionary<string, uint> _ids = new(StringComparer.Ordinal);

    /// <summary>The user clicked a notification of Lidget.</summary>
    public event EventHandler? Clicked;

    /// <summary>Starts to listen for clicks. Without this call, the notifications show but do not react.</summary>
    public async Task ListenAsync()
    {
        try
        {
            await connection.WatchSignalAsync(
                Service,
                ServicePath,
                Service,
                "ActionInvoked",
                static (message, _) =>
                {
                    var reader = message.GetBodyReader();
                    return (Id: reader.ReadUInt32(), Action: reader.ReadString());
                },
                (Notification<(uint Id, string Action)> signal) =>
                {
                    // The signal goes to each program, so take only the notifications of Lidget.
                    if (signal.HasValue && signal.Value.Action == DefaultAction && _ids.Values.Contains(signal.Value.Id))
                    {
                        Clicked?.Invoke(this, EventArgs.Empty);
                    }
                },
                ObserverFlags.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is DBusErrorReplyException or DBusConnectionClosedException or DBusConnectionException)
        {
            logger.LogWarning("Could not listen for clicks on the notifications: {Message}", ex.Message);
        }
    }

    public void Show(UsageNotification notification) => _ = ShowAsync(notification);

    public async Task ShowAsync(UsageNotification notification)
    {
        try
        {
            var replaces = _ids.GetValueOrDefault(notification.Tag);
            var id = await connection.CallMethodAsync(CreateMessage(notification, replaces), (message, _) => message.GetBodyReader().ReadUInt32()).ConfigureAwait(false);
            _ids[notification.Tag] = id;
            logger.LogInformation("Showed the notification {Tag}", notification.Tag);
        }
        catch (Exception ex) when (ex is DBusErrorReplyException or DBusConnectionClosedException or DBusConnectionException)
        {
            logger.LogWarning("Could not show the notification {Tag}: {Message}", notification.Tag, ex.Message);
        }
    }

    private MessageBuffer CreateMessage(UsageNotification notification, uint replaces)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            destination: Service,
            path: ServicePath,
            @interface: Service,
            member: "Notify",
            signature: "susssasa{sv}i");
        writer.WriteString(Lidget.Core.AppInfo.Name);
        writer.WriteUInt32(replaces);
        writer.WriteString(Icon);
        writer.WriteString(notification.Title);
        writer.WriteString(notification.Body);
        writer.WriteArray(Actions);
        var hints = writer.WriteDictionaryStart();
        writer.WriteDictionaryEntryStart();
        writer.WriteString("desktop-entry");
        writer.WriteVariantString(DesktopEntry);
        writer.WriteDictionaryEnd(hints);
        writer.WriteInt32(-1);
        return writer.CreateMessage();
    }
}
