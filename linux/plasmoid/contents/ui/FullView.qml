// The popup: each provider with its limits, reset times, pace, and status, and the refresh button.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.plasmoid
import org.kde.plasma.components as PlasmaComponents
import org.kde.plasma.extras as PlasmaExtras
import org.kde.kirigami as Kirigami

PlasmaExtras.Representation {

    // The height follows the content. Plasma restores a saved popup size, which can be too small after a change.
    readonly property real fitHeight: root.running && root.providers.length > 0
        ? implicitHeaderHeight + column.implicitHeight + Kirigami.Units.largeSpacing * 2
        : Kirigami.Units.gridUnit * 12

    Layout.minimumWidth: Kirigami.Units.gridUnit * 20
    Layout.minimumHeight: fitHeight
    Layout.preferredHeight: fitHeight
    Layout.maximumHeight: fitHeight
    collapseMarginsHint: true

    header: PlasmaExtras.PlasmoidHeading {
        RowLayout {
            anchors.fill: parent

            Kirigami.Heading {
                level: 1
                text: "Lidget"
                Layout.fillWidth: true
            }

            PlasmaComponents.ToolButton {
                icon.name: "view-refresh"
                text: i18n("Refresh")
                display: PlasmaComponents.AbstractButton.IconOnly
                enabled: root.running
                onClicked: root.call("Refresh")
                PlasmaComponents.ToolTip.text: text
                PlasmaComponents.ToolTip.visible: hovered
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

    ColumnLayout {
        id: column
        visible: root.running
        anchors.left: parent.left
        anchors.right: parent.right
        anchors.top: parent.top
        anchors.margins: Kirigami.Units.largeSpacing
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
                        text: section.modelData.planName ? section.modelData.name + " " + section.modelData.planName : section.modelData.name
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

                ResetsRow {
                    Layout.fillWidth: true
                    visible: section.modelData.resets !== null
                    resets: section.modelData.resets
                    pendingId: root.pendingReset.providerId === section.modelData.id ? root.pendingReset.resetId : ""
                    error: root.resetError.providerId === section.modelData.id ? root.resetError.text : ""
                    onUseRequested: resetId => root.askForReset(section.modelData.id, resetId)
                    onCanceled: root.forgetReset()
                    onConfirmed: resetId => root.redeemReset(section.modelData.id, resetId)
                }
            }
        }
    }
}
