using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Devolutions.AvaloniaControls.Behaviors;
using Devolutions.AvaloniaTheme.DevExpress;
using Devolutions.AvaloniaTheme.Linux;
using Devolutions.AvaloniaTheme.MacOS;
using Devolutions.AvaloniaTheme.WinUI;
using Devolutions.AvaloniaTheme.WinUI.Internal;
using Xunit;

namespace Devolutions.AvaloniaControls.Tests;

/// <summary>
/// <see cref="NumericUpDownBehavior.SizeToRangeProperty"/> sizes a left-aligned NumericUpDown to the widest value its
/// range can hold, in every theme, so its width no longer follows the value it shows.
/// </summary>
[Collection("StylesTest")]
public class NumericUpDownSizeToRangeTests
{
    public static readonly TheoryData<string> Themes = new() { "DevExpress", "MacOS", "Linux", "WinUI" };

    public static readonly TheoryData<string, string> ThemesAndRanges = Combine(
        "Maximum only", "Both bounds", "Negative minimum", "Minimum only", "Format string", "Comma decimal",
        "No spinner", "Spinner on the left", "Inner content");

    [AvaloniaTheory]
    [MemberData(nameof(ThemesAndRanges))]
    public void Fits_the_widest_value_and_keeps_its_width_as_the_value_changes(string theme, string range)
    {
        var (nud, smallest, widest) = CreateRange(range);
        nud.Value = smallest;
        var window = Show(theme, nud);
        try
        {
            var presenter = Presenter(nud);
            string widestText = Format(nud, widest);
            Assert.True(presenter.Bounds.Width + 0.01 >= TextWidth(presenter, widestText),
                $"With \"{Format(nud, smallest)}\" shown, the text area is {presenter.Bounds.Width:F2} wide, " +
                $"narrower than \"{widestText}\" ({TextWidth(presenter, widestText):F2}).");
            double width = nud.Bounds.Width;

            nud.Value = widest;
            window.UpdateLayout();

            Assert.Equal(widestText, Presenter(nud).Text);
            Assert.Equal(width, nud.Bounds.Width, 3);
            AssertNotClipped(nud);
        }
        finally
        {
            Close(window);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void Widens_when_the_maximum_grows(string theme)
    {
        var nud = SizedToRange(new NumericUpDown { Maximum = 99, Value = 1 });
        var window = Show(theme, nud);
        try
        {
            double narrow = nud.Bounds.Width;

            nud.Maximum = 99999;
            window.UpdateLayout();

            Assert.True(nud.Bounds.Width > narrow, $"Maximum 99999 is {nud.Bounds.Width:F2} wide, Maximum 99 {narrow:F2}.");
            nud.Value = 99999;
            window.UpdateLayout();
            AssertNotClipped(nud);
        }
        finally
        {
            Close(window);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void Leaves_the_width_alone_when_off_or_unbounded(string theme)
    {
        var plain = new NumericUpDown { Maximum = 99999, Value = 1 };
        var off = new NumericUpDown { Maximum = 99999, Value = 1 };
        NumericUpDownBehavior.SetSizeToRange(off, false);
        var plainUnbounded = new NumericUpDown { Value = 1 };
        var unbounded = SizedToRange(new NumericUpDown { Value = 1 });
        var window = Show(theme, plain, off, plainUnbounded, unbounded);
        try
        {
            Assert.Equal(plain.Bounds.Width, off.Bounds.Width, 3);
            Assert.Equal(plainUnbounded.Bounds.Width, unbounded.Bounds.Width, 3);
            Assert.Equal(Presenter(plainUnbounded).Bounds.Width, Presenter(unbounded).Bounds.Width, 3);
        }
        finally
        {
            Close(window);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void Turning_it_off_returns_to_the_text_sized_width(string theme)
    {
        var plain = new NumericUpDown { Maximum = 99999, Value = 1 };
        var nud = SizedToRange(new NumericUpDown { Maximum = 99999, Value = 1 });
        var window = Show(theme, plain, nud);
        try
        {
            Assert.True(nud.Bounds.Width > plain.Bounds.Width, "SizeToRange should widen the control first.");

            NumericUpDownBehavior.SetSizeToRange(nud, false);
            window.UpdateLayout();

            Assert.Equal(plain.Bounds.Width, nud.Bounds.Width, 3);

            nud.Maximum = 999999;
            window.UpdateLayout();
            Assert.Equal(plain.Bounds.Width, nud.Bounds.Width, 3);
        }
        finally
        {
            Close(window);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void An_explicit_width_still_wins(string theme)
    {
        // 120 is above every theme's MinWidth (which already beats a smaller Width today), and the range below needs more.
        var plain = new NumericUpDown { Maximum = 99999999999999, Value = 1, Width = 120 };
        var nud = SizedToRange(new NumericUpDown { Maximum = 99999999999999, Value = 1, Width = 120 });
        var window = Show(theme, plain, nud);
        try
        {
            Assert.Equal(120, plain.Bounds.Width, 3);
            Assert.Equal(120, nud.Bounds.Width, 3);
        }
        finally
        {
            Close(window);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void Stretch_still_fills_its_container(string theme)
    {
        var nud = SizedToRange(new NumericUpDown { Maximum = 9, Value = 1, HorizontalAlignment = HorizontalAlignment.Stretch });
        var window = Show(theme, new Border { Width = 300, Child = nud });
        try
        {
            Assert.Equal(300, nud.Bounds.Width, 3);
        }
        finally
        {
            Close(window);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void Never_goes_below_the_theme_minimum_width(string theme)
    {
        var plain = new NumericUpDown { Maximum = 9, Value = 1 };
        var nud = SizedToRange(new NumericUpDown { Maximum = 9, Value = 1 });
        var window = Show(theme, plain, nud);
        try
        {
            Assert.True(nud.Bounds.Width + 0.01 >= nud.MinWidth, $"{nud.Bounds.Width:F2} is below MinWidth {nud.MinWidth}.");
            if (theme == "Linux")
            {
                Assert.Equal(96, nud.MinWidth);
                Assert.Equal(plain.Bounds.Width, nud.Bounds.Width, 3);
            }
        }
        finally
        {
            Close(window);
        }
    }

    public static readonly TheoryData<string, BindingPriority> ThemesAndPresenterPriorities = CombinePriorities();

    [AvaloniaTheory]
    [MemberData(nameof(ThemesAndPresenterPriorities))]
    public void Keeps_a_MinWidth_already_on_the_text_presenter(string theme, BindingPriority priority)
    {
        // A MinWidth the template (Template priority) or code (local value) put on PART_TextPresenter.
        var nud = new NumericUpDown { Maximum = 9, Value = 1 };
        var window = Show(theme, nud);
        try
        {
            var presenter = Presenter(nud);
            presenter.SetValue(Layoutable.MinWidthProperty, 100d, priority);
            window.UpdateLayout();

            NumericUpDownBehavior.SetSizeToRange(nud, true);
            window.UpdateLayout();
            Assert.Equal(100, presenter.MinWidth);
            Assert.True(presenter.Bounds.Width + 0.01 >= 100, $"The presenter shrank to {presenter.Bounds.Width:F2}.");

            nud.Maximum = 99999999999999999999m;
            window.UpdateLayout();
            Assert.True(presenter.MinWidth > 100, $"A range wider than 100 should raise the floor, MinWidth is {presenter.MinWidth}.");

            NumericUpDownBehavior.SetSizeToRange(nud, false);
            window.UpdateLayout();
            Assert.Equal(100, presenter.MinWidth);
            Assert.True(presenter.Bounds.Width + 0.01 >= 100, $"The presenter shrank to {presenter.Bounds.Width:F2}.");
        }
        finally
        {
            Close(window);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(ThemesAndPresenterPriorities))]
    public void Follows_the_text_presenter_MinWidth_changing_while_on(string theme, BindingPriority priority)
    {
        var nud = new NumericUpDown { Maximum = 9, Value = 1 };
        var window = Show(theme, nud);
        try
        {
            var presenter = Presenter(nud);
            presenter.SetValue(Layoutable.MinWidthProperty, 100d, priority);
            NumericUpDownBehavior.SetSizeToRange(nud, true);
            window.UpdateLayout();
            Assert.Equal(100, presenter.MinWidth);

            // Raised above the range's floor: the larger value wins.
            presenter.SetValue(Layoutable.MinWidthProperty, 150d, priority);
            window.UpdateLayout();
            Assert.Equal(150, presenter.MinWidth);

            // Lowered below it: the range's floor takes over again.
            presenter.SetValue(Layoutable.MinWidthProperty, 0d, priority);
            window.UpdateLayout();
            double nine = TextWidth(presenter, "9");
            Assert.True(presenter.MinWidth + 0.01 >= nine && presenter.MinWidth < 100,
                $"With the presenter's own MinWidth at 0, the floor should fit \"9\" ({nine:F2}), MinWidth is {presenter.MinWidth}.");

            NumericUpDownBehavior.SetSizeToRange(nud, false);
            window.UpdateLayout();
            Assert.Equal(0, presenter.MinWidth);
        }
        finally
        {
            Close(window);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void NumericOnly_still_filters_typed_text(string theme)
    {
        var nud = SizedToRange(new NumericUpDown { Maximum = 99999 });
        NumericUpDownBehavior.SetNumericOnly(nud, true);
        var window = Show(theme, nud);
        try
        {
            var textBox = TextBox(nud);
            textBox.Focus();
            window.KeyTextInput("12a3");

            Assert.Equal("123", textBox.Text);
        }
        finally
        {
            Close(window);
        }
    }

    private static TheoryData<string, string> Combine(params string[] ranges)
    {
        var data = new TheoryData<string, string>();
        foreach (string theme in new[] { "DevExpress", "MacOS", "Linux", "WinUI" })
            foreach (string range in ranges)
                data.Add(theme, range);
        return data;
    }

    private static TheoryData<string, BindingPriority> CombinePriorities()
    {
        var data = new TheoryData<string, BindingPriority>();
        foreach (string theme in new[] { "DevExpress", "MacOS", "Linux", "WinUI" })
        {
            data.Add(theme, BindingPriority.LocalValue);
            data.Add(theme, BindingPriority.Template);
        }

        return data;
    }

    private static (NumericUpDown Nud, decimal Smallest, decimal Widest) CreateRange(string range)
    {
        var nud = new NumericUpDown();
        decimal smallest = 1, widest = 99999;
        switch (range)
        {
            case "Maximum only":
                nud.Maximum = 99999;
                break;
            case "Both bounds":
                nud.Minimum = 0;
                nud.Maximum = 99999;
                break;
            case "Negative minimum":
                nud.Minimum = -9999;
                nud.Maximum = 10;
                widest = -9999;
                break;
            case "Minimum only":
                nud.Minimum = -99999;
                widest = -99999;
                break;
            case "Format string":
                nud.FormatString = "F2";
                nud.Maximum = 100;
                widest = 100;
                break;
            case "Comma decimal":
                // Built by hand: the test host runs in globalization-invariant mode, with no de-DE culture.
                var commaDecimal = (NumberFormatInfo)NumberFormatInfo.InvariantInfo.Clone();
                commaDecimal.NumberDecimalSeparator = ",";
                commaDecimal.NumberGroupSeparator = ".";
                nud.NumberFormat = commaDecimal;
                nud.FormatString = "N2";
                nud.Maximum = 99999;
                break;
            case "No spinner":
                nud.ShowButtonSpinner = false;
                nud.Maximum = 99999;
                break;
            case "Spinner on the left":
                nud.ButtonSpinnerLocation = Location.Left;
                nud.Maximum = 99999;
                break;
            case "Inner content":
                nud.InnerLeftContent = new TextBlock { Text = "$", VerticalAlignment = VerticalAlignment.Center };
                nud.InnerRightContent = new TextBlock { Text = "units", VerticalAlignment = VerticalAlignment.Center };
                nud.Maximum = 99999;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(range), range, null);
        }

        return (SizedToRange(nud), smallest, widest);
    }

    private static NumericUpDown SizedToRange(NumericUpDown nud)
    {
        nud.SetValue(NumericUpDownBehavior.SizeToRangeProperty, true);
        return nud;
    }

    private static Window Show(string theme, params Control[] controls)
    {
        IStyle styles = theme switch
        {
            "DevExpress" => new DevolutionsDevExpressTheme(),
            "MacOS" => new DevolutionsMacOsTheme(),
            "Linux" => new DevolutionsLinuxYaruTheme(),
            "WinUI" => new DevolutionsWinUiTheme { GlobalStyles = false },
            _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, null),
        };
        if (theme == "WinUI")
            Windows11MicaDetector.SetTestOverride(false);
        if (styles is ISupportInitialize initializable)
        {
            initializable.BeginInit();
            initializable.EndInit();
        }

        var panel = new StackPanel { Spacing = 4 };
        foreach (var control in controls)
        {
            if (control is NumericUpDown nud && !nud.IsSet(Layoutable.HorizontalAlignmentProperty))
                nud.HorizontalAlignment = HorizontalAlignment.Left;
            panel.Children.Add(control);
        }

        // The theme goes in before the content, so the controls find its templates when they attach.
        var window = new Window { Width = 800, Height = 600, RequestedThemeVariant = ThemeVariant.Light };
        window.Styles.Add(styles);
        window.Content = panel;
        window.Show();
        window.UpdateLayout();

        foreach (var nud in panel.GetVisualDescendants().OfType<NumericUpDown>())
            Assert.NotNull(TextBox(nud));
        return window;
    }

    private static void Close(Window window)
    {
        window.Close();
        Windows11MicaDetector.SetTestOverride(null);
    }

    private static TextBox TextBox(NumericUpDown nud) =>
        Assert.Single(nud.GetVisualDescendants().OfType<TextBox>(), t => t.Name == "PART_TextBox");

    private static TextPresenter Presenter(NumericUpDown nud) =>
        Assert.Single(TextBox(nud).GetVisualDescendants().OfType<TextPresenter>(), p => p.Name == "PART_TextPresenter");

    /// <summary>The text as NumericUpDown shows it: the bound formatted with its FormatString and NumberFormat.</summary>
    private static string Format(NumericUpDown nud, decimal value) => value.ToString(nud.FormatString, nud.NumberFormat);

    /// <summary>The width <paramref name="text"/> takes in the text presenter's own font.</summary>
    private static double TextWidth(TextPresenter presenter, string text) =>
        new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(presenter.FontFamily, presenter.FontStyle, presenter.FontWeight, presenter.FontStretch),
            presenter.FontSize,
            null).WidthIncludingTrailingWhitespace;

    /// <summary>The text box's scroll viewer shows the whole text: nothing scrolled out of view.</summary>
    private static void AssertNotClipped(NumericUpDown nud)
    {
        var presenter = Presenter(nud);
        double textWidth = TextWidth(presenter, presenter.Text ?? string.Empty);
        Assert.True(textWidth > 0, "The headless font measured the text as 0 wide.");
        Assert.True(presenter.Bounds.Width + 0.01 >= textWidth,
            $"\"{presenter.Text}\" needs {textWidth:F2}, its presenter is {presenter.Bounds.Width:F2} wide.");
        if (presenter.FindAncestorOfType<ScrollViewer>() is { } scrollViewer)
        {
            Assert.True(scrollViewer.Viewport.Width + 0.01 >= scrollViewer.Extent.Width,
                $"\"{presenter.Text}\" is clipped: viewport {scrollViewer.Viewport.Width:F2}, extent {scrollViewer.Extent.Width:F2}.");
        }
    }
}
