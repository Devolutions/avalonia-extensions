namespace Devolutions.AvaloniaControls.Controls;

using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

internal static class AccessibleContentText
{
    // Content can be a data object shown through a template or a picture of a control: ToString isn't what users see.
    public static string? Get(ContentControl control)
    {
        if (AutomationProperties.GetName(control) is { Length: > 0 } name)
        {
            return name;
        }

        if (AutomationProperties.GetLabeledBy(control) is { } label
            && ControlAutomationPeer.CreatePeerForElement(label).GetName() is { Length: > 0 } labelled)
        {
            return labelled;
        }

        string text = ShownText(control);
        if (text.Length > 0)
        {
            return text;
        }

        if (control.DataContext is Control shown && !ReferenceEquals(shown, control))
        {
            return ControlAutomationPeer.CreatePeerForElement(shown).GetName();
        }

        return control.Content as string;
    }

    // The text a visual shows, its buttons' text aside.
    public static string ShownText(Visual root) =>
        string.Join(
            " ",
            root.GetSelfAndVisualDescendants()
                .OfType<TextBlock>()
                .Select(block => (Block: block, Text: block.Inlines is { Count: > 0 } inlines ? inlines.Text : block.Text))
                .Where(shown => !string.IsNullOrWhiteSpace(shown.Text) && IsShown(shown.Block, root) && !IsInsideButton(shown.Block, root))
                .Select(static shown => shown.Text));

    // A template built off-screen has its logical children but none of its controls' own templates applied yet.
    public static string BuiltText(Control built)
    {
        if (AutomationProperties.GetName(built) is { Length: > 0 } name)
        {
            return name;
        }

        string shown = ShownText(built);
        if (shown.Length > 0)
        {
            return shown;
        }

        return string.Join(
            " ",
            built.GetSelfAndLogicalDescendants()
                .OfType<ContentControl>()
                .Where(control => (control is not Button || control is ToggleButton) && IsLogicallyShown(control, built))
                .Select(static control => AutomationProperties.GetName(control) is { Length: > 0 } controlName ? controlName : control.Content as string)
                .Where(static text => !string.IsNullOrWhiteSpace(text)));
    }

    private static bool IsLogicallyShown(Control control, Control root) =>
        control.IsVisible && (ReferenceEquals(control, root)
            || control.GetLogicalAncestors().TakeWhile(ancestor => !ReferenceEquals(ancestor, root)).OfType<Control>().All(static ancestor => ancestor.IsVisible));

    private static bool IsShown(Visual block, Visual owner) =>
        block.IsVisible && (ReferenceEquals(block, owner)
            || block.GetVisualAncestors().TakeWhile(ancestor => !ReferenceEquals(ancestor, owner)).All(static ancestor => ancestor.IsVisible));

    private static bool IsInsideButton(Visual block, Visual owner) =>
        block.GetVisualAncestors().TakeWhile(ancestor => !ReferenceEquals(ancestor, owner)).Any(static ancestor => ancestor is Button and not ToggleButton);
}
