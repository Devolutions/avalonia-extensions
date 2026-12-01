namespace Devolutions.AvaloniaControls.Controls;

using Avalonia.Automation.Peers;

// The inner combo box reports the field's AutomationId; this outer element, out of the control view, reports none,
// so the id identifies exactly one element even in a raw walk of the tree.
internal sealed class EditableComboBoxContainerAutomationPeer(EditableComboBox owner) : SelectingItemsControlAutomationPeer(owner)
{
    protected override string? GetAutomationIdCore() => null;
}
