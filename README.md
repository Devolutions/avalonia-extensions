[![image](https://github.com/user-attachments/assets/6a7bca22-bd0c-45cc-b847-8ea0b7776a6f)](https://devolutions.net/)


# avalonia-themes
Custom Avalonia Themes developed by [Devolutions](https://devolutions.net/)

➡️ [MacOS Theme](https://github.com/Devolutions/avalonia-themes/blob/master/src/Devolutions.AvaloniaTheme.MacOS/README.md)

➡️ [DevExpress Theme](https://github.com/Devolutions/avalonia-themes/blob/master/src/Devolutions.AvaloniaTheme.DevExpress/README.md)

➡️ [🚧 WinUI Theme](https://github.com/Devolutions/avalonia-themes/blob/master/src/Devolutions.AvaloniaTheme.WinUI/README.md)

➡️ [Linux Theme](https://github.com/Devolutions/avalonia-themes/blob/master/src/Devolutions.AvaloniaTheme.Linux/README.md)

➡️ [Avalonia Controls](https://github.com/Devolutions/avalonia-themes/blob/master/src/Devolutions.AvaloniaControls/README.md)

## Package Compatibility

> **Avalonia 12 line.** Packages `2026.6.17-avalonia12` and later are on the Avalonia 12 line. The first stable Avalonia 12 release is `2026.6.23`, and `2026.6.16` is the last stable release compatible with Avalonia 11.
>
> Maintenance-only fixes for the Avalonia 11 line may still be published as `2026.6.16.x` for a limited time. See the [Avalonia 11 -> 12 breaking changes](https://docs.avaloniaui.net/docs/avalonia12-breaking-changes) for upstream migration guidance.

# Sample App

Contributors can use the SampleApp to test, debug and document styles for the various controls under each theme.

The theme selector groups themes under Linux, MacOS, and Windows. Avalonia Fluent and Avalonia Simple appear first without a group header. Its popup grows to fit the themes, limited only by the available screen space.

## Debugging

The SampleApp attaches the Avalonia Dev Tools for inspecting controls (open with F12).

### Hot Reload

The SampleApp enables [Avalonia Hot Reload](https://docs.avaloniaui.net/tools/hot-reload/) in Debug builds when an `AVALONIA_LICENSE_KEY` is configured as described below. The license must cover Hot Reload; the Community tier does not include it. Without a key, the app still builds, but Hot Reload is not included.

The built-in file watcher applies `.axaml` edits even when running without a Hot Reload driver. For C# edits as well, use an IDE with .NET Hot Reload or run the following from the repository root:

```bash
dotnet watch --project samples/SampleApp/SampleApp.csproj
```

This starts the app from the project directory, so design-theme detection may fall back to the platform default.

In VS Code, install C# Dev Kit and enable `csharp.experimental.debug.hotReload` and `csharp.debug.hotReloadOnSave` in settings. Visual Studio and Rider have different launch workflows; see the [Avalonia guide](https://docs.avaloniaui.net/tools/hot-reload/). C# changes are subject to .NET Hot Reload limitations.

## Avalonia Accelerate Controls

We will soon start to add styles for at least some [Avalonia Accelerate](https://avaloniaui.net/accelerate) controls, starting with `TreeDataGrid` in the DevExpress theme.

To view and test Accelerate-licensed controls in the SampleApp:

1. Create a `.env` file in the repository root.
2. Add your license key: `AVALONIA_LICENSE_KEY=your_key_here`.
3. Rebuild the solution.

**Note:** If the controls don't appear or you see build errors, you may need to force a NuGet restore or invalidate your IDE caches (e.g., **File > Invalidate Caches** in Rider) to update the conditional package dependencies.

## Testing

There is limited visual regression testing available. Native themes use tracked images in `tests/Devolutions.AvaloniaControls.VisualTests/Screenshots/Baseline/{CurrentOS}/{Theme}`; non-native themes use personal images in `Screenshots/LocalBaselines/{Theme}`. Images from other operating systems are never compared. Personal baselines are gitignored and belong to this machine and worktree. Diffs for failing tests are saved to `tests/Devolutions.AvaloniaControls.VisualTests/Screenshots/Test-Diffs`.
Screenshots are captured at a fixed width (`1200`) with auto-calculated content height (capped at `3000`) to cover below-the-fold examples without requiring manual page-by-page configuration.

### Limitations
- Interactive behaviours (e.g. pointerOver, popUpOpen, focus, etc.) are not tested
- Accelerate controls that depend on a licence (e.g. TreeDataGrid) are not tested
- Date/time controls use the host's regional settings, including date separators and the first day of the week. Screenshot comparisons require settings matching those used for the baseline (or baselines updated to the maintainer's settings); runtime globalization must remain enabled. XAML literals are parsed invariantly, independently of these settings.

### Canonical and Personal Baselines

Only screenshots from a theme's target platform are canonical and required in PRs:

| Theme | Canonical platform |
| --- | --- |
| DevExpress, WinUiClassic, WinUiMica | Windows |
| MacClassic, LiquidGlass | macOS |
| Linux/Yaru | Linux |

Cross-platform screenshots are a local developer convenience, not required PR coverage. For example, Windows WinUI changes do **not** require macOS or Linux baseline images, only the appropriate target-platform visual coverage.

Variant pages (WinUIClassic or LiquidGlass) marked "same as reference" in the catalog compare the two themes' rendered output directly instead of storing a separate PNG for the delegating variant.

Before CI owns baseline generation, native themes always compare with tracked images; stale personal copies of those themes are ignored. Non-native themes compare only with personal images.

A missing image from the appropriate set fails with **Missing baseline** without rendering or capturing that variant. A differing image fails with **Visual regression**. There is no missing-local failure for a native theme with a valid tracked image. 

Personal images live directly under `LocalBaselines/{Theme}/`, with no OS subdirectory. When migrating an older local tree, remove the other OS trees **before** moving your current OS's theme folders up one level: `Linux` is both an OS directory name and a theme name. Do not reuse other OS images. Each machine generates its own personal set.

**Baseline approval:** Never create or update tracked or personal baselines for
unfinished styling. They preserve an approved, working appearance against
unintended changes, not intermediate development states. Capture a control's
baselines only after the its appearanced and the control marked done.
During development, keep the control in progress and use functional tests and
temporary inspection screenshots instead.

**Temporary local publishing workflow (until GitHub runners own canonical generation):**

- `--update-baselines` approves intentional changes: native themes write only tracked images; non-native themes write only personal images. It does not create duplicate native personal images.
- Review and commit only intentional target-platform changes in `Screenshots/Baseline/`. The rest remain in gitignored `LocalBaselines/`.
- Only when explicitly requested for approved appearances, use `./devtest visual --initialize-local-baselines`. Do not initialize a full set containing unfinished controls. This is **capture-only**: it writes non-native personal screenshots without comparing images or running WinUI reference-theme identity checks. Tracked images are never written or tested in this operation.
- If `LocalBaselines` is non-empty, the command warns and requires typing `y` before overwriting selected non-native images. Any other answer or end of input cancels before capture. Unselected images remain unchanged; use the unfiltered command for a full set. Agents must surface this overwrite confirmation to the user and must not answer it automatically or pipe `y` without explicit overwrite approval.
- Agents must not ask to initialize the full development set at session startup or generate baselines while styling is still being revised.
- Personal images are worktree-specific: do not automatically copy or share them via worktree setup. Existing images are not refreshed automatically after a rebase or merge; review intentional changes before updating them.

The planned GitHub workflow will replace this temporary local publishing step. See [the CI proposal](docs/visual-regression-ci-proposal.md).

> **Note:** We're showing single quotes here, since in interactive `bash`/`zsh` (Linux/Mac), `!` triggers history expansion, so the following term is interpreted as a history variable, unless the filter string is single-quoted (`'...'`) instead of double-quoted. However, on Windows only PowerShell supports the single quotes - so you might want to get used to double quotes if you're always on Windows.


### Usage
- `dotnet test` - runs all tests
- `dotnet test --filter 'DisplayName~VisualRegressionTests'` - runs only visual regression tests
- `dotnet test --filter 'DisplayName!~VisualRegressionTests'` - runs only non-visual tests
- `dotnet test --filter 'DisplayName~DevExpress'` - runs tests for all controls implemented in DevExpress
- `dotnet test --filter 'DisplayName~Button'` - runs tests for Button under each of the themes it's implemented in
- `dotnet test --list-tests` - lists all test cases

#### Combining `DisplayName` filters
The xUnit/VSTest filter syntax uses `&` for AND, `|` for OR and `!` for NOT. 

- `dotnet test --filter 'DisplayName~Button&DisplayName~DevExpress'` - runs only tests whose display name contains both `Button` and `DevExpress`
- `dotnet test --filter 'DisplayName~ContextMenu|DisplayName~MenuFlyout'` - runs tests containing either `ContextMenu` or `MenuFlyout`
- `dotnet test --filter 'DisplayName~Button&DisplayName!~HyperlinkButton'` - runs tests containing `Button` but excluding `HyperlinkButton`


🆕 **Shorthand command & cleaner output:**
- `./devtest` (macOS/Linux/Git Bash) or `.\devtest` (Windows PowerShell/CMD) - runs all tests with a succinct summary.
- `./devtest visual` - runs all tests in `Devolutions.AvaloniaControls.VisualTests`.
- `./devtest visual --platform win` - runs visual page tests for DevExpress, WinUiClassic, and WinUiMica. Use `mac` for MacClassic/LiquidGlass or `linux` for Linux/Yaru, regardless of the host OS.
- `./devtest nonvisual` - runs all tests in `Devolutions.AvaloniaControls.Tests`.
- `./devtest functional` - alias for `nonvisual`.
- `./devtest --filter EditableCombo` - shorthand for (`DisplayName~EditableCombo`).

`--platform` requires the `visual` preset and cannot be combined with an explicit `--filter`.
It also limits which themes are selected when updating or initializing baselines; the baseline
approval and native/personal routing rules above still apply.

The wrapper prints a visual regression summary for screenshot mismatches and missing
baselines, including the theme, page, and variant. When regressions exist, it shows their
timestamped diff location. Missing baselines
appear first, followed by visual regressions; themes are ordered by target platform.
Reference-theme equality failures are marked `*` in the regression section, with one row per
mismatching light/dark variant. Captured pages with reported failures that exceed the capture height
limit are listed in warnings after the results; missing-baseline cases are not measured.
To test the wrapper summaries and platform filters on macOS/Linux, run
`python3 -m unittest discover -s scripts/tests -p 'test_visual_summary.py'`.
This also tests the PowerShell wrapper when `pwsh` is available.

**Updating baseline screenshots** when changes are intentional:
- `./devtest visual --initialize-local-baselines` - captures non-native personal images without comparisons; asks before overwriting a non-empty personal set.
- `./devtest visual --update-baselines` - updates tracked native images and personal non-native images for intentional changes.
- `./devtest --update-baselines` - runs all projects with baseline updates enabled.
- **macOS/Linux:** `UPDATE_BASELINES=true dotnet test [filters]`
- **Windows (PowerShell):** `$env:UPDATE_BASELINES="true"; dotnet test [filters]; Remove-Item env:UPDATE_BASELINES`
- **Windows (Command Prompt):** `set UPDATE_BASELINES=true && dotnet test [filters] && set UPDATE_BASELINES=`
  
🤍🖤 Baseline comparisons test dark mode only if light mode passes, so a light failure can hide
dark-mode issues. Reference-theme equality comparisons check both variants even if one fails.

## AI Assistant Instructions

If you're an AI assistant (like GitHub Copilot or Claude Code) working on this repository, comprehensive guidelines are available in **[`.claude/CLAUDE.md`](.claude/CLAUDE.md)**.

This includes:
- Repository structure and architecture
- Development workflows and commands  
- Coding standards and best practices
- Version control rules and commit guidelines
- Custom commands for theme switching and development 
