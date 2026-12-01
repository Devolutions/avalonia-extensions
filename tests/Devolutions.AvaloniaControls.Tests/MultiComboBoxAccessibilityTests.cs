namespace Devolutions.AvaloniaControls.Tests;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Devolutions.AvaloniaControls.Controls;
using SampleApp;

[Collection("StylesTest")]
public class MultiComboBoxAccessibilityTests
{
    private static readonly string[] Levels = ["Error", "Warning", "Info", "Debug"];

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheFieldIsANamedComboBoxThatOpens(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            Assert.Equal(AutomationControlType.ComboBox, combo.GetAutomationControlType());
            Assert.Equal("Level", combo.GetName());
            Assert.Equal("LevelPicker", combo.GetAutomationId());

            IExpandCollapseProvider expand = Assert.IsAssignableFrom<IExpandCollapseProvider>(combo);
            Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
            expand.Expand();
            Dispatcher.UIThread.RunJobs();
            Assert.True(box.IsDropDownOpen);
            Assert.Equal(ExpandCollapseState.Expanded, expand.ExpandCollapseState);
            expand.Collapse();
            Dispatcher.UIThread.RunJobs();
            Assert.False(box.IsDropDownOpen);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ItsValueIsTheSelectionAndReadOnly(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            IValueProvider value = Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(box));
            Assert.True(value.IsReadOnly);
            Assert.Equal("Error, Warning", value.Value);
            Assert.Throws<InvalidOperationException>(() => value.SetValue("Info"));

            box.SelectedItems!.Add("Info");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Error, Warning, Info", value.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void EachChipIsReadableAndItsRemoveButtonSaysWhatItRemoves(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            IReadOnlyList<AutomationPeer> chips = ControlChildren(ControlAutomationPeer.CreatePeerForElement(box));
            Assert.Equal(["Error", "Warning"], chips.Select(static chip => chip.GetName()));
            Assert.All(chips, static chip => Assert.Equal(AutomationControlType.ListItem, chip.GetAutomationControlType()));

            AutomationPeer remove = Assert.Single(ControlChildren(chips[0]));
            Assert.Equal(AutomationControlType.Button, remove.GetAutomationControlType());
            Assert.Equal("Remove Error", remove.GetName());

            Assert.IsAssignableFrom<IInvokeProvider>(remove).Invoke();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Warning"], box.SelectedItems!.Cast<string>());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheRemoveButtonsNameCanBeTranslated(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.Styles.Add(new Style(static x => x.OfType<ClosableTag>())
        {
            Setters = { new Setter(ClosableTag.RemoveTextProperty, "Retirer {0}") },
        }));

        try
        {
            AutomationPeer chip = ControlChildren(ControlAutomationPeer.CreatePeerForElement(box))[0];
            Assert.Equal("Retirer Error", ControlChildren(chip)[0].GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheFieldsRemoveItemTextNamesEveryRemoveButton(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box =>
        {
            box.RemoveItemText = "Supprimer {0}";
            box.Styles.Add(new Style(static x => x.OfType<ClosableTag>())
            {
                Setters = { new Setter(ClosableTag.RemoveTextProperty, "Retirer {0}") },
            });
        });

        try
        {
            IReadOnlyList<AutomationPeer> chips = ControlChildren(ControlAutomationPeer.CreatePeerForElement(box));
            Assert.Equal("Supprimer Error", ControlChildren(chips[0])[0].GetName());
            Assert.Equal("Supprimer Warning", ControlChildren(chips[1])[0].GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ChangingRemoveItemTextRenamesTheShownRemoveButtons(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            AutomationPeer chip = ControlChildren(ControlAutomationPeer.CreatePeerForElement(box))[0];
            Assert.Equal("Remove Error", ControlChildren(chip)[0].GetName());

            box.RemoveItemText = "Supprimer {0}";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Supprimer Error", ControlChildren(chip)[0].GetName());

            box.RemoveItemText = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Remove Error", ControlChildren(chip)[0].GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ChipsOfItemControlsAreNamedByTheItem(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box =>
        {
            box.ItemsSource = null;
            box.SelectedItems!.Clear();
            box.Items.Add(new MultiComboBoxItem { Content = "Error", IsSelected = true });
            box.Items.Add(new MultiComboBoxItem { Content = "Warning" });
        });

        try
        {
            AutomationPeer chip = Assert.Single(ControlChildren(ControlAutomationPeer.CreatePeerForElement(box)));
            Assert.Equal("Error", chip.GetName());
            Assert.Equal("Remove Error", ControlChildren(chip)[0].GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void DropDownItemsReportAndChangeTheirOwnState(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            Open(box);
            AutomationPeer list = ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<ItemsControl>().Single(static list => list.Name == "PART_ItemsList"));
            Assert.Equal(AutomationControlType.List, list.GetAutomationControlType());
            Assert.Equal("Level", list.GetName());
            ISelectionProvider selection = Assert.IsAssignableFrom<ISelectionProvider>(list);
            Assert.True(selection.CanSelectMultiple);

            IReadOnlyList<AutomationPeer> items = ControlChildren(list);
            Assert.Equal(Levels, items.Select(static item => item.GetName()));
            Assert.All(items, static item => Assert.Empty(ControlChildren(item)));
            Assert.Equal([true, true, false, false], items.Select(static item => ((ISelectionItemProvider)item).IsSelected));
            Assert.Equal(items.Take(2), selection.GetSelection());

            List<object?> changes = [];
            items[2].PropertyChanged += (_, e) =>
            {
                if (e.Property == SelectionItemPatternIdentifiers.IsSelectedProperty)
                {
                    changes.Add(e.NewValue);
                }
            };

            ((ISelectionItemProvider)items[2]).AddToSelection();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Error", "Warning", "Info"], box.SelectedItems!.Cast<string>());
            ((ISelectionItemProvider)items[0]).RemoveFromSelection();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Warning", "Info"], box.SelectedItems!.Cast<string>());
            ((ISelectionItemProvider)items[3]).Select();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Debug"], box.SelectedItems!.Cast<string>());
            Assert.Equal([true, false], changes);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void SelectAllIsAThreeStateCheckBox(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.SelectAllText = "Select all");

        try
        {
            Open(box);
            AutomationPeer selectAll = ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<MultiComboBoxSelectAllItem>().Single());
            Assert.Equal(AutomationControlType.CheckBox, selectAll.GetAutomationControlType());
            Assert.Equal("Select all", selectAll.GetName());
            Assert.Empty(ControlChildren(selectAll));

            IToggleProvider toggle = Assert.IsAssignableFrom<IToggleProvider>(selectAll);
            Assert.Equal(ToggleState.Indeterminate, toggle.ToggleState);
            toggle.Toggle();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ToggleState.On, toggle.ToggleState);
            Assert.Equal(Levels, box.SelectedItems!.Cast<string>());
            toggle.Toggle();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ToggleState.Off, toggle.ToggleState);
            Assert.Empty(box.SelectedItems!);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void GroupHeadersAreThreeStateCheckBoxes(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.GroupSelector = static item => (string)item is "Error" or "Warning" ? "Problems" : "Details");

        try
        {
            Open(box);
            MultiComboBoxGroupHeaderItem[] headers = DropDown(box).OfType<MultiComboBoxGroupHeaderItem>().ToArray();
            AutomationPeer problems = ControlAutomationPeer.CreatePeerForElement(headers.Single(static header => AutomationText(header) == "Problems"));
            AutomationPeer details = ControlAutomationPeer.CreatePeerForElement(headers.Single(static header => AutomationText(header) == "Details"));
            Assert.Equal(AutomationControlType.CheckBox, problems.GetAutomationControlType());
            Assert.Equal(ToggleState.On, ((IToggleProvider)problems).ToggleState);
            Assert.Equal(ToggleState.Off, ((IToggleProvider)details).ToggleState);

            ((IToggleProvider)details).Toggle();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Levels.Order(), box.SelectedItems!.Cast<string>().Order());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheFilterBoxIsNamedByItsText(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.ShowFilter = true);

        try
        {
            Open(box);
            TextBox filter = DropDown(box).OfType<TextBox>().Single(static box => box.Name == "PART_FilterTextBox");
            Assert.Equal("Find items", ControlAutomationPeer.CreatePeerForElement(filter).GetName());

            box.FilterText = "Search levels";
            Assert.Equal("Search levels", ControlAutomationPeer.CreatePeerForElement(filter).GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ItemsShownThroughATemplateAreNamedByWhatTheyShow(string themeName)
    {
        Level[] levels = [new("Error"), new("Warning")];
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.SelectedItems!.Clear();
            box.ItemsSource = levels;
            box.ItemTemplate = new FuncDataTemplate<Level>(static (level, _) => new TextBlock { Text = level?.Name });
            box.SelectedItems.Add(levels[0]);
        });

        try
        {
            Assert.Equal("Error", ControlChildren(ControlAutomationPeer.CreatePeerForElement(box))[0].GetName());

            Open(box);
            AutomationPeer list = ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<ItemsControl>().Single(static list => list.Name == "PART_ItemsList"));
            Assert.Equal(["Error", "Warning"], ControlChildren(list).Select(static item => item.GetName()));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheValueListsEverySelectedItemWhenChipsScrollOutOfView(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box =>
        {
            box.Width = 90;
            box.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            box.SelectedItems!.Add("Info");
            box.SelectedItems.Add("Debug");
        });

        try
        {
            Assert.True(box.GetVisualDescendants().OfType<ClosableTag>().Count() < 4);
            Assert.Equal("Error, Warning, Info, Debug", Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(box)).Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void AValueChangeAnnouncesTheNewValue(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.SelectAllText = "Select all");

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            List<(object? Old, object? New)> changes = [];
            combo.PropertyChanged += (_, e) =>
            {
                if (e.Property == ValuePatternIdentifiers.ValueProperty)
                {
                    changes.Add((e.OldValue, e.NewValue));
                }
            };

            Open(box);
            ((IToggleProvider)ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<MultiComboBoxSelectAllItem>().Single())).Toggle();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(("Error, Warning", "Error, Warning, Info, Debug"), Assert.Single(changes));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void AClosedFieldReportsItsWholeSelection(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            ISelectionProvider selection = Assert.IsAssignableFrom<ISelectionProvider>(ControlAutomationPeer.CreatePeerForElement(box));
            IReadOnlyList<AutomationPeer> selected = selection.GetSelection();
            Assert.Equal(["Error", "Warning"], selected.Select(static item => item.GetName()));
            Assert.Same(selected[0], selection.GetSelection()[0]);

            ISelectionItemProvider error = Assert.IsAssignableFrom<ISelectionItemProvider>(selected[0]);
            Assert.True(error.IsSelected);
            error.RemoveFromSelection();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Warning"], box.SelectedItems!.Cast<string>());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ASelectionChangeIsAnnouncedWhileClosed(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            int selectionChanges = 0;
            combo.PropertyChanged += (_, e) =>
            {
                if (e.Property == SelectionPatternIdentifiers.SelectionProperty)
                {
                    selectionChanges++;
                }
            };

            box.SelectedItems!.Add("Info");
            box.SelectedItems.Remove("Error");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, selectionChanges);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ItemsKeepTheirNamesWhileTheFilterHighlightsThem(string themeName)
    {
        // Data items shown by the default template, which highlights matches as inline runs.
        (Window window, MultiComboBox box) = Create(themeName, static box =>
        {
            box.ShowFilter = true;
            box.SelectedItems!.Clear();
            box.ItemsSource = new[] { new ShownLevel("Error"), new ShownLevel("Warning") };
        });

        try
        {
            Open(box);
            box.FilterValue = "rr";
            Dispatcher.UIThread.RunJobs();
            AutomationPeer list = ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<ItemsControl>().Single(static list => list.Name == "PART_ItemsList"));
            Assert.Equal(["Error"], ControlChildren(list).Select(static item => item.GetName()));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void AFieldLabelledByAnotherControlNamesItsList(string themeName)
    {
        TextBlock label = new() { Text = "Severity" };
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            AutomationProperties.SetName(box, null);
            AutomationProperties.SetLabeledBy(box, label);
        });

        try
        {
            Assert.Equal("Severity", ControlAutomationPeer.CreatePeerForElement(box).GetName());
            Open(box);
            AutomationPeer list = ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<ItemsControl>().Single(static list => list.Name == "PART_ItemsList"));
            Assert.Equal("Severity", list.GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheRemoveButtonFollowsABoundLabel(string themeName)
    {
        RenamableLevel level = new() { Name = "Error" };
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.SelectedItems!.Clear();
            box.ItemsSource = new[] { level };
            box.ItemTemplate = new FuncDataTemplate<RenamableLevel>(static (_, _) => new TextBlock { [!TextBlock.TextProperty] = new Binding(nameof(RenamableLevel.Name)) });
            box.SelectedItems.Add(level);
        });

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            AutomationPeer chip = ControlChildren(combo)[0];
            Assert.Equal("Remove Error", ControlChildren(chip)[0].GetName());
            List<object?> names = [];
            chip.PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationElementIdentifiers.NameProperty)
                {
                    names.Add(e.NewValue);
                }
            };

            level.Name = "Critical";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Critical", chip.GetName());
            Assert.Equal("Remove Critical", ControlChildren(chip)[0].GetName());
            Assert.Equal(["Critical"], names);
            Assert.Equal("Critical", Assert.IsAssignableFrom<IValueProvider>(combo).Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void HiddenTextIsLeftOutOfNames(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.SelectedItemTemplate = new FuncDataTemplate<string>(static (text, _) => new StackPanel
        {
            Children =
            {
                new TextBlock { Text = text },
                new Border { IsVisible = false, Child = new TextBlock { Text = "(default)" } },
                new TextBlock { Text = "(new)", IsVisible = false },
            },
        }));

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            Assert.Equal(["Error", "Warning"], ControlChildren(combo).Select(static chip => chip.GetName()));
            Assert.Equal("Error, Warning", Assert.IsAssignableFrom<IValueProvider>(combo).Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheValueOfItemControlsIsWhatTheirChipsShow(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box =>
        {
            box.ItemsSource = null;
            box.SelectedItems!.Clear();
            box.Items.Add(new MultiComboBoxItem { Content = "Error", IsSelected = true });
            box.SelectedItemTemplate = new FuncDataTemplate<string>(static (text, _) => new TextBlock { Text = $"Level {text}" });
        });

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            Assert.Equal("Level Error", Assert.IsAssignableFrom<IValueProvider>(combo).Value);
            Assert.Equal(["Level Error"], Assert.IsAssignableFrom<ISelectionProvider>(combo).GetSelection().Select(static item => item.GetName()));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ANullInTheSelectionIsSkipped(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.SelectedItems!.Add(null));

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            Assert.Equal(["Error", "Warning"], Assert.IsAssignableFrom<ISelectionProvider>(combo).GetSelection().Select(static item => item.GetName()));
            Assert.Equal("Error, Warning", Assert.IsAssignableFrom<IValueProvider>(combo).Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheListAnnouncesSelectionChanges(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            Open(box);
            AutomationPeer list = ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<ItemsControl>().Single(static list => list.Name == "PART_ItemsList"));
            int selectionChanges = 0;
            list.PropertyChanged += (_, e) =>
            {
                if (e.Property == SelectionPatternIdentifiers.SelectionProperty)
                {
                    selectionChanges++;
                }
            };

            box.SelectedItems!.Add("Info");
            box.SelectedItems.Remove("Error");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, selectionChanges);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ABadOrMissingRemoveTextFallsBackToTheDefault(string themeName)
    {
        SetTheme(themeName);
        TagInput input = new() { Tags = new Avalonia.Collections.AvaloniaList<string> { "urgent", "billing" } };
        ClosableTag empty = new();
        Window window = new() { Content = new StackPanel { Children = { input, empty } }, Width = 500, Height = 200 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            ClosableTag[] tags = input.GetVisualDescendants().OfType<ClosableTag>().ToArray();
            tags[0].RemoveText = "Supprimer {0";
            tags[1].RemoveText = null!;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Remove urgent", ControlChildren(ControlAutomationPeer.CreatePeerForElement(tags[0]))[0].GetName());
            Assert.Equal("Remove billing", ControlChildren(ControlAutomationPeer.CreatePeerForElement(tags[1]))[0].GetName());
            Assert.Equal("Remove", ControlChildren(ControlAutomationPeer.CreatePeerForElement(empty))[0].GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ItemsShownThroughATemplateAreReadByWhatTheyShowWhenTheirChipsScrollOutOfView(string themeName)
    {
        Level[] levels = [.. Levels.Select(static name => new Level(name))];
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.Width = 90;
            box.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            box.ItemsSource = levels;
            box.ItemTemplate = new FuncDataTemplate<Level>(static (_, _) => new TextBlock { [!TextBlock.TextProperty] = new Binding(nameof(Level.Name)) });
            box.SelectedItems!.Clear();
            foreach (Level level in levels)
            {
                box.SelectedItems.Add(level);
            }
        });

        try
        {
            Assert.True(box.GetVisualDescendants().OfType<ClosableTag>().Count() < 4);
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            Assert.Equal("Error, Warning, Info, Debug", Assert.IsAssignableFrom<IValueProvider>(combo).Value);
            Assert.Equal(Levels, Assert.IsAssignableFrom<ISelectionProvider>(combo).GetSelection().Select(static item => item.GetName()));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void SelectingOneItemNeverEmptiesTheSelectionOnTheWay(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName);

        try
        {
            List<string> changes = [];
            ((AvaloniaList<object>)box.SelectedItems!).CollectionChanged += (_, e) =>
            {
                changes.Add($"{e.Action} {string.Join(",", (e.OldItems ?? e.NewItems)?.Cast<object>() ?? [])}");
                Assert.NotEmpty(box.SelectedItems);
            };

            // Closed: the field's own selection peers.
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            Assert.IsAssignableFrom<ISelectionItemProvider>(Assert.IsAssignableFrom<ISelectionProvider>(combo).GetSelection()[1]).Select();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Warning"], box.SelectedItems.Cast<string>());
            Assert.Equal(["Remove Error"], changes);

            // Open: the drop-down rows.
            changes.Clear();
            Open(box);
            AutomationPeer info = ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<MultiComboBoxItem>().Single(static item => Equals(item.DataContext, "Info")));
            Assert.IsAssignableFrom<ISelectionItemProvider>(info).Select();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Info"], box.SelectedItems.Cast<string>());
            Assert.Equal(["Add Info", "Remove Warning"], changes);
            Assert.True(Assert.IsAssignableFrom<ISelectionItemProvider>(info).IsSelected);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void SelectingThroughAutomationKeepsAPlainListInSync(string themeName)
    {
        List<object> selected = ["Error", "Warning"];
        (Window window, MultiComboBox box) = Create(themeName, box => box.SelectedItems = selected);

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            Assert.IsAssignableFrom<ISelectionItemProvider>(Assert.IsAssignableFrom<ISelectionProvider>(combo).GetSelection()[1]).Select();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Warning"], selected);
            Assert.Equal(["Warning"], ControlChildren(combo).Select(static chip => chip.GetName()));

            Open(box);
            AutomationPeer info = ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<MultiComboBoxItem>().Single(static item => Equals(item.DataContext, "Info")));
            Assert.IsAssignableFrom<ISelectionItemProvider>(info).AddToSelection();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Warning", "Info"], selected);
            Assert.Equal(["Warning", "Info"], ControlChildren(combo).Select(static chip => chip.GetName()).Where(static name => name is "Warning" or "Info"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void AnAppCanNameTheRemoveButtonItself(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.Styles.Add(new Style(static x => x.OfType<ClosableTag>().Template().OfType<Button>())
        {
            Setters = { new Setter(AutomationProperties.NameProperty, "Discard") },
        }));

        try
        {
            AutomationPeer chip = ControlChildren(ControlAutomationPeer.CreatePeerForElement(box))[0];
            Assert.Equal("Discard", ControlChildren(chip)[0].GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ContentAnAppPutsInAChipStaysReachable(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.SelectedItemTemplate = new FuncDataTemplate<string>(static (text, _) => new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Children =
            {
                new TextBlock { Text = text },
                new Button { Content = "i", [AutomationProperties.NameProperty] = "Details" },
            },
        }));

        try
        {
            AutomationPeer chip = ControlChildren(ControlAutomationPeer.CreatePeerForElement(box))[0];
            Assert.Equal("Error", chip.GetName());
            Assert.Equal(["Details", "Remove Error"], ControlChildren(chip).Select(static child => child.GetName()).Order());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ItemControlsReportTheDropDownListAsTheirSelectionContainer(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box =>
        {
            box.ItemsSource = null;
            box.SelectedItems!.Clear();
            box.Items.Add(new MultiComboBoxItem { Content = "Error" });
            box.Items.Add(new MultiComboBoxItem { Content = "Warning" });
        });

        try
        {
            Open(box);
            ItemsControl list = DropDown(box).OfType<ItemsControl>().Single(static list => list.Name == "PART_ItemsList");
            ISelectionItemProvider row = Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<MultiComboBoxItem>().First()));
            Assert.Same(ControlAutomationPeer.CreatePeerForElement(list), row.SelectionContainer);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ItemsShownThroughATemplatedControlAreReadWhenTheirChipsScrollOutOfView(string themeName)
    {
        Level[] levels = [.. Levels.Select(static name => new Level(name))];
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.Width = 90;
            box.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            box.ItemsSource = levels;
            box.ItemTemplate = new FuncDataTemplate<Level>(static (level, _) => new Label { Content = level?.Name });
            box.SelectedItems!.Clear();
            foreach (Level level in levels)
            {
                box.SelectedItems.Add(level);
            }
        });

        try
        {
            Assert.True(box.GetVisualDescendants().OfType<ClosableTag>().Count() < 4);
            Assert.Equal("Error, Warning, Info, Debug", Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(box)).Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void ItemControlsAreReadByTheSelectedTemplateWhenTheirChipsScrollOutOfView(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box =>
        {
            box.Width = 90;
            box.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            box.ItemsSource = null;
            box.SelectedItems!.Clear();
            foreach (string level in Levels)
            {
                box.Items.Add(new MultiComboBoxItem { Content = level, IsSelected = true });
            }

            box.SelectedItemTemplate = new FuncDataTemplate<string>(static (text, _) => new TextBlock { Text = $"Level {text}" });
        });

        try
        {
            Assert.True(box.GetVisualDescendants().OfType<ClosableTag>().Count() < 4);
            Assert.Equal(
                "Level Error, Level Warning, Level Info, Level Debug",
                Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(box)).Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheListReportsSelectedRowsScrolledOutOfView(string themeName)
    {
        string[] many = [.. Enumerable.Range(1, 60).Select(static i => $"Item {i}")];
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.ItemsSource = many;
            box.SelectedItems!.Clear();
            box.SelectedItems.Add(many[0]);
            box.SelectedItems.Add(many[^1]);
        });

        try
        {
            Open(box);
            ItemsControl list = DropDown(box).OfType<ItemsControl>().Single(static list => list.Name == "PART_ItemsList");
            Assert.True(list.GetRealizedContainers().Count() < many.Length);
            ISelectionProvider selection = Assert.IsAssignableFrom<ISelectionProvider>(ControlAutomationPeer.CreatePeerForElement(list));
            Assert.Equal(["Item 1", "Item 60"], selection.GetSelection().Select(static item => item.GetName()));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void SelectAllThroughAutomationIsAnnouncedWithAPlainList(string themeName)
    {
        List<object> selected = ["Error"];
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.SelectAllText = "Select all";
            box.SelectedItems = selected;
        });

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            int selectionChanges = 0;
            combo.PropertyChanged += (_, e) =>
            {
                if (e.Property == SelectionPatternIdentifiers.SelectionProperty)
                {
                    selectionChanges++;
                }
            };

            Open(box);
            ((IToggleProvider)ControlAutomationPeer.CreatePeerForElement(DropDown(box).OfType<MultiComboBoxSelectAllItem>().Single())).Toggle();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Levels, selected.Cast<string>());
            Assert.True(selectionChanges > 0);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void AChipFollowsItsLabelOnceItsNameOrTheValueIsRead(string themeName)
    {
        RenamableLevel first = new() { Name = "Error" };
        RenamableLevel second = new() { Name = "Warning" };
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.SelectedItems!.Clear();
            box.ItemsSource = new[] { first, second };
            box.ItemTemplate = new FuncDataTemplate<RenamableLevel>(static (_, _) => new TextBlock { [!TextBlock.TextProperty] = new Binding(nameof(RenamableLevel.Name)) });
            box.SelectedItems.Add(first);
            box.SelectedItems.Add(second);
        });

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);

            // Only the value is read: no chip's children are listed.
            Assert.Equal("Error, Warning", Assert.IsAssignableFrom<IValueProvider>(combo).Value);
            first.Name = "Critical";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Critical, Warning", Assert.IsAssignableFrom<IValueProvider>(combo).Value);

            // Only a chip's name is read.
            AutomationPeer chip = ControlChildren(combo).Single(static chip => chip.GetName() == "Warning");
            List<object?> names = [];
            chip.PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationElementIdentifiers.NameProperty)
                {
                    names.Add(e.NewValue);
                }
            };

            second.Name = "Notice";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Notice"], names);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TheValueIsTheAllSelectedSummaryWhenTheFieldShowsIt(string themeName)
    {
        (Window window, MultiComboBox box) = Create(themeName, static box => box.AllSelectedText = "All levels");

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            IValueProvider value = Assert.IsAssignableFrom<IValueProvider>(combo);
            box.SelectAll();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("All levels", value.Value);
            Assert.Equal(4, Assert.IsAssignableFrom<ISelectionProvider>(combo).GetSelection().Count);

            box.SelectedItems!.Remove("Debug");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Error, Warning, Info", value.Value);
        }
        finally
        {
            window.Close();
        }
    }

    // TagInput shares the chips.
    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void TagInputChipsAreReadableWithNamedRemoveButtons(string themeName)
    {
        SetTheme(themeName);
        TagInput input = new() { Tags = new Avalonia.Collections.AvaloniaList<string> { "urgent", "billing" } };
        Window window = new() { Content = input, Width = 500, Height = 200 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            ClosableTag[] tags = input.GetVisualDescendants().OfType<ClosableTag>().ToArray();
            Assert.Equal(["urgent", "billing"], tags.Select(static tag => ControlAutomationPeer.CreatePeerForElement(tag).GetName()));
            AutomationPeer remove = Assert.Single(ControlChildren(ControlAutomationPeer.CreatePeerForElement(tags[0])));
            Assert.Equal("Remove urgent", remove.GetName());

            AutomationProperties.SetLabeledBy(tags[1], new TextBlock { Text = "Billing team" });
            Assert.Equal("Billing team", ControlAutomationPeer.CreatePeerForElement(tags[1]).GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void SelectAllAndDeselectAllAreAnnouncedWithAPlainList(string themeName)
    {
        List<object> selected = ["Error"];
        (Window window, MultiComboBox box) = Create(themeName, box => box.SelectedItems = selected);

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            int selectionChanges = 0;
            combo.PropertyChanged += (_, e) =>
            {
                if (e.Property == SelectionPatternIdentifiers.SelectionProperty)
                {
                    selectionChanges++;
                }
            };

            box.SelectAll();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, selectionChanges);

            box.DeselectAll();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, selectionChanges);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void AChipsRemoveButtonFollowsALaterLabel(string themeName)
    {
        SetTheme(themeName);
        TagInput input = new() { Tags = new Avalonia.Collections.AvaloniaList<string> { "urgent", "billing" } };
        Window window = new() { Content = input, Width = 500, Height = 200 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            ClosableTag tag = input.GetVisualDescendants().OfType<ClosableTag>().Last();
            AutomationPeer chip = ControlAutomationPeer.CreatePeerForElement(tag);
            Assert.Equal("Remove billing", Assert.Single(ControlChildren(chip)).GetName());

            AutomationProperties.SetLabeledBy(tag, new TextBlock { Text = "Billing team" });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Billing team", chip.GetName());
            Assert.Equal("Remove Billing team", Assert.Single(ControlChildren(chip)).GetName());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void AChipWhoseLabelStartsEmptyAnnouncesItOnceFilled(string themeName)
    {
        RenamableLevel level = new() { Name = "" };
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.SelectedItems!.Clear();
            box.ItemsSource = new[] { level };
            box.ItemTemplate = new FuncDataTemplate<RenamableLevel>(static (_, _) => new TextBlock { [!TextBlock.TextProperty] = new Binding(nameof(RenamableLevel.Name)) });
            box.SelectedItems.Add(level);
        });

        try
        {
            AutomationPeer combo = ControlAutomationPeer.CreatePeerForElement(box);
            AutomationPeer chip = Assert.Single(ControlChildren(combo));
            List<object?> names = [];
            chip.PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationElementIdentifiers.NameProperty)
                {
                    names.Add(e.NewValue);
                }
            };

            level.Name = "Critical";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Critical"], names);
            Assert.Equal("Critical", Assert.IsAssignableFrom<IValueProvider>(combo).Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("MacClassic")]
    [InlineData("DevExpress")]
    [InlineData("Linux")]
    [InlineData("WinUI")]
    public void AChipFollowsALabelShownByVisibility(string themeName)
    {
        ToggledLevel level = new() { IsOpen = true };
        (Window window, MultiComboBox box) = Create(themeName, box =>
        {
            box.SelectedItems!.Clear();
            box.ItemsSource = new[] { level };
            box.ItemTemplate = new FuncDataTemplate<ToggledLevel>(static (_, _) => new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = "Open", [!Visual.IsVisibleProperty] = new Binding(nameof(ToggledLevel.IsOpen)) },
                    new TextBlock { Text = "Closed", [!Visual.IsVisibleProperty] = new Binding(nameof(ToggledLevel.IsOpen)) { Converter = Avalonia.Data.Converters.BoolConverters.Not } },
                },
            });
            box.SelectedItems.Add(level);
        });

        try
        {
            AutomationPeer chip = Assert.Single(ControlChildren(ControlAutomationPeer.CreatePeerForElement(box)));
            Assert.Equal("Open", chip.GetName());
            List<object?> names = [];
            chip.PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationElementIdentifiers.NameProperty)
                {
                    names.Add(e.NewValue);
                }
            };

            level.IsOpen = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["Closed"], names);
            Assert.Equal("Remove Closed", Assert.Single(ControlChildren(chip)).GetName());
        }
        finally
        {
            window.Close();
        }
    }

    private sealed record Level(string Name);

    private sealed class ShownLevel(string name)
    {
        public override string ToString() => name;
    }

    private sealed class ToggledLevel : System.ComponentModel.INotifyPropertyChanged
    {
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public bool IsOpen
        {
            get;
            set
            {
                field = value;
                this.PropertyChanged?.Invoke(this, new(nameof(this.IsOpen)));
            }
        }
    }

    private sealed class RenamableLevel : System.ComponentModel.INotifyPropertyChanged
    {
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public string Name
        {
            get;
            set
            {
                field = value;
                this.PropertyChanged?.Invoke(this, new(nameof(this.Name)));
            }
        } = "";
    }

    private static (Window Window, MultiComboBox Box) Create(string themeName, Action<MultiComboBox>? configure = null)
    {
        SetTheme(themeName);

        MultiComboBox box = new() { Name = "LevelPicker", ItemsSource = Levels };
        AutomationProperties.SetName(box, "Level");
        box.SelectedItems!.Add("Error");
        box.SelectedItems.Add("Warning");
        configure?.Invoke(box);

        Window window = new() { Content = new StackPanel { Children = { box } }, Width = 500, Height = 400 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, box);
    }

    private static void Open(MultiComboBox box)
    {
        Assert.IsAssignableFrom<IExpandCollapseProvider>(ControlAutomationPeer.CreatePeerForElement(box)).Expand();
        Dispatcher.UIThread.RunJobs();
    }

    private static IEnumerable<Visual> DropDown(MultiComboBox box) =>
        box.GetVisualDescendants().OfType<Popup>().Single().Child?.GetVisualDescendants() ?? [];

    private static string? AutomationText(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetName();

    private static IReadOnlyList<AutomationPeer> ControlChildren(AutomationPeer peer)
    {
        List<AutomationPeer> result = [];
        foreach (AutomationPeer child in peer.GetChildren())
        {
            if (child.IsControlElement())
            {
                result.Add(child);
            }
            else
            {
                result.AddRange(ControlChildren(child));
            }
        }

        return result;
    }

    private static void SetTheme(string themeName)
    {
        App.CurrentTheme = null;
        App.SetTheme(themeName switch
        {
            "MacClassic" => new MacOsClassicTheme(),
            "Linux" => new LinuxYaruTheme(),
            "DevExpress" => new DevExpressTheme(),
            "WinUI" => new WinUiClassicTheme(),
            _ => throw new ArgumentException($"Unknown theme: {themeName}"),
        });
    }
}
