namespace Devolutions.AvaloniaControls.AttachedProperties;

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Generators;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Controls;

/// <summary>
///   Sizes a combo drop-down to its widest item instead of the rows on screen.
/// </summary>
/// <remarks>
///   <para>
///     A virtualized drop-down only builds the rows on screen and sizes itself to the widest of them, so it
///     widens as long items scroll into view and narrows again when they leave. With
///     <see cref="FitWidestItemProperty" /> on, the first <see cref="ItemLimitProperty" /> items are measured
///     the first time the drop-down opens, and the widest becomes the minimum width of the drop-down's items
///     panel. It never exceeds the width the drop-down allows (such as EditableComboBox's MaxDropDownWidth).
///   </para>
///   <para>
///     Works on <see cref="ComboBox" /> (including <see cref="GroupedComboBox" />), <see cref="EditableComboBox" />
///     and <see cref="MultiComboBox" />. The measured width is kept until the items, the item template, the item
///     container theme, the display member binding, the item limit, the font or EditableComboBox's MaxDropDownWidth
///     change; it is then measured again on the next open. Changes while the drop-down is open wait for the next open, and property changes inside
///     an item are not tracked.
///   </para>
///   <para>
///     The items panel's own MinWidth and MaxWidth are kept: the drop-down is never narrower than the first or wider
///     than the second, and turning the property off takes back only the width it set.
///   </para>
///   <para>
///     Items past the limit are not measured up front: the drop-down still widens when one of them scrolls into
///     view, but it does not shrink back until it closes. A panel that is not virtualized already builds every
///     row, so nothing is measured for it.
///   </para>
/// </remarks>
public static class ComboBoxDropDownWidth
{
    public static readonly AttachedProperty<bool> FitWidestItemProperty =
        AvaloniaProperty.RegisterAttached<SelectingItemsControl, bool>("FitWidestItem", typeof(ComboBoxDropDownWidth));

    public static readonly AttachedProperty<int> ItemLimitProperty =
        AvaloniaProperty.RegisterAttached<SelectingItemsControl, int>("ItemLimit", typeof(ComboBoxDropDownWidth), 1000);

    private static readonly AttachedProperty<Tracker?> TrackerProperty =
        AvaloniaProperty.RegisterAttached<SelectingItemsControl, Tracker?>("Tracker", typeof(ComboBoxDropDownWidth));

    static ComboBoxDropDownWidth()
    {
        FitWidestItemProperty.Changed.AddClassHandler<SelectingItemsControl>(static (control, e) =>
        {
            control.GetValue(TrackerProperty)?.Dispose();
            control.SetValue(TrackerProperty, e.NewValue is true ? Tracker.Create(control) : null);
        });
    }

    public static bool GetFitWidestItem(SelectingItemsControl element) => element.GetValue(FitWidestItemProperty);

    public static void SetFitWidestItem(SelectingItemsControl element, bool value) => element.SetValue(FitWidestItemProperty, value);

    public static int GetItemLimit(SelectingItemsControl element) => element.GetValue(ItemLimitProperty);

    public static void SetItemLimit(SelectingItemsControl element, int value) => element.SetValue(ItemLimitProperty, value);

    private sealed class Tracker : IDisposable
    {
        private readonly SelectingItemsControl owner;

        // The list shown in the drop-down: the owner itself for a ComboBox, an inner list for the composite controls.
        private readonly ItemsControl list;

        // EditableComboBox filters its inner list by the typed text, so its own items are the full list.
        // MultiComboBox clears its filter on open, so its inner list is the full list, group headers included.
        private readonly bool measureOwnerItems;

        // EditableComboBox rows show their value through a SearchHighlightTextBlock, which only reads it once on
        // screen. Putting a row on screen makes measuring it about three times slower, so only rows that need it are.
        private readonly bool measureRowsOnScreen;

        private readonly IDisposable openSubscription;

        private Panel? panel;

        // The width set on the panel, above its own MinWidth, so that it can be taken back without touching that value.
        private IDisposable? minWidthOverride;

        private double appliedWidth = double.NaN;

        private bool isStale = true;

        private bool measureOnThisOpen;

