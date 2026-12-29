// The mark for a banked reset, on the top right corner of a provider logo in the panel.
import QtQuick
import org.kde.kirigami as Kirigami

Rectangle {
    // The resetDot of a provider in the snapshot: "none", "available", or "expiringSoon".
    property string dot: "none"

    visible: dot === "available" || dot === "expiringSoon"
    width: Math.max(5, Math.round(Kirigami.Units.iconSizes.small / 3))
    height: width
    radius: width / 2
    color: dot === "expiringSoon" ? Kirigami.Theme.neutralTextColor : Kirigami.Theme.highlightColor
    border.width: 1
    border.color: Kirigami.Theme.backgroundColor
}
