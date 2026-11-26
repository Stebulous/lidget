// T-L0.2 spike widget (docs/plans/linux-plan.md). It shows the Snapshot property of the Lidget
// service, and logs the delay from the service to the widget. T-L1.3 replaces the views.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.plasmoid
import org.kde.plasma.components as PlasmaComponents
import org.kde.plasma.extras as PlasmaExtras
import org.kde.kirigami as Kirigami
import org.kde.plasma.workspace.dbus as DBus

PlasmoidItem {
    id: root

    readonly property string serviceName: "io.github.Stebulous.Lidget"
    readonly property string objectPath: "/io/github/Stebulous/Lidget"
    readonly property string interfaceName: "io.github.Stebulous.Lidget1"

    readonly property bool running: watcher.registered
    readonly property var snapshot: parse(properties.properties.Snapshot)
    readonly property var providers: snapshot.providers ?? []

    function parse(text) {
        try {
            return JSON.parse(text || "{}");
        } catch (e) {
            console.warn("lidget: the Snapshot property is not valid JSON");
            return {};
        }
    }

    function call(member, args, resolve) {
        DBus.SessionBus.asyncCall({
            service: serviceName,
            path: objectPath,
            iface: interfaceName,
            member: member,
            arguments: args ?? [],
        // Both callbacks get the DBusPendingReply. A string result is in reply.value.value.
        }, resolve ?? (() => {}), reply => console.warn("lidget:", member, "failed:", reply.error.message));
    }

    function panelText() {
        if (!running) {
            return "Lidget";
        }
        return providers.map(p => p.name.charAt(0) + " " + (p.limits[0]?.text ?? "?")).join(" · ");
    }

    onSnapshotChanged: {
        if (snapshot.sentAtMs !== undefined) {
            console.log("lidget-spike sequence", snapshot.sequence, "delay_ms", Date.now() - snapshot.sentAtMs);
        }
    }

    DBus.DBusServiceWatcher {
        id: watcher
        busType: DBus.BusType.Session
        watchedService: root.serviceName
        onRegisteredChanged: {
            console.log("lidget-spike service registered:", registered);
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

    Plasmoid.icon: "speedometer"
    toolTipMainText: "Lidget"
    toolTipSubText: running ? panelText() : i18n("The Lidget service is not running")

    compactRepresentation: MouseArea {
        Layout.minimumWidth: label.implicitWidth + Kirigami.Units.smallSpacing * 2
        Layout.preferredWidth: Layout.minimumWidth
        onClicked: root.expanded = !root.expanded

        PlasmaComponents.Label {
            id: label
            anchors.centerIn: parent
            text: root.panelText()
            opacity: root.running ? 1 : 0.5
        }
    }

    fullRepresentation: PlasmaExtras.Representation {
        Layout.minimumWidth: Kirigami.Units.gridUnit * 16
        Layout.minimumHeight: Kirigami.Units.gridUnit * 10

        header: PlasmaExtras.PlasmoidHeading {
            RowLayout {
                anchors.fill: parent
                Kirigami.Heading {
                    level: 2
                    text: "Lidget"
                    Layout.fillWidth: true
                }
                PlasmaComponents.ToolButton {
                    icon.name: "view-refresh"
                    text: i18n("Refresh")
                    enabled: root.running
                    onClicked: root.call("Refresh")
                }
            }
        }

        ColumnLayout {
            anchors.fill: parent

            PlasmaExtras.PlaceholderMessage {
                visible: !root.running
                Layout.fillWidth: true
                iconName: "speedometer"
                text: i18n("The Lidget service is not running")
                explanation: i18n("Start it with: systemctl --user start lidget")
            }

            Repeater {
                model: root.running ? root.providers : []
                delegate: ColumnLayout {
                    required property var modelData
                    Layout.fillWidth: true
                    Kirigami.Heading {
                        level: 4
                        text: modelData.name + " (" + modelData.status + ")"
                    }
                    Repeater {
                        model: modelData.limits
                        delegate: PlasmaComponents.Label {
                            required property var modelData
                            text: modelData.label + ": " + modelData.text + " left"
                        }
                    }
                }
            }

            PlasmaComponents.Label {
                visible: root.running
                text: i18n("Version %1 · sequence %2", properties.properties.Version ?? "?", root.snapshot.sequence ?? "?")
                opacity: 0.6
            }

            Item {
                Layout.fillHeight: true
            }
        }
    }
}
