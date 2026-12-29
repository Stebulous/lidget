// The settings page (decision L5). It reads the Settings property of the Lidget service, and sends the changed
// keys with UpdateSettings when the user clicks Apply or OK. The service checks each value (SettingsPatch).
import QtQuick
import QtQuick.Controls as QQC2
import QtQuick.Layouts
import org.kde.kirigami as Kirigami
import org.kde.kcmutils as KCM
import org.kde.plasma.workspace.dbus as DBus

KCM.SimpleKCM {
    id: page

    readonly property string serviceName: "io.github.Stebulous.Lidget"
    readonly property string objectPath: "/io/github/Stebulous/Lidget"
    readonly property string interfaceName: "io.github.Stebulous.Lidget1"

    readonly property bool running: watcher.registered
    readonly property var settings: {
        try {
            return JSON.parse(properties.properties.Settings || "{}");
        } catch (e) {
            return {};
        }
    }
    readonly property bool loaded: running && settings.schemaVersion !== undefined

    // The thresholds as the user typed them, or null when the text is not a list of numbers from 1 to 100.
    readonly property var thresholds: {
        const parts = thresholdField.text.split(",").map(t => t.trim()).filter(t => t !== "");
        const values = parts.map(t => /^\d+$/.test(t) ? parseInt(t, 10) : NaN);
        return values.every(v => v >= 1 && v <= 100) && values.length <= 10
            ? [...new Set(values)].sort((a, b) => a - b)
            : null;
    }

    // The keys that are different from the service settings. AppletConfiguration enables Apply when it is not empty.
    readonly property var patch: {
        if (!loaded) {
            return {};
        }

        const values = {
            claudeEnabled: claude.checked,
            codexEnabled: codex.checked,
            refreshIntervalMinutes: interval.value,
            widgetStyle: style.currentValue,
            widgetMetric: metric.currentValue,
            usageDisplay: display.currentValue,
            showPaceInTaskbar: pace.checked,
            showResetsInTaskbar: resetDot.checked,
            notifyOnReset: notifyOnReset.checked,
            warnBeforeResetExpires: warnBeforeExpiry.checked,
            historyRetentionDays: retention.value,
            claudeT3CodeFeed: t3Code.checked,
        };
        if (thresholds !== null) {
            values.notificationThresholds = thresholds;
        }

        const changed = {};
        for (const key in values) {
            if (JSON.stringify(values[key]) !== JSON.stringify(settings[key])) {
                changed[key] = values[key];
            }
        }
        return changed;
    }

    property bool unsavedChanges: Object.keys(patch).length > 0

    function saveConfig() {
        if (!unsavedChanges) {
            return;
        }

        DBus.SessionBus.asyncCall({
            service: serviceName,
            path: objectPath,
            iface: interfaceName,
            member: "UpdateSettings",
            arguments: [JSON.stringify(patch)],
        }, reply => {
            // The returned string is in reply.value.value: empty on success, or the error text.
            const error = reply.value?.value ?? "";
            message.text = error;
            message.visible = error !== "";
        }, reply => {
            message.text = reply.error.message;
            message.visible = true;
        });
    }

    DBus.DBusServiceWatcher {
        id: watcher
        busType: DBus.BusType.Session
        watchedService: page.serviceName
        onRegisteredChanged: {
            if (registered) {
                properties.updateAll();
            }
        }
    }

    DBus.Properties {
        id: properties
        busType: DBus.BusType.Session
        service: page.serviceName
        path: page.objectPath
        iface: page.interfaceName
    }

    header: ColumnLayout {
        Kirigami.InlineMessage {
            Layout.fillWidth: true
            position: Kirigami.InlineMessage.Position.Header
            type: Kirigami.MessageType.Warning
            visible: !page.running
            text: i18n("The Lidget service is not running, so the settings cannot change. Start it with: systemctl --user start lidget")
        }

        Kirigami.InlineMessage {
            id: message
            Layout.fillWidth: true
            position: Kirigami.InlineMessage.Position.Header
            type: Kirigami.MessageType.Error
            visible: false
        }
    }

    Kirigami.FormLayout {
        enabled: page.loaded

        QQC2.CheckBox {
            id: claude
            Kirigami.FormData.label: i18n("Providers:")
            text: "Claude"
            checked: page.settings.claudeEnabled ?? true
        }

        QQC2.CheckBox {
            id: codex
            text: "Codex"
            checked: page.settings.codexEnabled ?? true
        }

        QQC2.SpinBox {
            id: interval
            Kirigami.FormData.label: i18n("Refresh every (minutes):")
            from: 1
            to: 30
            value: page.settings.refreshIntervalMinutes ?? 5
        }

        Kirigami.Separator {
            Kirigami.FormData.isSection: true
            Kirigami.FormData.label: i18n("Panel")
        }

        QQC2.ComboBox {
            id: style
            Kirigami.FormData.label: i18n("Style:")
            textRole: "text"
            valueRole: "value"
            model: [
                { text: i18n("Bars"), value: "bars" },
                { text: i18n("Rings: weekly outside, session inside"), value: "rings" },
            ]
            currentIndex: Math.max(0, indexOfValue(page.settings.widgetStyle ?? "bars"))
        }

        QQC2.ComboBox {
            id: metric
            Kirigami.FormData.label: i18n("Bars show:")
            enabled: style.currentValue === "bars"
            textRole: "text"
            valueRole: "value"
            model: [
                { text: i18n("The tightest limit"), value: "tightest" },
                { text: i18n("The session limit"), value: "session" },
                { text: i18n("The weekly limit"), value: "weekly" },
            ]
            currentIndex: Math.max(0, indexOfValue(page.settings.widgetMetric ?? "tightest"))
        }

        QQC2.CheckBox {
            id: pace
            enabled: style.currentValue === "bars"
            text: i18n("Show the even-pace marker on the bars")
            checked: page.settings.showPaceInTaskbar ?? true
        }

        QQC2.CheckBox {
            id: resetDot
            text: i18n("Show a dot on the logo when a banked reset is available")
            checked: page.settings.showResetsInTaskbar ?? true
        }

        QQC2.ComboBox {
            id: display
            Kirigami.FormData.label: i18n("Show limits as:")
            textRole: "text"
            valueRole: "value"
            model: [
                { text: i18n("Remaining"), value: "remaining" },
                { text: i18n("Used"), value: "used" },
            ]
            currentIndex: Math.max(0, indexOfValue(page.settings.usageDisplay ?? "remaining"))
        }

        Kirigami.Separator {
            Kirigami.FormData.isSection: true
            Kirigami.FormData.label: i18n("Notifications")
        }

        QQC2.TextField {
            id: thresholdField
            Kirigami.FormData.label: i18n("Notify at (% used):")
            placeholderText: i18n("For example: 80, 95")
            text: (page.settings.notificationThresholds ?? [80, 95]).join(", ")
            color: page.thresholds === null ? Kirigami.Theme.negativeTextColor : Kirigami.Theme.textColor
        }

        QQC2.Label {
            visible: page.thresholds === null
            text: i18n("Type up to 10 numbers from 1 to 100, with commas between them.")
            color: Kirigami.Theme.negativeTextColor
            wrapMode: Text.Wrap
            Layout.maximumWidth: Kirigami.Units.gridUnit * 20
        }

        // The thresholds are used shares, but the widget can show the share that is left.
        QQC2.Label {
            visible: display.currentValue === "remaining" && (page.thresholds?.length ?? 0) > 0
            text: i18n("Notifies at %1 left.", (page.thresholds ?? []).map(t => (100 - t) + "%").join(", "))
            opacity: 0.7
            font: Kirigami.Theme.smallFont
        }

        QQC2.CheckBox {
            id: notifyOnReset
            text: i18n("Notify when a limit resets after a notification")
            checked: page.settings.notifyOnReset ?? false
        }

        QQC2.CheckBox {
            id: warnBeforeExpiry
            text: i18n("Warn 24 hours and 2 hours before a banked reset expires")
            checked: page.settings.warnBeforeResetExpires ?? true
        }

        Kirigami.Separator {
            Kirigami.FormData.isSection: true
            Kirigami.FormData.label: i18n("Data")
        }

        QQC2.CheckBox {
            id: t3Code
            Kirigami.FormData.label: i18n("Claude:")
            text: i18n("Read the Claude limits from the T3 Code logs")
            checked: page.settings.claudeT3CodeFeed ?? true
        }

        QQC2.SpinBox {
            id: retention
            Kirigami.FormData.label: i18n("Keep history (days):")
            from: 1
            to: 3650
            value: page.settings.historyRetentionDays ?? 90
        }

        QQC2.Button {
            readonly property string folder: page.running ? (properties.properties.DataFolder ?? "") : ""

            enabled: folder !== ""
            icon.name: "folder-open"
            text: i18n("Open data folder")
            onClicked: Qt.openUrlExternally("file://" + folder.split("/").map(encodeURIComponent).join("/"))
        }
    }
}
