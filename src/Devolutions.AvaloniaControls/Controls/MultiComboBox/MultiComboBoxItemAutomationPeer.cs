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

    // A row stands for its DataContext in the field's selection, as when the user checks it.
    public void Select()
    {
        this.EnsureEnabled();
        this.Field?.SelectOnlyFromAutomation(this.owner.DataContext);
    }

    public void AddToSelection()
    {
        this.EnsureEnabled();
        this.Field?.SetSelectedFromAutomation(this.owner.DataContext, true);
    }

    public void RemoveFromSelection()
    {
        this.EnsureEnabled();
        this.Field?.SetSelectedFromAutomation(this.owner.DataContext, false);
    }

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    // ContentControlAutomationPeer leaves its control out of the tree; these are what the user interacts with.
    protected override bool IsContentElementCore() => true;

    protected override bool IsControlElementCore() => true;

    protected override string? GetNameCore() => AccessibleContentText.Get(this.owner);
}
