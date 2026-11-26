// T-L0.2 spike settings page. It reads the Settings property of the Lidget service and writes a
// change with UpdateSettings when the user presses Apply or OK.
import QtQuick
import QtQuick.Controls as QQC2
import org.kde.kirigami as Kirigami
import org.kde.kcmutils as KCM
import org.kde.plasma.workspace.dbus as DBus

KCM.SimpleKCM {
    id: page

    readonly property string serviceName: "io.github.Stebulous.Lidget"
    readonly property string objectPath: "/io/github/Stebulous/Lidget"
    readonly property string interfaceName: "io.github.Stebulous.Lidget1"

    readonly property var settings: {
        try {
            return JSON.parse(properties.properties.Settings || "{}");
        } catch (e) {
            return {};
        }
    }

    // AppletConfiguration enables Apply when this property changes, and calls saveConfig().
    property bool unsavedChanges: interval.value !== (settings.refreshIntervalMinutes ?? 5)
        || style.currentText !== (settings.widgetStyle ?? "Bars")

    function saveConfig() {
        const patch = JSON.stringify({
            refreshIntervalMinutes: interval.value,
            widgetStyle: style.currentText,
        });
        DBus.SessionBus.asyncCall({
            service: serviceName,
            path: objectPath,
            iface: interfaceName,
            member: "UpdateSettings",
            arguments: [patch],
        }, reply => {
            // The callbacks get the DBusPendingReply. The returned string is in reply.value.value.
            const error = reply.value?.value ?? "";
            console.log("lidget-spike UpdateSettings result:", JSON.stringify(error));
            message.text = error;
            message.visible = error !== "";
        }, reply => {
            message.text = reply.error.message;
            message.visible = true;
        });
    }

    DBus.Properties {
        id: properties
        busType: DBus.BusType.Session
        service: page.serviceName
        path: page.objectPath
        iface: page.interfaceName
    }

    header: Kirigami.InlineMessage {
        id: message
        type: Kirigami.MessageType.Error
        visible: false
        position: Kirigami.InlineMessage.Position.Header
    }

    Kirigami.FormLayout {
        QQC2.SpinBox {
            id: interval
            Kirigami.FormData.label: i18n("Refresh interval (minutes):")
            from: 1
            to: 120
            value: page.settings.refreshIntervalMinutes ?? 5
        }

        QQC2.ComboBox {
            id: style
            Kirigami.FormData.label: i18n("Widget style:")
            model: ["Bars", "Rings"]
            currentIndex: Math.max(0, model.indexOf(page.settings.widgetStyle ?? "Bars"))
        }
    }
}
