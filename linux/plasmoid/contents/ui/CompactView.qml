// The panel item: one Bars or Rings item for each provider (decision L6). A click opens the popup.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.plasmoid
import org.kde.kirigami as Kirigami

MouseArea {
    id: compact

    readonly property bool vertical: Plasmoid.formFactor === 3 // PlasmaCore.Types.Vertical

    Layout.minimumWidth: vertical ? -1 : content.implicitWidth + Kirigami.Units.smallSpacing * 2
    Layout.preferredWidth: Layout.minimumWidth
    Layout.minimumHeight: vertical ? content.implicitHeight + Kirigami.Units.smallSpacing * 2 : -1
    Layout.preferredHeight: Layout.minimumHeight

    hoverEnabled: true
    onClicked: root.expanded = !root.expanded

    GridLayout {
        id: content
        anchors.centerIn: parent
        flow: compact.vertical ? GridLayout.TopToBottom : GridLayout.LeftToRight
        columnSpacing: Kirigami.Units.largeSpacing
        rowSpacing: Kirigami.Units.smallSpacing

        // Not running, or no provider: a dim logo.
        Kirigami.Icon {
            visible: !root.running || root.providers.length === 0
            source: Plasmoid.icon
            opacity: root.running ? 1 : 0.4
            Layout.preferredWidth: Kirigami.Units.iconSizes.small
            Layout.preferredHeight: Kirigami.Units.iconSizes.small
        }

        Repeater {
            model: root.running ? root.providers : []
            delegate: Loader {
                required property var modelData
                sourceComponent: root.rings ? ringsItem : barsItem

                Component {
                    id: barsItem
                    ProviderBars {
                        provider: modelData
                    }
                }

                Component {
                    id: ringsItem
                    ProviderRings {
                        provider: modelData
                        size: Math.min(compact.height - 2, Kirigami.Units.iconSizes.medium)
                    }
                }
            }
        }
    }
}
