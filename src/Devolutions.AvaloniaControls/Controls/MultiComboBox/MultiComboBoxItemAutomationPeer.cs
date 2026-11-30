namespace Devolutions.AvaloniaControls.Controls;

using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.LogicalTree;

// ListItemAutomationPeer reads ListBoxItem.IsSelected, a different property, so it reports every item as unselected.
internal sealed class MultiComboBoxItemAutomationPeer : ContentControlAutomationPeer, ISelectionItemProvider
{
    private readonly MultiComboBoxItem owner;

    public MultiComboBoxItemAutomationPeer(MultiComboBoxItem owner)
        : base(owner)
    {
        this.owner = owner;
        owner.PropertyChanged += (_, e) =>
        {
            if (e.Property == MultiComboBoxItem.IsSelectedProperty)
            {
                this.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, e.OldValue, e.NewValue);
            }
        };
    }

    public bool IsSelected => this.owner.IsSelected;

    // The drop-down list the row is in; an inline item's logical parent is the field instead.
    public ISelectionProvider? SelectionContainer =>
        ItemsControl.ItemsControlFromItemContainer(this.owner) is { } list ? GetOrCreate(list).GetProvider<ISelectionProvider>() : null;

    private MultiComboBox? Field => this.owner.FindLogicalAncestorOfType<MultiComboBox>();

    public void Select()
    {
        this.EnsureEnabled();
        MultiComboBox? field = this.Field;
        field?.DeselectAll();
        this.owner.IsSelected = true;
        field?.OnSelectionChangedThroughAutomation();
    }

    public void AddToSelection()
    {
        this.EnsureEnabled();
        this.owner.IsSelected = true;
        this.Field?.OnSelectionChangedThroughAutomation();
    }

    public void RemoveFromSelection()
    {
        this.EnsureEnabled();
        this.owner.IsSelected = false;
        this.Field?.OnSelectionChangedThroughAutomation();
    }

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    // ContentControlAutomationPeer leaves its control out of the tree; these are what the user interacts with.
    protected override bool IsContentElementCore() => true;

    protected override bool IsControlElementCore() => true;

    protected override string? GetNameCore() => AccessibleContentText.Get(this.owner);
}
