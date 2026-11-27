// The Bars style of one provider: the logo, a bar with the even-pace marker, and the percentage.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.components as PlasmaComponents
import org.kde.kirigami as Kirigami

RowLayout {
    id: bars

    required property var provider
    readonly property var widget: provider.widget ?? {}

    spacing: Kirigami.Units.smallSpacing
    opacity: provider.status === "ok" ? 1 : 0.6

    Kirigami.Icon {
        source: root.logo(bars.provider.id)
        isMask: root.logoIsMask(bars.provider.id)
        color: Kirigami.Theme.textColor
        Layout.preferredWidth: Kirigami.Units.iconSizes.small
        Layout.preferredHeight: Kirigami.Units.iconSizes.small
    }

    Item {
        Layout.preferredWidth: Kirigami.Units.gridUnit * 1.5
        Layout.preferredHeight: Math.round(Kirigami.Units.smallSpacing * 1.5)
        Layout.alignment: Qt.AlignVCenter

        Rectangle {
            anchors.fill: parent
            radius: height / 2
            color: Kirigami.Theme.textColor
            opacity: 0.2
        }

        Rectangle {
            width: parent.width * Math.max(0, Math.min(100, bars.widget.percent ?? 0)) / 100
            height: parent.height
            radius: height / 2
            color: root.severityColor(bars.widget.severity)
            visible: bars.widget.hasLimit ?? false
        }

        // The even-pace marker (setting showPaceInTaskbar).
        Rectangle {
            visible: bars.widget.pacePercent !== null && bars.widget.pacePercent !== undefined
            x: parent.width * (bars.widget.pacePercent ?? 0) / 100 - width / 2
            y: -1
            width: 2
            height: parent.height + 2
            color: Kirigami.Theme.textColor
        }
    }

    PlasmaComponents.Label {
        text: bars.widget.text ?? "–"
        font: Kirigami.Theme.smallFont
        Layout.minimumWidth: metrics.width
        horizontalAlignment: Text.AlignRight

        TextMetrics {
            id: metrics
            font: Kirigami.Theme.smallFont
            text: "100%"
        }
    }
}
