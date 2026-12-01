# Devolutions.AvaloniaControls

**NOTE:** This library of controls is still in active development and we are currently not maintaining a detailed change log.
Please see commits if you're curious. However we will do our best to call out key changes in this log.

## Unreleased

- EditableComboBox is now a single combo box to UI Automation and screen readers, with the field's name, help text
  (else its validation errors, else its tooltip), label, access keys and AutomationId (else its `Name`); its value is
  the text in the field and can be set.

  > **Behaviour change for UI automation:** the element found by the field's AutomationId is now a `ComboBox` with
  > the Value, ExpandCollapse and Selection patterns, holding the edit. The outer element is no longer a `List` in
  > the control view and reports no AutomationId. Tests that located the field by its id and relied on the old
  > element need updating.

- **BREAKING:** `GroupedTileListBoxAutomationPeer` and `GroupedTileListBoxItemAutomationPeer` are now internal, like the
  library's other automation peers. The controls' accessibility is unchanged.

- MultiComboBox is now a combo box to UI Automation and screen readers: it opens and closes, its value is the selected
  items (or `AllSelectedText` when the field shows it), and it reports its whole selection. Its chips are named by their
  text, with remove buttons named "Remove {0}"; its drop-down is a named multi-select list whose items report and
  change their own state. `TagInput`'s chips get the same names.
- Added `MultiComboBox.RemoveItemText` and `ClosableTag.RemoveText` to translate the chips' remove-button names.

  > **Behaviour change for UI automation:** the field is now a `ComboBox` instead of a `List`, and the drop-down items'
  > checkboxes are no longer separate elements: each item is one `ListItem` with the Selection Item pattern. Tests
  > that clicked an item's checkbox need to select the item instead.

## v2026.6.23

> **BREAKING:** This release line requires Avalonia 12. `2026.6.16` is the last stable release compatible with Avalonia 11.
> See the [Avalonia 11 -> 12 breaking changes](https://docs.avaloniaui.net/docs/avalonia12-breaking-changes) for upstream migration guidance.

- First stable release on the Avalonia 12 line.

## v2026.6.17-avalonia12

- Preview release for validating the Avalonia 12 migration before the stable rollout.

## v2026.6.16

- Last stable release compatible with Avalonia 11.

## v2025.07.15

- Added TabPane control, which is a TabControl with different styling in some of our themes;  
  Currently themed differently in the DevExpress and MacOs theme.