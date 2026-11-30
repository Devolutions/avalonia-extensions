namespace Devolutions.AvaloniaControls.Tests;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Devolutions.AvaloniaControls.AttachedProperties;
using Devolutions.AvaloniaControls.Controls;
using SampleApp;
using SampleApp.DemoPages;
using SampleApp.ViewModels;
using Xunit;

/// <summary>
///   With <see cref="ComboBoxDropDownWidth.FitWidestItemProperty" /> on, a virtualized drop-down keeps the width of
///   its widest item while it scrolls, instead of following the rows on screen.
/// </summary>
/// <remarks>
///   The drop-down's width is read from its items panel, which the theme stretches across the drop-down. "The widest
///   item" is the width the same drop-down reaches with the property off once its longest item (the last one) is on
///   screen, so it is the same row, theme and template either way.
/// </remarks>
[Collection("StylesTest")]
public class ComboBoxDropDownWidthTests
{
    /// <summary>Layout rounding; a long item cut off would be tens of pixels short.</summary>
    private const double Tolerance = 1.0;

    /// <summary>The bottom of the long-items examples is several hundred pixels wider than the top.</summary>
    private const double ClearlyWider = 100;

    public enum DemoTheme
    {
        DevExpress,
        MacOs,
        Linux,
    }

    public enum DemoPage
    {
        ComboBox,
        GroupedComboBox,
        EditableComboBox,
        MultiComboBox,
    }


    private static IReadOnlyList<string> LongLastItem(int count, int longLength) =>
        Enumerable.Range(1, count).Select(i => i == count ? $"Item {i:000} - {new string('W', longLength)}" : $"Item {i:000}").ToList();

    [AvaloniaTheory]
    [MemberData(nameof(DemoCases))]
    public void Demo_example_keeps_the_widest_item_width_while_scrolling(DemoTheme theme, DemoPage page)
    {
        Window window = ShowWindow(theme, CreateDemoPage(page));
        try
        {
            SelectingItemsControl combo = FindLongItemsExample(window);
            Assert.True(ComboBoxDropDownWidth.GetFitWidestItem(combo), "The SampleApp example should turn the property on.");

            // Off: the drop-down follows the rows on screen, as before.
            ComboBoxDropDownWidth.SetFitWidestItem(combo, false);
            SetDropDownOpen(combo, true);
            double offAtTop = DropDownWidth(combo);
            double widest = ScrollAndMeasure(combo, 1.0);
            SetDropDownOpen(combo, false);
            Assert.True(widest > offAtTop + ClearlyWider,
                $"With the property off the drop-down should still widen at the bottom ({offAtTop} -> {widest}).");

            // On: the widest item's width from the start, at every scroll position, and again after reopening.
            ComboBoxDropDownWidth.SetFitWidestItem(combo, true);
            SetDropDownOpen(combo, true);
            double onWidth = DropDownWidth(combo);
            if (combo is EditableComboBox editable)
            {
                // Capped by MaxDropDownWidth: the long item no longer fits either way. With the property on the list
                // fills the drop-down up to that limit, where a row trimming itself can stop a few pixels short of it.
                Assert.True(onWidth >= widest - Tolerance, $"The drop-down should be at least {widest} wide, not {onWidth}.");
                AssertWithinMaxDropDownWidth(editable);
            }
            else
            {
                Assert.Equal(widest, onWidth, Tolerance);
            }

            for (int round = 0; round < 2; round++)
            {
                SetDropDownOpen(combo, true);
                foreach (double position in new[] { 0, 0.25, 0.5, 0.75, 1.0, 0.5, 0 })
                {
                    Assert.Equal(onWidth, ScrollAndMeasure(combo, position), Tolerance);
                }

                SetDropDownOpen(combo, false);
            }
        }
        finally
        {
            CloseWindow(window);
        }
    }

    public static TheoryData<DemoTheme, DemoPage> DemoCases()
    {
        var data = new TheoryData<DemoTheme, DemoPage>();
        foreach (DemoTheme theme in Enum.GetValues<DemoTheme>())
        {
            foreach (DemoPage page in Enum.GetValues<DemoPage>())
            {
                data.Add(theme, page);
            }
        }

        return data;
    }

