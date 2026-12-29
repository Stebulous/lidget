// The banked resets of one provider: the count, and each reset with its expiry. The widget cannot use a reset.
import QtQuick
import QtQuick.Layouts
import org.kde.plasma.components as PlasmaComponents
import org.kde.kirigami as Kirigami

ColumnLayout {
    id: row

    // A ResetsEntry of the snapshot, or null when the account has no reset.
    required property var resets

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

    Repeater {
        model: row.resets?.items ?? []
        delegate: RowLayout {
            id: item

            required property var modelData

            Layout.fillWidth: true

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
                color: item.modelData.expiringSoon ? Kirigami.Theme.neutralTextColor : Kirigami.Theme.textColor
                opacity: item.modelData.expiringSoon ? 1 : 0.7
                font: Kirigami.Theme.smallFont
            }
        }
    }
}
