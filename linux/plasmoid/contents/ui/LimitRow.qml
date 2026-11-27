// One limit in the popup: the label and the share, a bar with the even-pace marker, and the reset and pace texts.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.components as PlasmaComponents
import org.kde.kirigami as Kirigami

ColumnLayout {
    id: row

    required property var modelData

    spacing: Kirigami.Units.smallSpacing

    RowLayout {
        Layout.fillWidth: true

        PlasmaComponents.Label {
            text: row.modelData.label
            Layout.fillWidth: true
        }

        PlasmaComponents.Label {
            text: row.modelData.text
            font.bold: true
            color: row.modelData.severity === "normal" ? Kirigami.Theme.textColor : root.severityColor(row.modelData.severity)
        }
    }

    Item {
        Layout.fillWidth: true
        Layout.preferredHeight: Kirigami.Units.smallSpacing * 2

        Rectangle {
            anchors.fill: parent
            radius: height / 2
            color: Kirigami.Theme.textColor
            opacity: 0.15
        }

        Rectangle {
            width: parent.width * Math.max(0, Math.min(100, row.modelData.percent)) / 100
            height: parent.height
            radius: height / 2
            color: root.severityColor(row.modelData.severity)
        }

        Rectangle {
            visible: row.modelData.pace !== null
            x: parent.width * (row.modelData.pace?.percent ?? 0) / 100 - width / 2
            y: -2
            width: 2
            height: parent.height + 4
            color: Kirigami.Theme.textColor
        }
    }

    RowLayout {
        Layout.fillWidth: true

        PlasmaComponents.Label {
            text: row.modelData.resetText
            opacity: 0.7
            font: Kirigami.Theme.smallFont
            Layout.fillWidth: true
        }

        PlasmaComponents.Label {
            visible: row.modelData.pace !== null
            text: row.modelData.pace?.text ?? ""
            font: Kirigami.Theme.smallFont
            color: row.modelData.pace?.runsOutBeforeReset ? Kirigami.Theme.negativeTextColor : Kirigami.Theme.textColor
            opacity: row.modelData.pace?.runsOutBeforeReset ? 1 : 0.7
        }
    }
}
