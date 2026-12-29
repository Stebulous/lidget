// The Lidget panel widget (Linux plan task T-L1.3). It shows the Snapshot property of the Lidget service. The
// service makes each text and value (decision L9), so this file only lays them out.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.plasmoid
import org.kde.plasma.core as PlasmaCore
import org.kde.kirigami as Kirigami
import org.kde.plasma.workspace.dbus as DBus

PlasmoidItem {
    id: root

    readonly property string serviceName: "io.github.Stebulous.Lidget"
    readonly property string objectPath: "/io/github/Stebulous/Lidget"
    readonly property string interfaceName: "io.github.Stebulous.Lidget1"

    readonly property bool running: watcher.registered
    readonly property var snapshot: running ? parse(properties.properties.Snapshot) : ({})
    readonly property var providers: snapshot.providers ?? []
    readonly property bool rings: snapshot.widgetStyle === "rings"
    readonly property bool refreshing: running && properties.properties.Activity === "refreshing"
    readonly property string serviceVersion: running ? (properties.properties.Version ?? "") : ""
    readonly property string widgetVersion: Plasmoid.metaData.version
    readonly property bool versionMismatch: serviceVersion !== "" && serviceVersion !== widgetVersion

    function parse(text) {
        try {
            return JSON.parse(text || "{}");
        } catch (e) {
            console.warn("lidget: the answer of the service is not valid JSON");
            return {};
        }
    }

    // The reset that waits for the confirmation of the user, and the error of the last request. Each new snapshot
    // creates the popup rows again, so the rows cannot hold them.
    property var pendingReset: ({ providerId: "", resetId: "" })
    property var resetError: ({ providerId: "", text: "" })

    // The providers whose reset history is open, as { providerId: true }.
    property var openResetHistory: ({})

    function toggleResetHistory(providerId) {
        openResetHistory = Object.assign({}, openResetHistory, { [providerId]: !openResetHistory[providerId] });
    }

    function askForReset(providerId, resetId) {
        resetError = { providerId: "", text: "" };
        pendingReset = { providerId: providerId, resetId: resetId };
    }

    function forgetReset() {
        resetError = { providerId: "", text: "" };
        pendingReset = { providerId: "", resetId: "" };
    }

    // Call this only after the user confirmed. The snapshot then has the progress and the result.
    function redeemReset(providerId, resetId) {
        forgetReset();
        call("RedeemReset", [providerId, resetId], error => {
            // The text is empty when the redemption started.
            resetError = { providerId: providerId, text: error };
        }, () => {
            resetError = { providerId: providerId, text: i18n("Lidget did not answer. Look at the limits before you try again.") };
        });
    }

    // onReply gets the string that the method returns, or an empty string. onFailure runs when the call failed.
    function call(member, args, onReply, onFailure) {
        DBus.SessionBus.asyncCall({
            service: serviceName,
            path: objectPath,
            iface: interfaceName,
            member: member,
            arguments: args ?? [],
        // Both callbacks get the DBusPendingReply, not the return value.
        }, reply => {
            if (onReply) {
                onReply(reply.value?.value ?? "");
            }
        }, reply => {
            console.warn("lidget:", member, "failed:", reply.error.message);
            if (onFailure) {
                onFailure();
            }
        });
    }

    // The colors of the severities in UsageFormat.
    function severityColor(severity) {
        switch (severity) {
        case "critical":
            return Kirigami.Theme.negativeTextColor;
        case "warning":
            return Kirigami.Theme.neutralTextColor;
        default:
            return Kirigami.Theme.highlightColor;
        }
    }

    function logo(providerId) {
        return Qt.resolvedUrl("../images/lidget-" + providerId + ".svg");
    }

    // The Codex mark has no brand color, so it takes the text color.
    function logoIsMask(providerId) {
        return providerId !== "claude";
    }

    DBus.DBusServiceWatcher {
        id: watcher
        busType: DBus.BusType.Session
        watchedService: root.serviceName
        onRegisteredChanged: {
            if (registered) {
                properties.updateAll();
            }
        }
    }

    DBus.Properties {
        id: properties
        busType: DBus.BusType.Session
        service: root.serviceName
        path: root.objectPath
        iface: root.interfaceName
    }

    // The service sends this signal when the user clicks a notification.
    DBus.SignalWatcher {
        busType: DBus.BusType.Session
        service: root.serviceName
        path: root.objectPath
        iface: root.interfaceName

        function dbusPopupRequested() {
            root.expanded = true;
        }
    }

    // Read data that is older than 60 seconds when the popup opens, as the Windows flyout does (decision D23).
    onExpandedChanged: () => {
        if (root.expanded && root.running) {
            root.call("RefreshIfStale");
        } else if (!root.expanded) {
            root.forgetReset();
        }
    }

    Plasmoid.icon: "io.github.stebulous.lidget"
    Plasmoid.status: PlasmaCore.Types.ActiveStatus
    toolTipMainText: "Lidget"
    toolTipSubText: !running ? i18n("The Lidget service is not running")
        : providers.length === 0 ? i18n("No provider is turned on")
        : providers.map(p => p.tooltip).join("\n\n")

    Plasmoid.contextualActions: [
        PlasmaCore.Action {
            text: i18n("Refresh")
            icon.name: "view-refresh"
            enabled: root.running && !root.refreshing
            onTriggered: root.call("Refresh")
        }
    ]

    compactRepresentation: CompactView {}

    fullRepresentation: FullView {}
}
