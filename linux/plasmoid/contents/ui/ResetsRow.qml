// The banked resets of one provider: the count, each reset with its expiry, the confirmation of a redemption, and
// the history of the resets.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.components as PlasmaComponents
import org.kde.kirigami as Kirigami

ColumnLayout {
    id: row

    // A ResetsEntry of the snapshot, or null when the account has no reset.
    required property var resets

    // The ID of the reset that waits for the confirmation of the user, or empty. The owner holds it, because each
    // new snapshot creates this row again.
    property string pendingId: ""

    // The error of the last request that the service did not start, or empty.
    property string error: ""

    property bool historyOpen: false
    readonly property var history: resets?.history ?? []

    // The reset that waits, or null when it is gone or the user cannot use it now.
    readonly property var pending: (resets?.items ?? []).find(i => i.canUse && i.id === pendingId) ?? null

    readonly property string message: error !== "" ? error : resets?.message ?? ""

    // The user selected "Use reset" next to a reset. This only opens the confirmation.
    signal useRequested(string resetId)
    signal canceled
    // The user confirmed. Only this signal can cause a redemption.
    signal confirmed(string resetId)
    signal historyToggled

    spacing: Kirigami.Units.smallSpacing

    RowLayout {
        Layout.fillWidth: true

        PlasmaComponents.Label {
            text: i18n("Resets")
            Layout.fillWidth: true
        }

        PlasmaComponents.Label {
            text: row.resets?.text ?? ""
            font: Kirigami.Theme.smallFont
            color: row.resets?.expiringSoon ? Kirigami.Theme.neutralTextColor : Kirigami.Theme.textColor
        }
    }

    // The provider can give the count without the list.
    PlasmaComponents.Label {
        visible: (row.resets?.availableCount ?? 0) > 0 && row.resets.items.length === 0
        text: i18n("The list of resets is not available now. Open the popup again in a moment.")
        opacity: 0.7
        font: Kirigami.Theme.smallFont
        wrapMode: Text.Wrap
        Layout.fillWidth: true
    }

    Repeater {
        model: row.resets?.items ?? []
        delegate: RowLayout {
            id: item

            required property var modelData

            Layout.fillWidth: true

            ColumnLayout {
                Layout.fillWidth: true
                spacing: 0

                PlasmaComponents.Label {
                    text: item.modelData.title
                    textFormat: Text.PlainText
                    elide: Text.ElideRight
                    opacity: 0.7
                    font: Kirigami.Theme.smallFont
                    Layout.fillWidth: true
                }

                PlasmaComponents.Label {
                    text: item.modelData.expiryText
                    elide: Text.ElideRight
                    color: item.modelData.expiringSoon ? Kirigami.Theme.neutralTextColor : Kirigami.Theme.textColor
                    opacity: item.modelData.expiringSoon ? 1 : 0.7
                    font: Kirigami.Theme.smallFont
                    Layout.fillWidth: true
                }
            }

            PlasmaComponents.Button {
                objectName: "useButton"
                visible: item.modelData.canUse === true
                enabled: row.pending === null
                text: i18n("Use reset")
                Accessible.name: item.modelData.question ?? text
                onClicked: row.useRequested(item.modelData.id)
            }
        }
    }

    Loader {
        Layout.fillWidth: true
        Layout.topMargin: Kirigami.Units.smallSpacing
        active: row.pending !== null
        visible: active
        sourceComponent: Rectangle {
            objectName: "confirmation"
            implicitHeight: confirmation.implicitHeight + Kirigami.Units.largeSpacing * 2
            radius: Kirigami.Units.cornerRadius
            color: Kirigami.ColorUtils.linearInterpolation(Kirigami.Theme.backgroundColor, Kirigami.Theme.textColor, 0.08)

            ColumnLayout {
                id: confirmation
                anchors.left: parent.left
                anchors.right: parent.right
                anchors.top: parent.top
                anchors.margins: Kirigami.Units.largeSpacing
                spacing: Kirigami.Units.smallSpacing

                PlasmaComponents.Label {
                    text: row.pending?.question ?? ""
                    textFormat: Text.PlainText
                    font.bold: true
                    wrapMode: Text.Wrap
                    Layout.fillWidth: true
                }

                PlasmaComponents.Label {
                    text: row.pending?.expiryText ?? ""
                    opacity: 0.7
                    font: Kirigami.Theme.smallFont
                    wrapMode: Text.Wrap
                    Layout.fillWidth: true
                }

                PlasmaComponents.Label {
                    text: i18n("Now: %1", row.resets?.usageText ?? "")
                    textFormat: Text.PlainText
                    opacity: 0.7
                    font: Kirigami.Theme.smallFont
                    wrapMode: Text.Wrap
                    Layout.fillWidth: true
                }

                PlasmaComponents.Label {
                    text: i18n("This uses one banked reset. You cannot undo it.")
                    wrapMode: Text.Wrap
                    Layout.fillWidth: true
                }

                RowLayout {
                    Layout.alignment: Qt.AlignRight

                    // Cancel has the focus, so that the Enter key does not use the reset.
                    PlasmaComponents.Button {
                        objectName: "cancelButton"
                        text: i18n("Cancel")
                        Component.onCompleted: forceActiveFocus()
                        Keys.onReturnPressed: clicked()
                        Keys.onEnterPressed: clicked()
                        onClicked: row.canceled()
                    }

                    PlasmaComponents.Button {
                        objectName: "confirmButton"
                        text: i18n("Use reset")
                        icon.name: "dialog-ok-apply"
                        onClicked: row.confirmed(row.pending.id)
                    }
                }
            }
        }
    }

    PlasmaComponents.Label {
        objectName: "progress"
        visible: row.resets?.isRedeeming === true
        text: i18n("Using the reset…")
        Layout.fillWidth: true
    }

    PlasmaComponents.Label {
        objectName: "message"
        visible: row.message !== ""
        text: row.message
        textFormat: Text.PlainText
        wrapMode: Text.Wrap
        Layout.fillWidth: true
    }

    PlasmaComponents.ToolButton {
        objectName: "historyButton"
        visible: row.history.length > 0
        text: row.historyOpen ? i18n("Hide the reset history") : i18n("Show the reset history")
        icon.name: row.historyOpen ? "arrow-up" : "arrow-down"
        font: Kirigami.Theme.smallFont
        onClicked: row.historyToggled()
    }

    Repeater {
        model: row.historyOpen ? row.history : []
        delegate: RowLayout {
            id: event

            required property var modelData

            Layout.fillWidth: true

            PlasmaComponents.Label {
                text: event.modelData.text + " · " + event.modelData.title
                textFormat: Text.PlainText
                elide: Text.ElideRight
                font: Kirigami.Theme.smallFont
                Layout.fillWidth: true
            }

            PlasmaComponents.Label {
                text: event.modelData.timeText
                opacity: 0.7
                font: Kirigami.Theme.smallFont
            }
        }
    }
}
