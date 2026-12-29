// The Rings style of one provider (decision D66): the weekly limit in the outer ring, the session limit in the
// inner ring, and the logo in the center.
import QtQuick
import QtQuick.Shapes
import org.kde.kirigami as Kirigami

Item {
    id: rings

    required property var provider
    property real size: Kirigami.Units.iconSizes.medium
    readonly property real stroke: Math.max(2, Math.round(size / 11))

    implicitWidth: size
    implicitHeight: size
    opacity: provider.status === "ok" ? 1 : 0.6

    component Ring: Shape {
        id: ring

        property var entry: null
        property real radius: 0

        anchors.fill: parent
        preferredRendererType: Shape.CurveRenderer

        ShapePath {
            strokeColor: Qt.alpha(Kirigami.Theme.textColor, 0.2)
            strokeWidth: rings.stroke
            fillColor: "transparent"
            PathAngleArc {
                centerX: rings.width / 2
                centerY: rings.height / 2
                radiusX: ring.radius
                radiusY: ring.radius
                startAngle: 0
                sweepAngle: 360
            }
        }

        ShapePath {
            strokeColor: ring.entry ? root.severityColor(ring.entry.severity) : "transparent"
            strokeWidth: rings.stroke
            fillColor: "transparent"
            capStyle: ShapePath.RoundCap
            PathAngleArc {
                centerX: rings.width / 2
                centerY: rings.height / 2
                radiusX: ring.radius
                radiusY: ring.radius
                startAngle: -90
                sweepAngle: ring.entry ? 360 * Math.max(0, Math.min(100, ring.entry.percent)) / 100 : 0
            }
        }
    }

    Ring {
        entry: rings.provider.weeklyRing
        radius: rings.size / 2 - rings.stroke / 2
    }

    Ring {
        entry: rings.provider.sessionRing
        radius: rings.size / 2 - rings.stroke * 2
    }

    Kirigami.Icon {
        anchors.centerIn: parent
        width: rings.size - rings.stroke * 6
        height: width
        source: root.logo(rings.provider.id)
        isMask: root.logoIsMask(rings.provider.id)
        color: Kirigami.Theme.textColor
    }

    ResetDot {
        anchors.right: parent.right
        anchors.top: parent.top
        dot: rings.provider.resetDot ?? "none"
    }
}
