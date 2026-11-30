namespace Devolutions.AvaloniaControls.Controls;

using Avalonia.Automation.Peers;

internal sealed class ClosableTagAutomationPeer(ClosableTag owner) : ContentControlAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    // ContentControlAutomationPeer leaves its control out of the tree; these are what the user interacts with.
    protected override bool IsContentElementCore() => true;

    protected override bool IsControlElementCore() => true;

    protected override string? GetNameCore()
    {
        owner.EnsureCloseButtonNamed();
        return AccessibleContentText.Get(owner);
    }

    // The tag's text is already its name, so its text elements are left out; its buttons and any other content stay.
    protected override IReadOnlyList<AutomationPeer>? GetChildrenCore()
    {
        owner.EnsureCloseButtonNamed();
        List<AutomationPeer> children = [];
        foreach (AutomationPeer child in base.GetChildrenCore() ?? [])
        {
            AddNonText(child, children);
        }

        return children;
    }

    private static void AddNonText(AutomationPeer peer, List<AutomationPeer> into)
    {
        if (peer.GetAutomationControlType() == AutomationControlType.Text)
        {
            return;
        }

        if (peer.IsControlElement())
        {
            into.Add(peer);
            return;
        }

        foreach (AutomationPeer child in peer.GetChildren())
        {
            AddNonText(child, into);
        }
    }
}
