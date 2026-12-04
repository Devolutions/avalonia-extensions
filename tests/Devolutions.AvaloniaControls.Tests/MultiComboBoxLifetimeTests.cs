namespace Devolutions.AvaloniaControls.Tests;

using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Devolutions.AvaloniaControls.Controls;
using Xunit;

/// <summary>
///   Guards MultiComboBox against reacting to the shared IsDropDownOpen property's changes on other controls:
///   it is ComboBox's property, so a subscription to its Changed stream sees every ComboBox and, being static,
///   keeps each MultiComboBox alive for the life of the app.
/// </summary>
[Collection("StylesTest")]
public class MultiComboBoxLifetimeTests
{
    private static readonly string[] Levels = ["Error", "Warning", "Info"];

    [AvaloniaFact]
    public void AnUnusedMultiComboBoxIsCollected()
    {
        WeakReference box = CreateAndDrop();

        for (int i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(box.IsAlive);
    }

    [AvaloniaFact]
    public void AnotherComboBoxClosingLeavesTheDropDownItems()
    {
        MultiComboBox box = new() { ItemsSource = Levels };
        box.SetCurrentValue(MultiComboBox.IsDropDownOpenProperty, true);
        Assert.Equal(Levels, box.FilteredItems);

        ComboBox other = new() { ItemsSource = Levels };
        other.IsDropDownOpen = true;
        other.IsDropDownOpen = false;

        Assert.Equal(Levels, box.FilteredItems);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndDrop() => new(new MultiComboBox { ItemsSource = Levels });
}
