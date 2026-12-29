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
    readonly property string serviceVersion: running ? (properties.properties.Version ?? "") : ""
    readonly property string widgetVersion: Plasmoid.metaData.version
    readonly property bool versionMismatch: serviceVersion !== "" && serviceVersion !== widgetVersion

    function parse(text) {
        try {
            return JSON.parse(text || "{}");
        } catch (e) {
            console.warn("lidget: the Snapshot property is not valid JSON");
            return {};
        }
    }

    function call(member, args) {
        DBus.SessionBus.asyncCall({
            service: serviceName,
            path: objectPath,
            iface: interfaceName,
            member: member,
            arguments: args ?? [],
        // Both callbacks get the DBusPendingReply, not the return value.
        }, () => {}, reply => console.warn("lidget:", member, "failed:", reply.error.message));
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

    // Read data that is older than 60 seconds when the popup opens, as the Windows flyout does (decision D23).
    onExpandedChanged: () => {
        if (root.expanded && root.running) {
            root.call("RefreshIfStale");
        }
    }

    Plasmoid.icon: "io.github.stebulous.lidget"
    Plasmoid.status: PlasmaCore.Types.ActiveStatus
    toolTipMainText: "Lidget"
    toolTipSubText: !running ? i18n("The Lidget service is not running")
        : providers.length === 0 ? i18n("No provider is turned on")
        : providers.map(p => p.tooltip).join("\n\n")

    compactRepresentation: CompactView {}

    fullRepresentation: FullView {}
}