        private double measuredWidth;

        private double widestWhileOpen;

        // openSource carries ComboBox.IsDropDownOpenProperty: MultiComboBox shares it, and EditableComboBox binds its
        // inner ComboBox's to its own.
        private Tracker(SelectingItemsControl owner, ItemsControl list, AvaloniaObject openSource, bool measureOwnerItems, bool measureRowsOnScreen)
        {
            this.owner = owner;
            this.list = list;
            this.measureOwnerItems = measureOwnerItems;
            this.measureRowsOnScreen = measureRowsOnScreen;

            owner.PropertyChanged += this.OnOwnerPropertyChanged;
            owner.ItemsView.CollectionChanged += this.OnItemsChanged;
            this.openSubscription = openSource.GetObservable(ComboBox.IsDropDownOpenProperty).Subscribe(this.OnDropDownOpenChanged);
        }

        public static Tracker? Create(SelectingItemsControl owner) => owner switch
        {
            EditableComboBox editable => new Tracker(owner, editable.DropDownItemsControl, editable.DropDownItemsControl, measureOwnerItems: true, measureRowsOnScreen: true),
            MultiComboBox multi => new Tracker(owner, multi.DropDownItemsControl, multi, measureOwnerItems: false, measureRowsOnScreen: false),
            ComboBox comboBox => new Tracker(owner, comboBox, comboBox, measureOwnerItems: true, measureRowsOnScreen: false),
            _ => null,
        };

        public void Dispose()
        {
            this.owner.PropertyChanged -= this.OnOwnerPropertyChanged;
            this.owner.ItemsView.CollectionChanged -= this.OnItemsChanged;
            this.openSubscription.Dispose();
            this.list.ContainerPrepared -= this.OnFirstContainerPrepared;
            this.DetachPanel();
        }

