// The Bars style of one provider: the logo, a themed bar with the even-pace marker, and the percentage.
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

        ResetDot {
            anchors.right: parent.right
            anchors.top: parent.top
            anchors.margins: -2
            dot: bars.provider.resetDot ?? "none"
        }
    }

    MeterBar {
        Layout.preferredWidth: Kirigami.Units.gridUnit * 1.5
        Layout.alignment: Qt.AlignVCenter
        hasValue: bars.widget.hasLimit ?? false
        percent: bars.widget.percent ?? 0
        severity: bars.widget.severity ?? "normal"
        pacePercent: bars.widget.pacePercent ?? null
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
