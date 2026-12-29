// The usage history of the last 24 hours or 7 days. The service makes the points (HistoryDocument), with the time
// from 0 to 1 and the percentage in the display mode, so this file only draws them.
import QtQuick
import QtQuick.Controls as QQC2
import QtQuick.Layouts
import QtQuick.Shapes
import org.kde.plasma.components as PlasmaComponents
import org.kde.kirigami as Kirigami

ColumnLayout {
    id: chart

    // A HistoryDocument, or null before the first answer of the service.
    property var history: null
    property string range: "day"

    readonly property var series: history?.series ?? []
    readonly property bool hasData: series.length > 0
    readonly property bool dark: Kirigami.ColorUtils.brightnessForColor(Kirigami.Theme.backgroundColor) === Kirigami.ColorUtils.Dark

    signal rangeRequested(string range)

    spacing: Kirigami.Units.smallSpacing

    function seriesColor(providerId) {
        switch (providerId) {
        case "claude":
            return "#d97757";
        case "codex":
            return dark ? "#7fb4ff" : "#1f6feb";
        default:
            return Kirigami.Theme.textColor;
        }
    }

    RowLayout {
        Layout.fillWidth: true

        Kirigami.Heading {
            level: 3
            text: i18n("History")
        }

        PlasmaComponents.Label {
            text: chart.history?.valueCaption ?? ""
            opacity: 0.7
            font: Kirigami.Theme.smallFont
            Layout.fillWidth: true
        }

        QQC2.ButtonGroup {
            id: ranges
        }

        Repeater {
            model: [
                { range: "day", text: i18n("24 h"), name: i18n("Last 24 hours") },
                { range: "week", text: i18n("7 d"), name: i18n("Last 7 days") },
            ]
            delegate: PlasmaComponents.ToolButton {
                required property var modelData

                objectName: "range-" + modelData.range
                text: modelData.text
                font: Kirigami.Theme.smallFont
                checkable: true
                checked: chart.range === modelData.range
                QQC2.ButtonGroup.group: ranges
                Accessible.name: modelData.name
                onClicked: chart.rangeRequested(modelData.range)
            }
        }
    }

    Item {
        Layout.fillWidth: true
        Layout.preferredHeight: Kirigami.Units.gridUnit * 7

        PlasmaComponents.Label {
            anchors.centerIn: parent
            visible: chart.history !== null && !chart.hasData
            text: i18n("History appears after a few refreshes.")
            opacity: 0.7
            font: Kirigami.Theme.smallFont
        }

        Item {
            id: plot

            visible: chart.hasData
            anchors.fill: parent
            anchors.topMargin: percentMetrics.height / 2
            anchors.rightMargin: percentMetrics.width + Kirigami.Units.smallSpacing
            anchors.bottomMargin: percentMetrics.height + Kirigami.Units.smallSpacing

            function at(point) {
                return Qt.point(point[0] * width, (1 - point[1] / 100) * height);
            }

            TextMetrics {
                id: percentMetrics
                font: Kirigami.Theme.smallFont
                text: "100%"
            }

            Repeater {
                model: [100, 50, 0]
                delegate: Item {
                    id: level

                    required property int modelData

                    width: plot.width
                    y: (1 - modelData / 100) * plot.height

                    Rectangle {
                        width: parent.width
                        height: 1
                        color: Kirigami.Theme.textColor
                        opacity: 0.15
                    }

                    PlasmaComponents.Label {
                        anchors.left: parent.right
                        anchors.leftMargin: Kirigami.Units.smallSpacing
                        anchors.verticalCenter: parent.top
                        text: level.modelData + "%"
                        opacity: 0.7
                        font: Kirigami.Theme.smallFont
                    }
                }
            }

            Repeater {
                model: chart.history?.ticks ?? []
                delegate: PlasmaComponents.Label {
                    required property var modelData

                    // A label at an end of the axis stays inside the plot.
                    x: Math.max(0, Math.min(plot.width - width, modelData.x * plot.width - width / 2))
                    y: plot.height + Kirigami.Units.smallSpacing
                    text: modelData.text
                    opacity: 0.7
                    font: Kirigami.Theme.smallFont
                }
            }

            Repeater {
                model: chart.series
                delegate: Item {
                    id: line

                    required property var modelData
                    readonly property color color: chart.seriesColor(modelData.providerId)

                    anchors.fill: parent

                    Shape {
                        anchors.fill: parent
                        preferredRendererType: Shape.CurveRenderer

                        ShapePath {
                            strokeColor: line.color
                            strokeWidth: 1.5
                            fillColor: "transparent"
                            joinStyle: ShapePath.MiterJoin
                            strokeStyle: line.modelData.dashed ? ShapePath.DashLine : ShapePath.SolidLine
                            dashPattern: [3, 2]

                            PathMultiline {
                                paths: line.modelData.lines.filter(l => l.length > 1).map(l => l.map(p => plot.at(p)))
                            }
                        }
                    }

                    // A line needs two readings. A reading between two gaps shows as a dot.
                    Repeater {
                        model: line.modelData.lines.filter(l => l.length === 1)
                        delegate: Rectangle {
                            required property var modelData
                            readonly property point center: plot.at(modelData[0])

                            width: 4
                            height: 4
                            radius: 2
                            x: center.x - 2
                            y: center.y - 2
                            color: line.color
                        }
                    }
                }
            }
        }
    }

    Flow {
        Layout.fillWidth: true
        spacing: Kirigami.Units.largeSpacing

        Repeater {
            model: chart.series
            delegate: Row {
                id: entry

                required property var modelData

                spacing: Kirigami.Units.smallSpacing

                // One bar for a solid line, and two short bars for a dashed line.
                Row {
                    anchors.verticalCenter: parent.verticalCenter
                    spacing: 2

                    Repeater {
                        model: entry.modelData.dashed ? 2 : 1
                        delegate: Rectangle {
                            width: entry.modelData.dashed ? 6 : 14
                            height: 2
                            color: chart.seriesColor(entry.modelData.providerId)
                        }
                    }
                }

                PlasmaComponents.Label {
                    text: entry.modelData.name
                    opacity: 0.7
                    font: Kirigami.Theme.smallFont
                }
            }
        }
    }
}
