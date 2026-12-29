// The popup: each provider with its limits, reset times, pace, and status, the usage history, and the refresh button.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.plasmoid
import org.kde.plasma.components as PlasmaComponents
import org.kde.plasma.extras as PlasmaExtras
import org.kde.kirigami as Kirigami

PlasmaExtras.Representation {

    // The height follows the content. Plasma restores a saved popup size, which can be too small after a change.
    readonly property real fitHeight: root.running && root.providers.length > 0
        ? Math.min(implicitHeaderHeight + scroll.contentHeight, Screen.desktopAvailableHeight * 0.85)
        : Kirigami.Units.gridUnit * 12

    Layout.minimumWidth: Kirigami.Units.gridUnit * 20
    Layout.minimumHeight: shownHeight
    Layout.preferredHeight: shownHeight
    Layout.maximumHeight: shownHeight
    collapseMarginsHint: true

    // The height that the popup asks for. While the popup loads, the content shrinks and grows again in a few frames.
    // On Wayland, the late answer to the first change then undoes the second one, so use only the final height.
    property real shownHeight: 0
    Component.onCompleted: shownHeight = fitHeight
    onFitHeightChanged: settle.restart()

    Timer {
        id: settle
        interval: 100
        onTriggered: shownHeight = fitHeight
    }

    header: PlasmaExtras.PlasmoidHeading {
        RowLayout {
            anchors.fill: parent

            Kirigami.Heading {
                level: 1
                text: "Lidget"
                Layout.fillWidth: true
            }

            PlasmaComponents.ToolButton {
                icon.name: root.refreshing ? "" : "view-refresh"
                text: i18n("Refresh")
                display: PlasmaComponents.AbstractButton.IconOnly
                enabled: root.running && !root.refreshing
                onClicked: root.call("Refresh")
                PlasmaComponents.ToolTip.text: text
                PlasmaComponents.ToolTip.visible: hovered

                // The spinner takes the place of the icon while a refresh runs.
                PlasmaComponents.BusyIndicator {
                    anchors.fill: parent
                    visible: root.refreshing
                    running: visible
                }
            }

            PlasmaComponents.ToolButton {
                icon.name: "configure"
                text: i18n("Settings")
                display: PlasmaComponents.AbstractButton.IconOnly
                onClicked: Plasmoid.internalAction("configure").trigger()
                PlasmaComponents.ToolTip.text: text
                PlasmaComponents.ToolTip.visible: hovered
            }
        }
    }

    PlasmaExtras.PlaceholderMessage {
        anchors.centerIn: parent
        width: parent.width - Kirigami.Units.gridUnit * 2
        visible: !root.running
        iconName: Plasmoid.icon
        text: i18n("The Lidget service is not running")
        explanation: i18n("Start it with: systemctl --user start lidget")
    }

    PlasmaExtras.PlaceholderMessage {
        anchors.centerIn: parent
        width: parent.width - Kirigami.Units.gridUnit * 2
        visible: root.running && root.providers.length === 0
        iconName: Plasmoid.icon
        text: i18n("No provider is turned on")
        explanation: i18n("Turn on Claude or Codex in the settings.")
    }

    // The popup scrolls only when its content is higher than the screen.
    PlasmaComponents.ScrollView {
        id: scroll
        visible: root.running
        anchors.fill: parent
        contentWidth: availableWidth
        contentHeight: column.implicitHeight + Kirigami.Units.largeSpacing * 2
        PlasmaComponents.ScrollBar.horizontal.policy: PlasmaComponents.ScrollBar.AlwaysOff

        ColumnLayout {
            id: column
            x: Kirigami.Units.largeSpacing
            y: Kirigami.Units.largeSpacing
            width: scroll.availableWidth - Kirigami.Units.largeSpacing * 2
            spacing: Kirigami.Units.largeSpacing

            Kirigami.InlineMessage {
                Layout.fillWidth: true
                visible: root.versionMismatch
                type: Kirigami.MessageType.Warning
                text: i18n("The widget is version %1 and the service is version %2. Sign out and sign in again, or restart Plasma.", root.widgetVersion, root.serviceVersion)
            }

            Repeater {
                model: root.providers
                delegate: ColumnLayout {
                    id: section

                    required property var modelData
                    required property int index

                    Layout.fillWidth: true
                    spacing: Kirigami.Units.smallSpacing

                    Kirigami.Separator {
                        visible: section.index > 0
                        Layout.fillWidth: true
                        Layout.bottomMargin: Kirigami.Units.smallSpacing
                    }

                    RowLayout {
                        Layout.fillWidth: true

                        Kirigami.Icon {
                            source: root.logo(section.modelData.id)
                            isMask: root.logoIsMask(section.modelData.id)
                            color: Kirigami.Theme.textColor
                            Layout.preferredWidth: Kirigami.Units.iconSizes.smallMedium
                            Layout.preferredHeight: Kirigami.Units.iconSizes.smallMedium
                        }

                        Kirigami.Heading {
                            level: 3
                            text: section.modelData.title ?? section.modelData.name
                            Layout.fillWidth: true
                        }

                        PlasmaComponents.Label {
                            text: section.modelData.updatedText
                            opacity: 0.7
                            font: Kirigami.Theme.smallFont
                        }
                    }

                    Kirigami.InlineMessage {
                        Layout.fillWidth: true
                        visible: section.modelData.hasProblem
                        type: section.modelData.status === "stale" ? Kirigami.MessageType.Information : Kirigami.MessageType.Warning
                        text: section.modelData.statusMessage ?? ""
                    }

                    Repeater {
                        model: section.modelData.limits
                        delegate: LimitRow {
                            Layout.fillWidth: true
                        }
                    }

                    CostRow {
                        Layout.fillWidth: true
                        visible: costs !== null
                        costs: section.modelData.costs ?? null
                    }

                    ResetsRow {
                        Layout.fillWidth: true
                        visible: section.modelData.resets !== null
                        resets: section.modelData.resets
                        pendingId: root.pendingReset.providerId === section.modelData.id ? root.pendingReset.resetId : ""
                        error: root.resetError.providerId === section.modelData.id ? root.resetError.text : ""
                        onUseRequested: resetId => root.askForReset(section.modelData.id, resetId)
                        onCanceled: root.forgetReset()
                        historyOpen: root.openResetHistory[section.modelData.id] === true
                        onHistoryToggled: root.toggleResetHistory(section.modelData.id)
                        onConfirmed: resetId => root.redeemReset(section.modelData.id, resetId)
                    }
                }
            }

            Kirigami.Separator {
                visible: chart.visible
                Layout.fillWidth: true
            }

            HistoryChart {
                id: chart

                readonly property bool shown: visible && (Window.window?.visible ?? false)

                // Reads the history again when the popup opens, when the range changes, and for each new snapshot.
                function load() {
                    if (shown) {
                        root.call("GetHistory", [range], text => history = root.parse(text));
                    }
                }

                visible: root.running && root.providers.length > 0
                Layout.fillWidth: true
                onRangeRequested: name => {
                    range = name;
                    load();
                }
                onShownChanged: load()

                Connections {
                    target: root
                    function onSnapshotChanged() {
                        chart.load();
                    }
                }
            }
        }
    }
}