        private void OnOwnerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ItemsControl.ItemsSourceProperty ||
                e.Property == ItemsControl.ItemTemplateProperty ||
                e.Property == ItemsControl.ItemContainerThemeProperty ||
                e.Property == ItemsControl.DisplayMemberBindingProperty ||
                e.Property == ItemLimitProperty ||
                e.Property == TextElement.FontFamilyProperty ||
                e.Property == TextElement.FontSizeProperty ||
                e.Property == TextElement.FontStyleProperty ||
                e.Property == TextElement.FontWeightProperty ||
                e.Property == TextElement.FontStretchProperty ||
                // Measured rows are capped at EditableComboBox's MaxDropDownWidth.
                (sender is EditableComboBox && e.Property.Name == nameof(EditableComboBox.MaxDropDownWidth)))
            {
                this.isStale = true;
            }
        }

        private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => this.isStale = true;

        private void OnDropDownOpenChanged(bool isOpen)
        {
            this.list.ContainerPrepared -= this.OnFirstContainerPrepared;
            if (this.panel is not null) this.panel.LayoutUpdated -= this.OnPanelLayoutUpdated;
            this.widestWhileOpen = 0;

            if (!isOpen) return;

            this.measureOnThisOpen = this.isStale;

            if (this.list.ItemsPanelRoot is { } itemsPanel)
            {
                this.AttachPanel(itemsPanel);
                // Applied before the drop-down's first layout, so it does not show at the old width for a frame.
                this.Apply(sampleOpenWidth: false);
            }
            else
            {
                // The drop-down's panel is created by its first layout, which also prepares the first row.
                this.list.ContainerPrepared += this.OnFirstContainerPrepared;
            }
        }

        private void OnFirstContainerPrepared(object? sender, ContainerPreparedEventArgs e)
        {
            this.list.ContainerPrepared -= this.OnFirstContainerPrepared;
            if (this.list.ItemsPanelRoot is { } itemsPanel)
            {
                // This runs inside the panel's measure: apply once the layout is done.
                this.AttachPanel(itemsPanel);
            }
        }

        private void AttachPanel(Panel itemsPanel)
        {
            if (!ReferenceEquals(this.panel, itemsPanel))
            {
                this.DetachPanel();
                this.panel = itemsPanel;
            }

            itemsPanel.LayoutUpdated += this.OnPanelLayoutUpdated;
        }

        private void DetachPanel()
        {
            if (this.panel is null) return;

            this.panel.LayoutUpdated -= this.OnPanelLayoutUpdated;
            this.minWidthOverride?.Dispose();
            this.minWidthOverride = null;
            this.appliedWidth = double.NaN;
            this.panel = null;
        }

        private void OnPanelLayoutUpdated(object? sender, EventArgs e) => this.Apply(sampleOpenWidth: true);

        private void Apply(bool sampleOpenWidth)
        {
            // A panel that is not virtualized builds every row, so it is already as wide as its widest item.
            if (this.panel is not VirtualizingPanel virtualizingPanel) return;

            if (this.measureOnThisOpen)
            {
                this.measureOnThisOpen = false;
                this.isStale = false;
                this.measuredWidth = this.MeasureWidestItem();
            }

            // MinWidth leaves out the panel's margins; its desired size and the width it is offered include them.
            Thickness margin = virtualizingPanel.Margin;

            // A panel waiting to be measured still reports its size from before (such as the last time it was open).
            if (sampleOpenWidth && virtualizingPanel.IsMeasureValid)
            {
                // The panel's desired width includes its MinWidth, so it only grows while the drop-down is open:
                // a long item past the limit widens it, and it does not narrow again when that item scrolls away.
                this.widestWhileOpen = Math.Max(this.widestWhileOpen, virtualizingPanel.DesiredSize.Width - margin.Left - margin.Right);
            }

            // The width the panel is offered: what is left once the drop-down's own limits (such as
            // EditableComboBox's MaxDropDownWidth) and chrome are taken off. Wider would be cut off.
            double offered = LayoutInformation.GetPreviousMeasureConstraint(virtualizingPanel)?.Width ?? double.PositiveInfinity;
            double available = Math.Max(0, offered - margin.Left - margin.Right);
            double width = Math.Min(Math.Max(this.measuredWidth, this.widestWhileOpen), available);

            // Never past the panel's own MaxWidth, which a MinWidth would otherwise win over.
            width = Math.Min(width, virtualizingPanel.MaxWidth);

            // Never under the panel's own MinWidth (local, styled or bound), which stays underneath untouched.
            Optional<double> ownMinWidth = virtualizingPanel.GetBaseValue(Layoutable.MinWidthProperty);
            if (ownMinWidth.HasValue)
            {
                width = Math.Max(width, ownMinWidth.Value);
            }

            if (!width.Equals(this.appliedWidth))
            {
                this.appliedWidth = width;
                this.minWidthOverride?.Dispose();
                this.minWidthOverride = virtualizingPanel.SetValue(Layoutable.MinWidthProperty, width, BindingPriority.Animation);
            }
        }

        /// <summary>
        ///   Fills one real row from the list's own container generator with each of the first items in turn, and
        ///   returns the widest. One row per kind of container (such as group headers) is reused for every item; a
        ///   container that must not be recycled (a null recycle key) gets a row of its own.
        /// </summary>
        private double MeasureWidestItem()
        {
            ItemsSourceView items = this.measureOwnerItems ? this.owner.ItemsView : this.list.ItemsView;
            int count = Math.Min(items.Count, this.owner.GetValue(ItemLimitProperty));
            if (count <= 0) return 0;

            var generator = this.list.ItemContainerGenerator;
            var rows = new Dictionary<object, Control>();

            // A row that needs to be on screen to show its value is put in the visual tree for as long as it is
            // measured. Nothing is laid out or drawn in between: it is gone before this method returns.
            AdornerLayer? host = this.measureRowsOnScreen ? AdornerLayer.GetAdornerLayer(this.owner) : null;
            double widest = 0;

            try
            {
                for (int index = 0; index < count; ++index)
                {
                    object? item = items[index];

                    if (!generator.NeedsContainer(item, index, out object? recycleKey))
                    {
                        // An item that is its own container (a ComboBoxItem declared in XAML) is measured as it is,
                        // off screen, under the list it already belongs to.
                        if (item is Control ownContainer) widest = Math.Max(widest, this.MeasureOwnContainer(ownContainer));
                        continue;
                    }

                    // An item that is itself a control and is on screen, even hidden, sits in one of the panel's rows:
                    // it cannot be shown in a second row, so that row is measured where it is.
                    if (item is Visual shown && shown.GetVisualParent() is not null)
                    {
                        if (this.list.ContainerFromItem(item) is { } onScreen) widest = Math.Max(widest, MeasureUnbounded(onScreen));
                        continue;
                    }

                    if (recycleKey is null)
                    {
                        Control single = this.CreateRow(generator, item, index, recycleKey: null, host);
                        try
                        {
                            widest = Math.Max(widest, MeasureUnbounded(single));
                        }
                        finally
                        {
                            RemoveRow(generator, single, host);
                        }

                        continue;
                    }

                    if (rows.TryGetValue(recycleKey, out Control? row))
                    {
                        // Preparing only fills what is unset, so clear the row first, as the panel does when it recycles one.
                        generator.ClearItemContainer(row);
                        generator.PrepareItemContainer(row, item, index);
                    }
                    else
                    {
                        row = this.CreateRow(generator, item, index, recycleKey, host);
                        rows.Add(recycleKey, row);
                    }

                    widest = Math.Max(widest, MeasureUnbounded(row));
                }
            }
            finally
            {
                foreach (Control row in rows.Values)
                {
                    RemoveRow(generator, row, host);
                }
            }

            return widest;
        }

        private Control CreateRow(ItemContainerGenerator generator, object? item, int index, object? recycleKey, AdornerLayer? host)
        {
            Control row = generator.CreateContainer(item, index, recycleKey);
            generator.PrepareItemContainer(row, item, index);

            // Under the list, so the row gets the same styles, resources and templates as the rows on screen.
            // Set before the row joins the host, which then leaves the row's logical parent alone.
            ((ISetLogicalParent)row).SetParent(this.list);
            host?.Children.Add(row);
            return row;
        }

        private static void RemoveRow(ItemContainerGenerator generator, Control row, AdornerLayer? host)
        {
            host?.Children.Remove(row);
            generator.ClearItemContainer(row);
            ((ISetLogicalParent)row).SetParent(null);
        }

        private double MeasureOwnContainer(Control container)
        {
            // Once shown and scrolled away, the panel keeps such a container, hidden, until it shows it again. It is
            // shown for as long as it is measured, and hidden again the way the panel hides it.
            bool hiddenByPanel = !container.IsVisible && container.GetVisualParent() is not null;
            if (hiddenByPanel) container.SetCurrentValue(Visual.IsVisibleProperty, true);

            // One given through ItemsSource only joins the list once shown. Until then it is put under the list for as
            // long as it is measured, so it gets the same styles, resources and templates as the rows on screen.
            bool parentedHere = container.Parent is null;
            if (parentedHere) ((ISetLogicalParent)container).SetParent(this.list);

            // One never shown has not been given the list's ItemContainerTheme yet: the list gives it the first time
            // it shows it, unless it has a theme of its own. It wears it for as long as it is measured.
            IDisposable? itemContainerTheme = null;
            if (!container.IsSet(StyledElement.ThemeProperty) &&
                this.list.ItemContainerTheme is { } theme &&
                theme.TargetType?.IsAssignableFrom(container.StyleKey) == true)
            {
                itemContainerTheme = container.SetValue(StyledElement.ThemeProperty, theme, BindingPriority.Animation);
            }

            try
            {
                return MeasureUnbounded(container);
            }
            finally
            {
                itemContainerTheme?.Dispose();
                if (parentedHere) ((ISetLogicalParent)container).SetParent(null);
                if (hiddenByPanel) container.SetCurrentValue(Visual.IsVisibleProperty, false);
            }
        }

        private static double MeasureUnbounded(Layoutable row)
        {
            // A new item only invalidates the row's presenter: every level above would answer with the previous
            // item's size.
            row.InvalidateMeasure();
            foreach (Visual descendant in row.GetVisualDescendants())
            {
                (descendant as Layoutable)?.InvalidateMeasure();
            }

            row.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return row.DesiredSize.Width;
        }
    }
}
