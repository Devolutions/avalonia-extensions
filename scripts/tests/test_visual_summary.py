import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
ANSI = re.compile(r"\x1b\[[0-9;?]*[A-Za-z]")


@unittest.skipIf(os.name == "nt", "The fake dotnet executable requires a POSIX shell")
class VisualSummaryTests(unittest.TestCase):
    def run_wrapper(self, wrapper, failures, strip_ansi=True):
        with tempfile.TemporaryDirectory() as directory:
            directory = Path(directory)
            dotnet = directory / "dotnet"
            dotnet.write_text(
                "#!/bin/sh\n"
                "case \" $* \" in\n"
                "  *' --list-tests '*) printf 'Test run for fake\\n    fake test\\n'; exit 0 ;;\n"
                "esac\n"
                "cat \"$FAKE_TEST_OUTPUT\"\n"
                "exit 1\n"
            )
            dotnet.chmod(0o755)
            output = directory / "output"
            failures = [
                line + " Run ./devtest visual --update-baselines to generate personal baselines."
                if line.startswith("No baseline found for ") and "Saved screenshot to " in line else line
                for line in failures
            ]
            output.write_text(
                "\n".join(failures)
                + "\nFailed! - Failed: 1, Passed: 0, Skipped: 0, Total: 1, Duration: 1 Seconds - fake\n"
            )
            environment = os.environ.copy()
            environment["PATH"] = str(directory) + os.pathsep + environment["PATH"]
            environment["FAKE_TEST_OUTPUT"] = str(output)
            for variable in ("UPDATE_BASELINES", "INITIALIZE_LOCAL_BASELINES", "OVERWRITE_LOCAL_BASELINES"):
                environment.pop(variable, None)
            result = subprocess.run(wrapper, cwd=ROOT, env=environment, capture_output=True, text=True, timeout=30)
            self.assertEqual(1, result.returncode, result.stdout + result.stderr)
            self.assertEqual("", result.stderr)
            return ANSI.sub("", result.stdout) if strip_ansi else result.stdout

    def wrappers(self):
        yield ["bash", str(ROOT / "scripts/test.sh"), "visual"]
        if shutil.which("pwsh"):
            yield ["pwsh", "-NoProfile", "-File", str(ROOT / "scripts/test.ps1"), "visual"]

    def test_sections_and_platform_theme_order(self):
        failures = [
            "Visual regression detected for [Linux] ZPage - Light. Baseline: baseline. Diff saved to ../../../Screenshots/Test-Diffs/2026-12-16__18-02/Linux",
            "No baseline found for [Linux] ZPage - Light. Expected: baseline. Saved screenshot to test path.png.",
            "No baseline found for [LiquidGlass] BPage - Light. Expected: baseline. Saved screenshot to test path.png.",
            "No baseline found for [MacClassic] ZPage - Light. Expected: baseline. Saved screenshot to test path.png.",
            "No baseline found for [WinUiMica] ZPage - Light. Expected: baseline. Saved screenshot to test path.png.",
            "No baseline found for [DevExpress] ZPage - Light. Expected: baseline. Saved screenshot to test path.png.",
            "No baseline found for [WinUiClassic] ZPage - Light. Expected: baseline. Saved screenshot to test path.png.",
            "No baseline found for [FutureTheme] ZPage - Light. Expected: baseline. Saved screenshot to test path.png.",
            "No baseline found for [MacClassic] APage - Dark. DesiredH=3456. Expected: baseline. Saved screenshot to test path.png.",
            "Visual regression detected for [DevExpress] APage - Dark. DesiredH=3456. Diff saved to ../../../Screenshots/Test-Diffs/2026-12-16__18-02/DevExpress",
        ]
        failures.append(failures[0])

        for wrapper in self.wrappers():
            with self.subTest(wrapper=wrapper[0]):
                output = self.run_wrapper(wrapper, failures)
                missing = output.index("\nMissing Baselines\n")
                regression = output.index("\nVisual Regressions\n")
                self.assertLess(missing, regression)
                missing_rows = re.findall(r"^\[([^]]+)\]\s+(\S+)", output[missing:regression], re.MULTILINE)
                self.assertEqual(
                    [("DevExpress", "ZPage"), ("WinUiClassic", "ZPage"), ("WinUiMica", "ZPage"),
                     ("MacClassic", "APage"), ("MacClassic", "ZPage"), ("LiquidGlass", "BPage"),
                     ("Linux", "ZPage"), ("FutureTheme", "ZPage")],
                    missing_rows,
                )
                regression_rows = re.findall(r"^\[([^]]+)\]\s+(\S+)", output[regression:], re.MULTILINE)
                self.assertEqual([("DevExpress", "APage"), ("Linux", "ZPage")], regression_rows)
                self.assertRegex(output[missing:regression], r"\[DevExpress\][^\n]*\n\n\[WinUiClassic\]")
                self.assertRegex(output[missing:regression], r"\[MacClassic\][^\n]*APage[^\n]*\n\[MacClassic\][^\n]*ZPage")
                self.assertRegex(output[regression:], r"\[DevExpress\][^\n]*\n\n\[Linux\]")
                warning = "Page APage exceeds the maximal capture height of 3000 units - some differences may be hidden."
                self.assertEqual(1, output.count(warning))
                self.assertGreater(output.index(warning), regression)
                self.assertNotIn("DesiredH", output)
                location = "Diffs are saved under ../../../Screenshots/Test-Diffs/2026-12-16__18-02"
                self.assertEqual(1, output.count(location))
                self.assertLess(output.index(location), missing)
                self.assertNotIn("test path.png", output)
                self.assertNotIn("2026-12-16__18-02/Linux", output)
                self.assertNotIn("2026-12-16__18-02/DevExpress", output)

    def test_empty_sections_are_not_printed(self):
        missing = "No baseline found for [Linux] Page - Light. Expected: baseline. Saved screenshot to test.png."
        regression = "Visual regression detected for [Linux] Page - Light. Diff saved to diff"
        for wrapper in self.wrappers():
            for failures, present, absent in [
                ([missing], "\nMissing Baselines\n", "\nVisual Regressions\n"),
                ([regression], "\nVisual Regressions\n", "\nMissing Baselines\n"),
                ([], None, "\nVisual regression summary\n"),
            ]:
                with self.subTest(wrapper=wrapper[0], failures=failures):
                    output = self.run_wrapper(wrapper, failures)
                    if present:
                        self.assertIn(present, output)
                    self.assertNotIn(absent, output)
                    self.assertNotIn("exceeds the maximal capture height", output)

    def test_missing_baseline_without_capture_is_reported(self):
        failures = [
            "No baseline found for [Linux] ZPage - Light. Expected: missing baseline.png.",
            "No baseline found for [MacClassic] APage - Dark. Expected: another baseline.png.",
        ]
        for wrapper in self.wrappers():
            with self.subTest(wrapper=wrapper[0]):
                output = self.run_wrapper(wrapper, failures + failures[:1])
                self.assertIn("\nMissing Baselines\n", output)
                self.assertNotIn("\nVisual Regressions\n", output)
                self.assertEqual(
                    [("MacClassic", "APage"), ("Linux", "ZPage")],
                    re.findall(r"^\[([^]]+)\]\s+(\S+)", output, re.MULTILINE),
                )
                self.assertNotIn("Diffs are saved under", output)
                self.assertNotIn("exceeds the maximal capture height", output)

    def test_section_headings_and_colors(self):
        failures = [
            "No baseline found for [Linux] MissingPage - Light. Expected: missing.png.",
            "Visual regression detected for [MacClassic] ChangedPage - Light. Diff saved to diff",
        ]
        for wrapper in self.wrappers():
            with self.subTest(wrapper=wrapper[0]):
                output = self.run_wrapper(wrapper, failures, strip_ansi=False)
                for color, heading, theme in [
                    ("38;2;173;216;230;1", "Missing Baselines", "Linux"),
                    ("33;1", "Visual Regressions", "MacClassic"),
                ]:
                    prefix = f"\x1b[{color}m"
                    self.assertIn(f"{prefix}{heading}\x1b[0m\n{prefix}{'-' * len(heading)}\x1b[0m\n", output)
                    self.assertIn(f"{prefix}[{theme}]", output)

    def test_reference_comparisons_are_marked_and_explained(self):
        footnote = "* Pages where WinUiClassic should be identical to WinUiMica are directly compared against WinUiMica renderings, not stored baselines."
        equality = [
            "Visual regression detected for [WinUiClassic] CheckBoxDemo * - Light. Diff saved to diff",
            "Visual regression detected for [WinUiClassic] CheckBoxDemo * - Dark. Diff saved to diff",
        ]
        ordinary = "Visual regression detected for [WinUiClassic] ExpanderDemo - Light. Diff saved to diff"
        next_theme = "Visual regression detected for [WinUiMica] ButtonDemo - Light. Diff saved to diff"
        for wrapper in self.wrappers():
            for failures in (equality + [ordinary, next_theme], equality + [ordinary]):
                with self.subTest(wrapper=wrapper[0], failures=failures):
                    output = self.run_wrapper(wrapper, failures + equality[:1])
                    self.assertRegex(output, r"\[WinUiClassic\]\s+CheckBoxDemo \*\s+Dark")
                    self.assertRegex(output, r"\[WinUiClassic\]\s+CheckBoxDemo \*\s+Light")
                    self.assertRegex(output, r"\[WinUiClassic\]\s+ExpanderDemo\s+Light")
                    self.assertEqual(1, output.count(footnote))
                    self.assertGreater(output.index(footnote), output.index("ExpanderDemo"))
                    if next_theme in failures:
                        self.assertLess(output.index(footnote), output.index("[WinUiMica]"))
            with self.subTest(wrapper=wrapper[0], failures="ordinary"):
                self.assertNotIn(footnote, self.run_wrapper(wrapper, [ordinary]))

    def test_multiple_diff_locations_and_windows_paths(self):
        failures = [
            r"Visual regression detected for [Linux] APage - Light. Diff saved to C:\Screenshots\Test-Diffs\2026-12-16__18-02\Linux",
            "Visual regression detected for [MacClassic] BPage - Light. Diff saved to /Screenshots/Test-Diffs/2026-12-16__18-03/MacClassic",
        ]
        for wrapper in self.wrappers():
            with self.subTest(wrapper=wrapper[0]):
                output = self.run_wrapper(wrapper, failures)
                self.assertIn(r"Diffs are saved under C:\Screenshots\Test-Diffs\2026-12-16__18-02", output)
                self.assertIn("Diffs are saved under /Screenshots/Test-Diffs/2026-12-16__18-03", output)


