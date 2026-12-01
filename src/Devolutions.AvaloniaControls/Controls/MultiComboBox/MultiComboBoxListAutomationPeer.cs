namespace Devolutions.AvaloniaControls.Controls;

using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;

// The drop-down's items track their own IsSelected, not the list's selection model.
internal sealed class MultiComboBoxListAutomationPeer(ItemsControl owner, MultiComboBox field) : ItemsControlAutomationPeer(owner), ISelectionProvider
{
    public bool CanSelectMultiple => true;

    public bool IsSelectionRequired => false;

    // The field's selection, so rows scrolled out of the virtualized list are still reported, with the same peers.
    public IReadOnlyList<AutomationPeer> GetSelection() => ((ISelectionProvider)CreatePeerForElement(field)).GetSelection();
}
