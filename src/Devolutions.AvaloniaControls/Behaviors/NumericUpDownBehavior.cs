namespace Devolutions.AvaloniaControls.Behaviors;

using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

public static class NumericUpDownBehavior
{
    public static readonly AttachedProperty<bool> NumericOnlyProperty =
        AvaloniaProperty.RegisterAttached<NumericUpDown, bool>("NumericOnly", typeof(NumericUpDownBehavior));

    /// <summary>
    /// Sizes the control to the widest value its range can show (its <see cref="NumericUpDown.Minimum"/> and
    /// <see cref="NumericUpDown.Maximum"/>, formatted as it shows them), so its width no longer follows its value.
    /// The width is a floor: an explicit Width, Stretch and a theme's larger MinWidth still win. A bound left at its
    /// default (<see cref="decimal.MinValue"/> or <see cref="decimal.MaxValue"/>) is ignored.
    /// </summary>
    public static readonly AttachedProperty<bool> SizeToRangeProperty =
        AvaloniaProperty.RegisterAttached<NumericUpDown, bool>("SizeToRange", typeof(NumericUpDownBehavior));

    private static readonly ConditionalWeakTable<NumericUpDown, RangeSizer> RangeSizers = new();

    static NumericUpDownBehavior()
    {
        NumericOnlyProperty.Changed.Subscribe(args =>
        {
            if (args.Sender is NumericUpDown nud)
            {
                bool enable = args.NewValue.GetValueOrDefault<bool>();
                if (enable)
                {
                    nud.AddHandler(InputElement.TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
                    nud.TemplateApplied += OnTemplateApplied;

                    // If template is already applied, hook up now
                    if (nud.GetTemplateDescendants().OfType<TextBox>().FirstOrDefault() is { } textBox)
                    {
                        HookTextBox(textBox);
                    }
                }
                else
                {
                    nud.RemoveHandler(InputElement.TextInputEvent, OnTextInput);
                    nud.TemplateApplied -= OnTemplateApplied;
                }
            }
        });

        SizeToRangeProperty.Changed.Subscribe(args =>
        {
            if (args.Sender is NumericUpDown nud)
            {
                bool enable = args.NewValue.GetValueOrDefault<bool>();
                if (enable)
                {
                    if (!RangeSizers.TryGetValue(nud, out _)) RangeSizers.Add(nud, new RangeSizer(nud));
                }
                else if (RangeSizers.TryGetValue(nud, out RangeSizer? sizer))
                {
                    sizer.Detach();
                    RangeSizers.Remove(nud);
                }
            }
        });
    }

    public static void SetNumericOnly(NumericUpDown element, bool value) => element.SetValue(NumericOnlyProperty, value);

    public static bool GetNumericOnly(NumericUpDown element) => element.GetValue(NumericOnlyProperty);

    public static void SetSizeToRange(NumericUpDown element, bool value) => element.SetValue(SizeToRangeProperty, value);

    public static bool GetSizeToRange(NumericUpDown element) => element.GetValue(SizeToRangeProperty);

    private static void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (e.NameScope.Find<TextBox>("PART_TextBox") is { } textBox)
        {
            HookTextBox(textBox);
        }
    }