@unittest.skipIf(os.name == "nt", "The fake dotnet executable requires a POSIX shell")
class VisualPlatformTests(unittest.TestCase):
    def wrappers(self):
        yield "bash", []
        if shutil.which("pwsh"):
            yield "pwsh", ["-NoProfile", "-File"]

    def run_platform(self, executable, prefix, arguments):
        with tempfile.TemporaryDirectory() as directory:
            directory = Path(directory)
            script = directory / ("test.ps1" if executable == "pwsh" else "test.sh")
            shutil.copyfile(ROOT / "scripts" / script.name, script)
            dotnet = directory / "dotnet"
            dotnet.write_text(
                "#!/bin/sh\n"
                "printf '%s\\n' '__CALL__' \"$@\" >> \"$FAKE_TEST_ARGS\"\n"
                "printf 'UPDATE=%s\\nINITIALIZE=%s\\n' \"${UPDATE_BASELINES-}\" \"${INITIALIZE_LOCAL_BASELINES-}\" >> \"$FAKE_TEST_ARGS\"\n"
                "case \" $* \" in\n"
                "  *' --list-tests '*) printf 'Test run for fake\\n    fake test\\n'; exit 0 ;;\n"
                "esac\n"
                "printf 'Passed! - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: 1 Seconds - fake\\n'\n"
            )
            dotnet.chmod(0o755)
            log = directory / "args"
            environment = os.environ.copy()
            environment["PATH"] = str(directory) + os.pathsep + environment["PATH"]
            environment["FAKE_TEST_ARGS"] = str(log)
            for variable in ("UPDATE_BASELINES", "INITIALIZE_LOCAL_BASELINES", "OVERWRITE_LOCAL_BASELINES"):
                environment.pop(variable, None)
            result = subprocess.run(
                [executable, *prefix, str(script), *arguments],
                cwd=ROOT, env=environment, capture_output=True, text=True, timeout=30,
            )
            calls = log.read_text().split("__CALL__\n")[1:] if log.exists() else []
            return result, [call.splitlines() for call in calls]

    def test_platform_selects_themes_for_discovery_and_execution(self):
        platforms = {
            "win": {"DevExpress", "WinUiClassic", "WinUiMica"},
            "mac": {"MacClassic", "LiquidGlass"},
            "linux": {"Linux"},
        }
        for executable, prefix in self.wrappers():
            for platform, expected in platforms.items():
                with self.subTest(wrapper=executable, platform=platform):
                    result, calls = self.run_platform(executable, prefix, ["visual", "--platform", platform])
                    self.assertEqual(0, result.returncode, result.stdout + result.stderr)
                    self.assertEqual(2, len(calls))
                    self.assertIn("--list-tests", calls[0])
                    for call in calls:
                        expression = call[call.index("--filter") + 1]
                        self.assertTrue(expression.startswith("FullyQualifiedName~VisualRegressionTests.TestPage&"))
                        self.assertEqual(expected, set(re.findall(r"DisplayName~%2C themeName: %22([^%]+)%22", expression)))

    def test_platform_combines_with_capture_initialization(self):
        for executable, prefix in self.wrappers():
            with self.subTest(wrapper=executable):
                result, calls = self.run_platform(executable, prefix, [
                    "visual", "--platform=MAC", "--initialize-local-baselines",
                ])
                self.assertEqual(0, result.returncode, result.stdout + result.stderr)
                self.assertEqual(2, len(calls))
                for call in calls:
                    self.assertEqual(1, call.count("--filter"))
                    self.assertIn("INITIALIZE=true", call)
                    expression = call[call.index("--filter") + 1]
                    self.assertIn("DisplayName~%2C themeName: %22MacClassic%22", expression)
                    self.assertTrue(expression.endswith("&FullyQualifiedName~VisualRegressionTests.TestPage"))

    def test_platform_combines_with_baseline_update(self):
        for executable, prefix in self.wrappers():
            with self.subTest(wrapper=executable):
                result, calls = self.run_platform(executable, prefix, [
                    "visual", "--platform", "win", "--update-baselines",
                ])
                self.assertEqual(0, result.returncode, result.stdout + result.stderr)
                self.assertEqual(2, len(calls))
                for call in calls:
                    self.assertIn("UPDATE=true", call)
                    expression = call[call.index("--filter") + 1]
                    self.assertIn("DisplayName~%2C themeName: %22WinUiMica%22", expression)

    def test_invalid_platform_arguments_fail_before_running_tests(self):
        cases = [
            (["visual", "--platform"], "requires win, mac, or linux"),
            (["visual", "--platform="], "Unknown platform"),
            (["visual", "--platform", "other"], "Unknown platform"),
            (["visual", "--platform", "win", "--platform", "mac"], "only once"),
            (["--platform", "win"], "requires the visual preset"),
            (["nonvisual", "--platform", "win"], "requires the visual preset"),
            (["visual", "--platform", "win", "--filter", "Button"], "explicit --filter"),
        ]
        for executable, prefix in self.wrappers():
            for arguments, message in cases:
                with self.subTest(wrapper=executable, arguments=arguments):
                    result, calls = self.run_platform(executable, prefix, arguments)
                    self.assertNotEqual(0, result.returncode)
                    self.assertIn(message, result.stderr)
                    self.assertEqual([], calls)


if __name__ == "__main__":
    unittest.main()
