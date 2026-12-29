using System.Text;
using Lidget.Core;
using Tmds.DBus.Protocol;

namespace Lidget.Daemon.Bus;

/// <summary>The methods that the Lidget object gives to the widget.</summary>
public interface ILidgetBusHandler
{
    /// <summary>Refreshes each enabled provider that is not in rate-limit backoff.</summary>
    void Refresh();

    /// <summary>Refreshes each provider whose data is older than 60 seconds, as when the Windows flyout opens.</summary>
    void RefreshIfStale();

    /// <summary>Applies a settings change. Returns an error text, or an empty string on success.</summary>
    string UpdateSettings(string patchJson);

    /// <summary>
    /// Starts the use of a banked reset that the user confirmed. Returns an error text, or an empty string when it
    /// started. The snapshot then has the progress and the result.
    /// </summary>
    string RedeemReset(string providerId, string resetId);

    /// <summary>
    /// Returns the <see cref="Lidget.Core.Formatting.HistoryDocument"/> of a range as JSON, or an empty string when the
    /// range is unknown or the history is not readable.
    /// </summary>
    string GetHistory(string range);
}

/// <summary>
/// The Lidget object on the session bus (Linux plan decision L8): the read-only properties <c>Version</c>,
/// <c>Snapshot</c>, <c>Settings</c>, <c>Activity</c>, and <c>DataFolder</c>, and the methods <c>Refresh</c>,
/// <c>RefreshIfStale</c>, <c>UpdateSettings</c>, <c>RedeemReset</c>, and <c>GetHistory</c>. A property change sends
/// <c>PropertiesChanged</c>, so that the widget does not poll. The signal <c>PopupRequested</c> opens the popup.
/// </summary>
public sealed class LidgetBusObject : IPathMethodHandler
{
    public const string BusName = "io.github.Stebulous.Lidget";
    public const string ObjectPath = "/io/github/Stebulous/Lidget";
    public const string InterfaceName = "io.github.Stebulous.Lidget1";

    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    private static readonly ReadOnlyMemory<byte> IntrospectXml = Encoding.UTF8.GetBytes(
        $$"""
        <interface name="{{InterfaceName}}">
          <property name="Version" type="s" access="read"/>
          <property name="Snapshot" type="s" access="read"/>
          <property name="Settings" type="s" access="read"/>
          <property name="Activity" type="s" access="read"/>
          <property name="DataFolder" type="s" access="read"/>
          <method name="Refresh"/>
          <method name="RefreshIfStale"/>
          <method name="UpdateSettings">
            <arg name="patch" type="s" direction="in"/>
            <arg name="error" type="s" direction="out"/>
          </method>
          <method name="RedeemReset">
            <arg name="provider" type="s" direction="in"/>
            <arg name="reset" type="s" direction="in"/>
            <arg name="error" type="s" direction="out"/>
          </method>
          <method name="GetHistory">
            <arg name="range" type="s" direction="in"/>
            <arg name="history" type="s" direction="out"/>
          </method>
          <signal name="PopupRequested"/>
        </interface>
        <interface name="org.freedesktop.DBus.Properties">
          <method name="Get">
            <arg name="interface" type="s" direction="in"/>
            <arg name="name" type="s" direction="in"/>
            <arg name="value" type="v" direction="out"/>
          </method>
          <method name="GetAll">
            <arg name="interface" type="s" direction="in"/>
            <arg name="properties" type="a{sv}" direction="out"/>
          </method>
          <method name="Set">
            <arg name="interface" type="s" direction="in"/>
            <arg name="name" type="s" direction="in"/>
            <arg name="value" type="v" direction="in"/>
          </method>
          <signal name="PropertiesChanged">
            <arg name="interface" type="s"/>
            <arg name="changed" type="a{sv}"/>
            <arg name="invalidated" type="as"/>
          </signal>
        </interface>
        """);

    private readonly DBusConnection _connection;
    private readonly ILidgetBusHandler _handler;
    private readonly Lock _lock = new();
    private readonly Dictionary<string, string> _properties;

