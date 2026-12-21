namespace SampleApp.PageCatalog;

using System;
using System.Collections.Generic;
using System.Linq;

public enum ThemeId
{
  MacClassic,
  LiquidGlass,
  DevExpress,
  Linux,
  Fluent,
  Fluent2,
  Simple,
  WinUiClassic,
  WinUiMica,
}

public static class ThemeIds
{
  private static readonly Dictionary<string, ThemeId> NameToId = new(StringComparer.OrdinalIgnoreCase)
  {
    ["MacOS"] = ThemeId.MacClassic,
    [App.MacClassicThemeName] = ThemeId.MacClassic,
    [App.LiquidGlassThemeName] = ThemeId.LiquidGlass,
    ["DevExpress"] = ThemeId.DevExpress,
    ["Linux"] = ThemeId.Linux,
    ["Fluent"] = ThemeId.Fluent,
    ["Fluent2"] = ThemeId.Fluent2,
    ["Simple"] = ThemeId.Simple,
    [App.WinUiClassicThemeName] = ThemeId.WinUiClassic,
    [App.WinUiMicaThemeName] = ThemeId.WinUiMica,
  };

  public static IReadOnlyList<ThemeId> All { get; } =
  [
    ThemeId.MacClassic,
    ThemeId.LiquidGlass,
    ThemeId.DevExpress,
    ThemeId.Linux,
    ThemeId.Fluent,
    ThemeId.Fluent2,
    ThemeId.Simple,
    ThemeId.WinUiClassic,
    ThemeId.WinUiMica,
  ];

  public static string ToThemeName(this ThemeId themeId) =>
    themeId switch
    {
      ThemeId.MacClassic => App.MacClassicThemeName,
      ThemeId.LiquidGlass => App.LiquidGlassThemeName,
      ThemeId.DevExpress => "DevExpress",
      ThemeId.Linux => "Linux",
      ThemeId.Fluent => "Fluent",
      ThemeId.Fluent2 => "Fluent2",
      ThemeId.Simple => "Simple",
      ThemeId.WinUiClassic => App.WinUiClassicThemeName,
      ThemeId.WinUiMica => App.WinUiMicaThemeName,
      _ => throw new ArgumentOutOfRangeException(nameof(themeId), themeId, "Unknown theme id."),
    };

  /// <summary>
  /// The theme whose status (and rendering) a "same as" (↔️) status symbol defers to, or
  /// <c>null</c> if <paramref name="themeId"/> can't use ↔️. WinUI classic and Mica share the
  /// same control styling and only differ where the Mica overlay
  /// (<c>ThemeResources.Windows11.axaml</c>) overrides a resource, so classic can defer to Mica.
  /// </summary>
  public static ThemeId? GetSameAsReference(this ThemeId themeId) =>
    themeId == ThemeId.WinUiClassic ? ThemeId.WinUiMica : null;

  public static bool TryParse(string? themeName, out ThemeId themeId)
  {
    if (string.IsNullOrWhiteSpace(themeName))
    {
      themeId = default;
      return false;
    }

    return NameToId.TryGetValue(themeName.Trim(), out themeId);
  }

  public static ThemeId Parse(string themeName)
  {
    if (TryParse(themeName, out ThemeId themeId))
    {
      return themeId;
    }

    throw new ArgumentException($"Unknown theme '{themeName}'.", nameof(themeName));
  }

  public static string ToCsv(IEnumerable<ThemeId> themeIds) =>
    string.Join(", ", themeIds.Select(ToThemeName));
}