    [AvaloniaTheory]
    [InlineData("strings")]
    [InlineData("DisplayMemberBinding")]
    [InlineData("ItemTemplate")]
    public void Widest_item_width_is_right_for_each_way_of_showing_items(string itemKind)
    {
        IReadOnlyList<string> names = LongLastItem(200, 40);
        var combo = new ComboBox { MinWidth = 200, HorizontalAlignment = HorizontalAlignment.Left };
        switch (itemKind)
        {
            case "strings":
                combo.ItemsSource = names;
                break;
            case "DisplayMemberBinding":
                combo.ItemsSource = names.Select(n => new NamedItem(n)).ToList();
                combo.DisplayMemberBinding = new ReflectionBinding(nameof(NamedItem.Name));
                break;
            case "ItemTemplate":
                combo.ItemsSource = names.Select(n => new NamedItem(n)).ToList();
                // A fixed-width part a text-only measurement would miss.
                combo.ItemTemplate = new FuncDataTemplate<NamedItem>((_, _) => new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new Border { Width = 60 },
                        new TextBlock { [!TextBlock.TextProperty] = new ReflectionBinding(nameof(NamedItem.Name)) },
                    },
                });
                break;
        }

        Window window = ShowWindow(DemoTheme.DevExpress, combo);
        try
        {
            double widest = WidestWithPropertyOff(combo);

            ComboBoxDropDownWidth.SetFitWidestItem(combo, true);
            SetDropDownOpen(combo, true);
            Assert.Equal(widest, DropDownWidth(combo), Tolerance);
            Assert.Equal(widest, ScrollAndMeasure(combo, 1.0), Tolerance);
            Assert.Equal(widest, ScrollAndMeasure(combo, 0), Tolerance);
        }
        finally
        {
            CloseWindow(window);
        }
    }

    [AvaloniaFact]
    public void Replaced_items_are_measured_again_on_the_next_open_including_a_narrower_list()
    {
        IReadOnlyList<string> wide = LongLastItem(200, 50);
        IReadOnlyList<string> narrow = LongLastItem(200, 10);
        var combo = new ComboBox { MinWidth = 200, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = narrow };

        Window window = ShowWindow(DemoTheme.DevExpress, combo);
        try
        {
            double narrowWidest = WidestWithPropertyOff(combo);
            combo.ItemsSource = wide;
            double wideWidest = WidestWithPropertyOff(combo);
            Assert.True(wideWidest > narrowWidest + ClearlyWider);

            ComboBoxDropDownWidth.SetFitWidestItem(combo, true);
            SetDropDownOpen(combo, true);
            Assert.Equal(wideWidest, DropDownWidth(combo), Tolerance);
            SetDropDownOpen(combo, false);

            combo.ItemsSource = narrow;
            SetDropDownOpen(combo, true);
            Assert.Equal(narrowWidest, DropDownWidth(combo), Tolerance);
            Assert.Equal(narrowWidest, ScrollAndMeasure(combo, 1.0), Tolerance);
        }
        finally
        {
            CloseWindow(window);
        }
    }

    [AvaloniaFact]
    public void An_item_added_while_closed_is_measured_on_the_next_open()
    {
        var items = new ObservableCollection<string>(LongLastItem(200, 10));
        var combo = new ComboBox { MinWidth = 200, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = items };

        Window window = ShowWindow(DemoTheme.DevExpress, combo);
        try
        {
            ComboBoxDropDownWidth.SetFitWidestItem(combo, true);
            SetDropDownOpen(combo, true);
            double before = DropDownWidth(combo);
            SetDropDownOpen(combo, false);

            items.Add("Item 201 - " + new string('W', 50));
            SetDropDownOpen(combo, true);
            double after = DropDownWidth(combo);
            Assert.True(after > before + ClearlyWider, $"The added long item should widen the drop-down ({before} -> {after}).");
            Assert.Equal(after, ScrollAndMeasure(combo, 1.0), Tolerance);
        }
        finally
        {
            CloseWindow(window);
        }
    }

    [AvaloniaFact]
    public void Item_past_the_limit_widens_the_open_drop_down_which_then_does_not_shrink_until_closed()
    {
        // Long items every 40, the longest last, as in the SampleApp examples.
        var combo = new ComboBox
        {
            MinWidth = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = SampleApp.Models.LongItemsSample.Names,
        };
        ComboBoxDropDownWidth.SetItemLimit(combo, 100);
        ComboBoxDropDownWidth.SetFitWidestItem(combo, true);

        Window window = ShowWindow(DemoTheme.DevExpress, combo);
        try
        {
            SetDropDownOpen(combo, true);
            double withinLimit = DropDownWidth(combo);
            double atLongest = ScrollAndMeasure(combo, 1.0);
            Assert.True(atLongest > withinLimit + ClearlyWider,
                $"Item 200 is past the limit, so it should widen the drop-down when it shows ({withinLimit} -> {atLongest}).");
            Assert.Equal(atLongest, ScrollAndMeasure(combo, 0.5), Tolerance);
            Assert.Equal(atLongest, ScrollAndMeasure(combo, 0), Tolerance);
            SetDropDownOpen(combo, false);

            SetDropDownOpen(combo, true);
            Assert.Equal(withinLimit, DropDownWidth(combo), Tolerance);
        }
        finally
        {
            CloseWindow(window);
        }
    }

    [AvaloniaFact]
    public void EditableComboBox_drop_down_does_not_exceed_its_MaxDropDownWidth()
    {
        const double maxDropDownWidth = 300;
        var combo = new EditableComboBox
        {
            MinWidth = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
            AllowCustomValue = false,
            MaxDropDownWidth = maxDropDownWidth,
            ItemsSource = SampleApp.Models.LongItemsSample.Names,
        };
        ComboBoxDropDownWidth.SetFitWidestItem(combo, true);

        Window window = ShowWindow(DemoTheme.DevExpress, combo);
        try
        {
            SetDropDownOpen(combo, true);
            foreach (double position in new[] { 0, 1.0, 0 })
            {
                ScrollAndMeasure(combo, position);
                AssertWithinMaxDropDownWidth(combo);
            }
        }
        finally
        {
            CloseWindow(window);
        }
    }

    /// <summary>
    ///   The drop-down stops at the EditableComboBox's MaxDropDownWidth, and its items stay inside the visible part
    ///   of the list rather than running under its right edge.
    /// </summary>
    private static void AssertWithinMaxDropDownWidth(EditableComboBox combo)
    {
        double maxDropDownWidth = combo.MaxDropDownWidth;
        Panel panel = DropDownPanel(combo);

        ItemsPresenter presenter = Assert.IsType<ItemsPresenter>(panel.GetVisualParent());
        Assert.True(panel.Bounds.Width <= presenter.Bounds.Width + Tolerance,
            $"Items panel {panel.Bounds.Width} is wider than the list's items presenter {presenter.Bounds.Width}.");

        Layoutable[] capped = panel.GetVisualAncestors().OfType<Layoutable>().Where(a => a.MaxWidth.Equals(maxDropDownWidth)).ToArray();
        Assert.NotEmpty(capped);
        Assert.All(capped, a => Assert.True(a.Bounds.Width <= maxDropDownWidth + Tolerance,
            $"{a.GetType().Name} is {a.Bounds.Width} wide, past MaxDropDownWidth {maxDropDownWidth}."));
    }

    private static Control CreateDemoPage(DemoPage page) => page switch
    {
        DemoPage.ComboBox => new ComboBoxDemo { DataContext = new ComboBoxViewModel() },
        DemoPage.GroupedComboBox => new GroupedComboBoxDemo { DataContext = new GroupedComboBoxViewModel() },
        DemoPage.EditableComboBox => new EditableComboBoxDemo { DataContext = new EditableComboBoxViewModel() },
        DemoPage.MultiComboBox => new MultiComboBoxDemo { DataContext = new MultiComboBoxViewModel() },
        _ => throw new ArgumentOutOfRangeException(nameof(page)),
    };

    /// <summary>The combo of the demo page's "Drop-down width with a few long items" example.</summary>
    private static SelectingItemsControl FindLongItemsExample(Window window)
    {
        TextBlock title = window.GetLogicalDescendants().OfType<TextBlock>().Single(t => t.Text == "Drop-down width with a few long items");
        var example = Assert.IsType<StackPanel>(title.GetLogicalParent());
        return example.Children.OfType<SelectingItemsControl>().Single();
    }

    private static Window ShowWindow(DemoTheme theme, Control content)
    {
        // The SampleApp's own theme switch, as the demo pages run under it. Reset first: a theme the app already
        // reports as current is not loaded again, and only then do templated controls find their theme here.
        App.CurrentTheme = null;
        App.SetTheme(theme switch
        {
            DemoTheme.DevExpress => new DevExpressTheme(),
            DemoTheme.MacOs => new MacOsTheme(),
            DemoTheme.Linux => new LinuxYaruTheme(),
            _ => throw new ArgumentOutOfRangeException(nameof(theme)),
        });

        // Wide enough for the longest item, and tall enough for a scrolling drop-down.
        var window = new Window { RequestedThemeVariant = ThemeVariant.Light, Width = 1400, Height = 900, Content = content };
        window.Show();
        Pump();
        return window;
    }

    private static void CloseWindow(Window window)
    {
        // Detached first, which closes a drop-down a failed assertion left open.
        window.Content = null;
        Pump();
        window.Close();
    }

    private static void Pump()
    {
        for (int i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }

        Dispatcher.UIThread.RunJobs();
    }

    private static void SetDropDownOpen(SelectingItemsControl combo, bool isOpen)
    {
        switch (combo)
        {
            case ComboBox comboBox:
                comboBox.IsDropDownOpen = isOpen;
                break;
            case EditableComboBox editable:
                editable.IsDropDownOpen = isOpen;
                break;
            case MultiComboBox multi:
                multi.SetCurrentValue(MultiComboBox.IsDropDownOpenProperty, isOpen);
                break;
        }

        Pump();
    }

    private static Panel DropDownPanel(SelectingItemsControl combo)
    {
        ItemsControl list = combo switch
        {
            EditableComboBox editable => editable.DropDownItemsControl,
            MultiComboBox multi => multi.DropDownItemsControl,
            _ => combo,
        };
        Panel panel = Assert.IsAssignableFrom<Panel>(list.ItemsPanelRoot);
        Assert.True(panel.IsAttachedToVisualTree(), "The drop-down should be open.");
        return panel;
    }

    private static double DropDownWidth(SelectingItemsControl combo) => DropDownPanel(combo).Bounds.Width;

    /// <summary>Scrolls the open drop-down to a fraction of its length (0 top, 1 bottom) and returns its width.</summary>
    private static double ScrollAndMeasure(SelectingItemsControl combo, double position)
    {
        ScrollViewer scrollViewer = Assert.IsType<ScrollViewer>(DropDownPanel(combo).FindAncestorOfType<ScrollViewer>());

        // A virtualizing panel only estimates its length until the end is realized: settle it in a few steps.
        for (int i = 0; i < 3; i++)
        {
            double scrollable = Math.Max(0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
            scrollViewer.Offset = new Vector(scrollViewer.Offset.X, scrollable * position);
            Pump();
        }

        return DropDownWidth(combo);
    }

    /// <summary>The drop-down's width with the property off and its last (longest) item on screen.</summary>
    private static double WidestWithPropertyOff(SelectingItemsControl combo)
    {
        Assert.False(ComboBoxDropDownWidth.GetFitWidestItem(combo));
        SetDropDownOpen(combo, true);
        double widest = ScrollAndMeasure(combo, 1.0);
        ScrollAndMeasure(combo, 0);
        SetDropDownOpen(combo, false);
        return widest;
    }

    private sealed record NamedItem(string Name);
}
