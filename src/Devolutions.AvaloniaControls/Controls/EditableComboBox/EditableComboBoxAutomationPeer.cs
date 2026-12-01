namespace Devolutions.AvaloniaControls.Controls;

using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Input;

internal sealed class EditableComboBoxAutomationPeer : ComboBoxAutomationPeer, IValueProvider
{
    private readonly TextBox textBox;

    private readonly EditableComboBox field;

    private bool isReadOnly;

    public EditableComboBoxAutomationPeer(EditableComboBox.InnerComboBox owner)
        : base(owner)
    {
        this.textBox = owner.InnerTextBox;
        this.field = owner.Field;
        this.isReadOnly = this.IsTextReadOnly();
        this.textBox.PropertyChanged += (_, e) =>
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

    // The field is out of the tree, so its help text, validation errors or tooltip describe this combo box, unless
    // the app gave the combo box its own.
    protected override string? GetHelpTextCore()
    {
        if (this.Owner.IsSet(AutomationProperties.HelpTextProperty))
        {
            return base.GetHelpTextCore();
        }

        if (AutomationProperties.GetHelpText(this.field) is { Length: > 0 } helpText)
        {
            return helpText;
        }

        if (DataValidationErrors.GetErrors(this.field) is { } errors && errors.Any())
        {
            return string.Join(Environment.NewLine, errors.Select(static error => error is Exception exception ? exception.Message : error?.ToString()));
        }

        return ToolTip.GetTip(this.field) as string ?? base.GetHelpTextCore();
    }

    // The field's id, else its Name, the fallback Avalonia's peers use, unless the app gave the combo box its own.
    protected override string? GetAutomationIdCore()
    {
        if (this.Owner.IsSet(AutomationProperties.AutomationIdProperty))
        {
            return base.GetAutomationIdCore();
        }

        return AutomationProperties.GetAutomationId(this.field) is { Length: > 0 } id ? id
            : !string.IsNullOrEmpty(this.field.Name) ? this.field.Name
            : base.GetAutomationIdCore();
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
        this.field.CommitAutomationValue();
    }
}