    private static void HookTextBox(TextBox textBox)
    {
        textBox.AddHandler(InputElement.TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
        textBox.PastingFromClipboard += OnPastingFromClipboard;
    }

    private static void OnTextInput(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text)) return;
        e.Text = string.Concat(e.Text.Where(IsValidNumericChar));
    }

    private static void OnPastingFromClipboard(object? sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox) return;

        e.Handled = true;

        IClipboard? clipboard = TopLevel.GetTopLevel(textBox)?.Clipboard;
        if (clipboard == null) return;

        _ = HandlePasteAsync(textBox, clipboard);
    }

    private static async Task HandlePasteAsync(TextBox textBox, IClipboard clipboard)
    {
        try
        {
            string? clipboardText = await clipboard.TryGetTextAsync();
            if (string.IsNullOrEmpty(clipboardText)) return;

            string filtered = string.Concat(clipboardText.Where(IsValidNumericChar));
            if (string.IsNullOrEmpty(filtered)) return;

            // Insert filtered text at caret position
            int selectionStart = textBox.SelectionStart;
            int selectionEnd = textBox.SelectionEnd;
            string currentText = textBox.Text ?? string.Empty;

            int start = Math.Min(selectionStart, selectionEnd);
            int end = Math.Max(selectionStart, selectionEnd);

            string newText = currentText[..start] + filtered + currentText[end..];
            textBox.Text = newText;
            textBox.CaretIndex = start + filtered.Length;
        }
        catch
        {
            // Silently ignore clipboard errors
        }
    }

    private static bool IsValidNumericChar(char c) => char.IsDigit(c) || c is '.' or ',' or '-' or '+';

    /// <summary>
    /// Puts a floor on PART_TextPresenter's MinWidth: the width of the widest bound in the presenter's own font, when it
    /// is larger than the MinWidth already there. The template around it (text box padding and border, inner content,
    /// spinner buttons, the theme's MinWidth) then adds its own width through layout, the same in every theme.
    /// </summary>
    private sealed class RangeSizer
    {
        private readonly NumericUpDown nud;
        private TextBox? textBox;
        private TextPresenter? presenter;
        private IDisposable? floorValue;
        private double appliedFloor;
        private bool settingFloor;

        public RangeSizer(NumericUpDown nud)
        {
            this.nud = nud;
            nud.TemplateApplied += this.OnTemplateApplied;
            nud.PropertyChanged += this.OnNumericUpDownPropertyChanged;
            this.AttachTextBox(nud.GetTemplateDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == "PART_TextBox"));
        }

        public void Detach()
        {
            this.nud.TemplateApplied -= this.OnTemplateApplied;
            this.nud.PropertyChanged -= this.OnNumericUpDownPropertyChanged;
            this.AttachTextBox(null);
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e) =>
            this.AttachTextBox(e.NameScope.Find<TextBox>("PART_TextBox"));

        private void OnTextBoxTemplateApplied(object? sender, TemplateAppliedEventArgs e) =>
            this.AttachPresenter(e.NameScope.Find<TextPresenter>("PART_TextPresenter"));

        private void AttachTextBox(TextBox? newTextBox)
        {
            if (this.textBox != newTextBox)
            {
                if (this.textBox is not null) this.textBox.TemplateApplied -= this.OnTextBoxTemplateApplied;
                this.textBox = newTextBox;
                if (this.textBox is not null) this.textBox.TemplateApplied += this.OnTextBoxTemplateApplied;
            }

            this.AttachPresenter(this.textBox?.GetTemplateDescendants().OfType<TextPresenter>().FirstOrDefault(p => p.Name == "PART_TextPresenter"));
        }

        private void AttachPresenter(TextPresenter? newPresenter)
        {
            if (this.presenter == newPresenter) return;

            if (this.presenter is not null)
            {
                this.presenter.PropertyChanged -= this.OnPresenterPropertyChanged;
                this.RemoveFloor();
            }

            this.presenter = newPresenter;
            if (this.presenter is not null)
            {
                this.presenter.PropertyChanged += this.OnPresenterPropertyChanged;
                this.Update();
            }
        }

        private void OnNumericUpDownPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == NumericUpDown.MinimumProperty
                || e.Property == NumericUpDown.MaximumProperty
                || e.Property == NumericUpDown.FormatStringProperty
                || e.Property == NumericUpDown.NumberFormatProperty
                || e.Property == NumericUpDown.TextConverterProperty)
            {
                this.Update();
            }
        }

        private void OnPresenterPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            // The presenter's own MinWidth changed (not this floor): compare the floor with it again.
            if (e.Property == Layoutable.MinWidthProperty)
            {
                if (!this.settingFloor) this.Update();
                return;
            }

            if (e.Property == TextElement.FontFamilyProperty
                || e.Property == TextElement.FontSizeProperty
                || e.Property == TextElement.FontStyleProperty
                || e.Property == TextElement.FontWeightProperty
                || e.Property == TextElement.FontStretchProperty
                || e.Property == TextElement.FontFeaturesProperty
                || e.Property == TextPresenter.LetterSpacingProperty
                || e.Property == Visual.FlowDirectionProperty)
            {
                this.Update();
            }
        }

        private void Update()
        {
            if (this.presenter is null) return;

            double widest = 0;
            if (this.nud.Minimum != decimal.MinValue) widest = this.Measure(this.nud.Minimum);
            if (this.nud.Maximum != decimal.MaxValue) widest = Math.Max(widest, this.Measure(this.nud.Maximum));

            // The presenter arranges its text at the ceiling of its width.
            double floor = Math.Ceiling(widest);

            // The MinWidth the template, a style or code gave the presenter, without this floor. A change to it while
            // the floor is set raises no event, so it is only compared again on the next update.
            double ownMinWidth = this.presenter.GetBaseValue(Layoutable.MinWidthProperty).GetValueOrDefault();
            if (floor <= ownMinWidth)
            {
                this.RemoveFloor();
                return;
            }

            if (this.floorValue is not null && floor == this.appliedFloor) return;

            // Set above every other value, as an animation would be, so removing it gives back exactly that MinWidth.
            this.RemoveFloor();
            this.settingFloor = true;
            try
            {
                this.floorValue = this.presenter.SetValue(Layoutable.MinWidthProperty, floor, BindingPriority.Animation);
                this.appliedFloor = floor;
            }
            finally
            {
                this.settingFloor = false;
            }
        }

        private void RemoveFloor()
        {
            this.settingFloor = true;
            try
            {
                this.floorValue?.Dispose();
                this.floorValue = null;
            }
            finally
            {
                this.settingFloor = false;
            }
        }

        /// <summary>The width of <paramref name="value"/> as the presenter would lay it out.</summary>
        private double Measure(decimal value)
        {
            string? text = this.Format(value);
            if (string.IsNullOrEmpty(text)) return 0;

            TextPresenter p = this.presenter!;
            using var layout = new TextLayout(
                text,
                new Typeface(p.FontFamily, p.FontStyle, p.FontWeight, p.FontStretch),
                p.FontSize,
                flowDirection: p.FlowDirection,
                letterSpacing: p.LetterSpacing,
                fontFeatures: p.FontFeatures);
            return layout.WidthIncludingTrailingWhitespace;
        }

        /// <summary><paramref name="value"/> as NumericUpDown shows it (its own value-to-text conversion).</summary>
        private string? Format(decimal value)
        {
            if (this.nud.TextConverter is { } converter)
            {
                return converter.ConvertBack(value, typeof(string), null, CultureInfo.CurrentCulture)?.ToString();
            }

            string format = this.nud.FormatString ?? string.Empty;
            return format.Contains("{0", StringComparison.Ordinal)
                ? string.Format(this.nud.NumberFormat, format, value)
                : value.ToString(format, this.nud.NumberFormat);
        }
    }
}