    public LidgetBusObject(DBusConnection connection, string version, ILidgetBusHandler handler)
    {
        _connection = connection;
        _handler = handler;
        _properties = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Version"] = version,
            ["Snapshot"] = "{}",
            ["Settings"] = "{}",
            ["Activity"] = string.Empty,
            ["DataFolder"] = AppInfo.DataDirectory,
        };
    }

    public string Path => ObjectPath;

    public bool HandlesChildPaths => false;

    /// <summary>Sets a property. If the value changed, sends <c>PropertiesChanged</c>.</summary>
    public void SetProperty(string name, string value)
    {
        lock (_lock)
        {
            if (_properties.TryGetValue(name, out var old) && old == value)
            {
                return;
            }

            _properties[name] = value;
        }

        using var writer = _connection.GetMessageWriter();
        writer.WriteSignalHeader(null, ObjectPath, PropertiesInterface, "PropertiesChanged", "sa{sv}as");
        writer.WriteString(InterfaceName);
        var dict = writer.WriteDictionaryStart();
        writer.WriteDictionaryEntryStart();
        writer.WriteString(name);
        writer.WriteVariantString(value);
        writer.WriteDictionaryEnd(dict);
        writer.WriteArray(Array.Empty<string>());
        _connection.TrySendMessage(writer.CreateMessage());
    }

    /// <summary>Asks the widget to open its popup.</summary>
    public void RequestPopup()
    {
        using var writer = _connection.GetMessageWriter();
        writer.WriteSignalHeader(null, ObjectPath, InterfaceName, "PopupRequested");
        _connection.TrySendMessage(writer.CreateMessage());
    }

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        var request = context.Request;
        var member = request.MemberAsString ?? string.Empty;

        if (context.IsDBusIntrospectRequest)
        {
            context.ReplyIntrospectXml([IntrospectXml], Array.Empty<string>());
            return ValueTask.CompletedTask;
        }

        if (request.InterfaceAsString == PropertiesInterface)
        {
            HandleProperties(context, member);
            return ValueTask.CompletedTask;
        }

        if (request.InterfaceAsString is InterfaceName or null)
        {
            switch (member)
            {
                case "Refresh" or "RefreshIfStale":
                    if (member == "Refresh")
                    {
                        _handler.Refresh();
                    }
                    else
                    {
                        _handler.RefreshIfStale();
                    }

                    using (var writer = context.CreateReplyWriter(null))
                    {
                        context.Reply(writer.CreateMessage());
                    }

                    return ValueTask.CompletedTask;
                case "UpdateSettings" when request.SignatureAsString == "s":
                    var patch = request.GetBodyReader().ReadString();
                    ReplyString(context, _handler.UpdateSettings(patch));
                    return ValueTask.CompletedTask;
                case "GetHistory" when request.SignatureAsString == "s":
                    var range = request.GetBodyReader().ReadString();
                    ReplyString(context, _handler.GetHistory(range));
                    return ValueTask.CompletedTask;
                case "RedeemReset" when request.SignatureAsString == "ss":
                    var reader = request.GetBodyReader();
                    var providerId = reader.ReadString();
                    var resetId = reader.ReadString();
                    ReplyString(context, _handler.RedeemReset(providerId, resetId));
                    return ValueTask.CompletedTask;
            }
        }

        context.ReplyUnknownMethodError();
        return ValueTask.CompletedTask;
    }

    private static void ReplyString(MethodContext context, string text)
    {
        using var writer = context.CreateReplyWriter("s");
        writer.WriteString(text);
        context.Reply(writer.CreateMessage());
    }

    private void HandleProperties(MethodContext context, string member)
    {
        var reader = context.Request.GetBodyReader();
        switch (member)
        {
            case "Get":
            {
                var iface = reader.ReadString();
                var name = reader.ReadString();
                string? value;
                lock (_lock)
                {
                    _properties.TryGetValue(name, out value);
                }

                if (iface != InterfaceName || value is null)
                {
                    context.ReplyError("org.freedesktop.DBus.Error.UnknownProperty", $"No property {name}");
                    return;
                }

                using var writer = context.CreateReplyWriter("v");
                writer.WriteVariantString(value);
                context.Reply(writer.CreateMessage());
                return;
            }
            case "GetAll":
            {
                var iface = reader.ReadString();
                KeyValuePair<string, string>[] values;
                lock (_lock)
                {
                    values = iface == InterfaceName ? [.. _properties] : [];
                }

                using var writer = context.CreateReplyWriter("a{sv}");
                var dict = writer.WriteDictionaryStart();
                foreach (var (key, value) in values)
                {
                    writer.WriteDictionaryEntryStart();
                    writer.WriteString(key);
                    writer.WriteVariantString(value);
                }

                writer.WriteDictionaryEnd(dict);
                context.Reply(writer.CreateMessage());
                return;
            }
            case "Set":
                context.ReplyError("org.freedesktop.DBus.Error.PropertyReadOnly", "The Lidget properties are read-only");
                return;
            default:
                context.ReplyUnknownMethodError();
                return;
        }
    }
}
