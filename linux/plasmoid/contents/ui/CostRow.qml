// The cost estimates of one provider for today, 7 days, and 30 days.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.components as PlasmaComponents
import org.kde.kirigami as Kirigami

ColumnLayout {
    id: row

    // A CostsEntry of the snapshot, or null when there is no estimate.
    required property var costs

    spacing: Kirigami.Units.smallSpacing

    RowLayout {
        Layout.fillWidth: true
        spacing: Kirigami.Units.smallSpacing
        uniformCellSizes: true

        Repeater {
            model: [
                { label: i18n("Today"), value: row.costs?.today ?? "" },
                { label: i18n("7 days"), value: row.costs?.last7Days ?? "" },
                { label: i18n("30 days"), value: row.costs?.last30Days ?? "" },
            ]
            delegate: Rectangle {
                id: tile

                required property var modelData

                Layout.fillWidth: true
                implicitHeight: texts.implicitHeight + Kirigami.Units.smallSpacing * 2
                radius: Kirigami.Units.cornerRadius
                color: Qt.alpha(Kirigami.Theme.textColor, 0.06)

                ColumnLayout {
                    id: texts
                    anchors.left: parent.left
                    anchors.right: parent.right
                    anchors.verticalCenter: parent.verticalCenter
                    anchors.margins: Kirigami.Units.smallSpacing * 2
                    spacing: 0

                    PlasmaComponents.Label {
                        text: tile.modelData.label
                        opacity: 0.7
                        font: Kirigami.Theme.smallFont
                    }

                    PlasmaComponents.Label {
                        text: tile.modelData.value
                        font.bold: true
                    }
                }
            }
        }
    }

    PlasmaComponents.Label {
        text: row.costs?.note ?? ""
        textFormat: Text.PlainText
        opacity: 0.7
        font: Kirigami.Theme.smallFont
        wrapMode: Text.Wrap
        Layout.fillWidth: true
    }
}
