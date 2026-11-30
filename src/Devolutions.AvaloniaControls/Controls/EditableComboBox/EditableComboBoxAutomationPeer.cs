namespace Devolutions.AvaloniaControls.Controls;

using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Input;

internal sealed class EditableComboBoxAutomationPeer : ComboBoxAutomationPeer, IValueProvider
{
    private readonly TextBox textBox;

    private readonly Action commitValue;

    private bool isReadOnly;

    public EditableComboBoxAutomationPeer(ComboBox owner, TextBox textBox, Action commitValue)
        : base(owner)
    {
        this.textBox = textBox;
        this.commitValue = commitValue;
        this.isReadOnly = this.IsTextReadOnly();
        textBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                this.RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, e.OldValue, e.NewValue);
            }
            else if (e.Property == TextBox.IsReadOnlyProperty || e.Property == InputElement.IsEffectivelyEnabledProperty)
            {
                this.UpdateReadOnly();
            }
        };
    }

    bool IValueProvider.IsReadOnly => this.IsTextReadOnly();

    private bool IsTextReadOnly() => this.textBox.IsReadOnly || !this.textBox.IsEffectivelyEnabled;

    private void UpdateReadOnly()
    {
        bool wasReadOnly = this.isReadOnly;
        this.isReadOnly = this.IsTextReadOnly();
        if (wasReadOnly != this.isReadOnly)
        {
            this.RaisePropertyChangedEvent(ValuePatternIdentifiers.IsReadOnlyProperty, wasReadOnly, this.isReadOnly);
        }
    }

    protected override bool IsKeyboardFocusableCore() => this.textBox.Focusable;

    protected override void SetFocusCore() => this.textBox.Focus();

    string? IValueProvider.Value => this.textBox.Text;

    void IValueProvider.SetValue(string? value)
    {
        if (((IValueProvider)this).IsReadOnly)
        {
            throw new ElementNotEnabledException();
        }

        this.textBox.SetCurrentValue(TextBox.TextProperty, value);
        this.commitValue();
    }
}
