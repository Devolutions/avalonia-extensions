// Vendored from Ursa.Avalonia, MIT licensed.
//   source:  https://github.com/irihitech/Ursa.Avalonia/blob/e72d50d5e41efa75424c3d2b39f4131a2293b155/src/Ursa/Controls/TagInput/ClosableTag.cs
//   commit:  e72d50d5e41efa75424c3d2b39f4131a2293b155  (shipped as Irihi.Ursa 2.0.1)
//
// We used four types out of Ursa's 491 and wrapped two of them in empty
// subclasses purely to re-expose them under our own namespace. Vendoring drops
// both the Irihi.Ursa and Irihi.Avalonia.Shared package references, removes those
// wrappers, and stops Ursa loading during theme construction at application start.
//
// Changes from upstream:
//   - namespace moved to Devolutions.AvaloniaControls.Controls
//   - accessibility: an automation peer named by the tag's text, and RemoveText to name the close button
// See THIRD-PARTY-NOTICES.md for the full licence text.
using System.Globalization;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Devolutions.AvaloniaControls.Controls;

[TemplatePart(PART_CloseButton, typeof(Button))]
public class ClosableTag : ContentControl
{
    public const string PART_CloseButton = "PART_CloseButton";

    public static readonly StyledProperty<ICommand?> CommandProperty = AvaloniaProperty.Register<ClosableTag, ICommand?>(
        nameof(Command));

    public static readonly StyledProperty<string> RemoveTextProperty = AvaloniaProperty.Register<ClosableTag, string>(
        nameof(RemoveText), DefaultRemoveText);

    private const string DefaultRemoveText = "Remove {0}";

    private Button? closeButton;

    private ClosableTagAutomationPeer? peer;

    private bool isCloseButtonNamed;

    private bool isRead;

    private string? assignedRemoveName;

    private TextBlock[] watchedText = [];

    private string? shownName;

    private bool hasShownName;

    internal Button? CloseButton => closeButton;

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>
    /// Format string for the accessible name of the close button, as announced by screen readers. <c>{0}</c> is replaced
    /// by the tag's text. Default: <c>"Remove {0}"</c> gives "Remove Error". Set it to translate that name; translations
    /// should keep <c>{0}</c>. A malformed format (e.g. an unclosed brace) falls back to the default.
    /// </summary>
    public string RemoveText
    {
        get => GetValue(RemoveTextProperty);
        set => SetValue(RemoveTextProperty, value);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => peer = new ClosableTagAutomationPeer(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        closeButton = e.NameScope.Find<Button>(PART_CloseButton);
        NameCloseButtonAfterLayout();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ContentProperty || change.Property == DataContextProperty || change.Property == RemoveTextProperty
            || change.Property == AutomationProperties.NameProperty || change.Property == AutomationProperties.LabeledByProperty)
        {
            NameCloseButtonAfterLayout();
        }
    }

    // Done when an automation client first reads the tag, so tags cost nothing while none is running.
    internal void EnsureCloseButtonNamed()
    {
        isRead = true;
        if (!isCloseButtonNamed)
        {
            NameCloseButton();
        }
    }

    // The tag's text can come from its content template, which only exists once laid out.
    private void NameCloseButtonAfterLayout()
    {
        isCloseButtonNamed = false;
        if (isRead)
        {
            Dispatcher.UIThread.Post(EnsureCloseButtonNamed, DispatcherPriority.Loaded);
        }
    }

    private void NameCloseButton()
    {
        isCloseButtonNamed = true;
        string? name = AccessibleContentText.Get(this);

        // A name the app gave the button wins.
        if (closeButton is not null
            && (string.IsNullOrEmpty(AutomationProperties.GetName(closeButton)) || AutomationProperties.GetName(closeButton) == assignedRemoveName))
        {
            assignedRemoveName = RemoveName(name);
            closeButton.SetValue(AutomationProperties.NameProperty, assignedRemoveName, BindingPriority.Style);
        }

        if (hasShownName && name != shownName)
        {
            peer?.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, shownName, name);
        }

        shownName = name;
        hasShownName = true;

        // A bound label can change without the content changing.
        foreach (TextBlock block in watchedText)
        {
            block.PropertyChanged -= OnShownTextChanged;
        }

        watchedText = [.. this.GetVisualDescendants().OfType<TextBlock>()];
        foreach (TextBlock block in watchedText)
        {
            block.PropertyChanged += OnShownTextChanged;
        }
    }

    // RemoveText is often a translation: a malformed or missing one must not take the app down.
    private string RemoveName(string? name)
    {
        string format = string.IsNullOrEmpty(RemoveText) ? DefaultRemoveText : RemoveText;
        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, name ?? string.Empty).Trim();
        }
        catch (FormatException)
        {
            return string.Format(CultureInfo.CurrentCulture, DefaultRemoveText, name ?? string.Empty).Trim();
        }
    }

    private void OnShownTextChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBlock.TextProperty || e.Property == TextBlock.InlinesProperty || e.Property == IsVisibleProperty)
        {
            NameCloseButtonAfterLayout();
        }
    }
}
