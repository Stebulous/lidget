// A limit bar that the Plasma style draws, so that it looks like the other bars of the theme.
// Plasma styles draw the fill in their own color, so a warning or a critical limit covers the fill with the
// severity color. A thin mark shows the even-pace point.
import QtQuick
import org.kde.plasma.components as PlasmaComponents
import org.kde.kirigami as Kirigami

Item {
    id: meterBar

    property real percent: 0
    property string severity: "normal"
    property var pacePercent: null
    property bool hasValue: true

    implicitHeight: meter.implicitHeight

    PlasmaComponents.ProgressBar {
        id: meter
        anchors.left: parent.left
        anchors.right: parent.right
        anchors.verticalCenter: parent.verticalCenter
        from: 0
        to: 100
        value: meterBar.hasValue ? Math.max(0, Math.min(100, meterBar.percent)) : 0

        Rectangle {
            z: 1
            visible: meterBar.hasValue && meterBar.severity !== "normal"
            x: meter.contentItem.x
            y: meter.contentItem.y
            width: meter.contentItem.width * meter.position
            height: meter.contentItem.height
            radius: height / 2
            color: root.severityColor(meterBar.severity)
        }
    }

    Rectangle {
        visible: meterBar.pacePercent !== null && meterBar.pacePercent !== undefined
        x: meterBar.width * (meterBar.pacePercent ?? 0) / 100 - width / 2
        anchors.verticalCenter: parent.verticalCenter
        width: 2
        height: meter.contentItem.height + 4
        radius: 1
        color: Kirigami.Theme.textColor
    }
}
