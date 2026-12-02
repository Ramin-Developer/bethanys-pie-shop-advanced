import contextlib
import io
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

from scripts.check_coverage import check_report
from scripts.coverage import read_report, render_summary, validate_suite


class CoverageReportTests(unittest.TestCase):
    def test_summary_keeps_suites_separate_and_shows_absent_projects(self):
        summary = render_summary({
            "unit": {"BethanysPieShop.Common": (0.25, 0.125)},
            "integration": {"BethanysPieShop.Common": (0.75, 0.5)},
        })
        self.assertIn("| BethanysPieShop.Common | 25.0% / 12.5% | 75.0% / 50.0% |", summary)
        self.assertIn("| BethanysPieShop.Admin | Not instrumented | Not instrumented |", summary)

    def test_report_rejects_empty_instrumentation(self):
        with tempfile.TemporaryDirectory() as directory:
            report = Path(directory) / "coverage.xml"
            report.write_text('<coverage lines-covered="0"><packages /></coverage>', encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "empty coverage"):
                read_report(report)

    def test_report_reads_project_rates_and_rejects_invalid_values(self):
        with tempfile.TemporaryDirectory() as directory:
            report = Path(directory) / "coverage.xml"
            report.write_text('<coverage lines-covered="1"><packages><package name="Example" line-rate="0.5" branch-rate="0.25" /></packages></coverage>', encoding="utf-8")
            self.assertEqual({"Example": (0.5, 0.25)}, read_report(report))
            report.write_text('<coverage lines-covered="1"><packages><package name="Example" line-rate="2" branch-rate="0.25" /></packages></coverage>', encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Invalid coverage rate"):
                read_report(report)

    def test_suite_rejects_missing_or_uncovered_target_assembly(self):
        with self.assertRaisesRegex(ValueError, "BusinessLogic"):
            validate_suite("unit", {})
        with self.assertRaisesRegex(ValueError, "WebApi"):
            validate_suite("integration", {"BethanysPieShop.WebApi": (0, 0)})
        validate_suite("integration", {"BethanysPieShop.WebApi": (0.25, 0)})


class CoverageGateTests(unittest.TestCase):
    def write_report(self, directory, suite, lines_covered, lines_valid, branches_covered, branches_valid):
        path = Path(directory) / f"{suite}.cobertura.xml"
        path.write_text(
            f'<coverage lines-covered="{lines_covered}" lines-valid="{lines_valid}" '
            f'branches-covered="{branches_covered}" branches-valid="{branches_valid}" />',
            encoding="utf-8",
        )
        return path

    def test_exact_floors_pass_for_both_suites(self):
        with tempfile.TemporaryDirectory() as directory, contextlib.redirect_stdout(io.StringIO()):
            unit = self.write_report(directory, "unit", 29, 100, 52, 100)
            integration = self.write_report(directory, "integration", 37, 100, 28, 100)
            self.assertEqual([], check_report("unit", unit))
            self.assertEqual([], check_report("integration", integration))

    def test_below_floor_fails_even_when_display_rounds_up(self):
        with tempfile.TemporaryDirectory() as directory, contextlib.redirect_stdout(io.StringIO()):
            unit = self.write_report(directory, "unit", 28999, 100000, 51999, 100000)
            integration = self.write_report(directory, "integration", 36999, 100000, 27999, 100000)
            self.assertEqual(2, len(check_report("unit", unit)))
            self.assertEqual(2, len(check_report("integration", integration)))

    def test_invalid_or_missing_counts_are_rejected(self):
        with tempfile.TemporaryDirectory() as directory, contextlib.redirect_stdout(io.StringIO()):
            for values in [(1, 0, 1, 1), (-1, 10, 1, 1), (11, 10, 1, 1), (1, 1, 0, 0)]:
                with self.subTest(values=values):
                    path = self.write_report(directory, "unit", *values)
                    with self.assertRaisesRegex(ValueError, "Invalid .* counts"):
                        check_report("unit", path)
            path.write_text('<coverage lines-covered="1" />', encoding="utf-8")
            with self.assertRaises(KeyError):
                check_report("unit", path)
            path.write_text('<invalid />', encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Invalid Cobertura root"):
                check_report("unit", path)

    def test_cli_requires_both_reports_and_returns_failure(self):
        script = Path(__file__).with_name("check_coverage.py")
        with tempfile.TemporaryDirectory() as directory:
            self.write_report(directory, "unit", 29, 100, 52, 100)
            missing = subprocess.run([sys.executable, str(script), "--input", directory],
                                     capture_output=True, text=True, check=False)
            self.assertNotEqual(0, missing.returncode)
            self.assertIn("Coverage check failed", missing.stderr)
            self.write_report(directory, "integration", 36, 100, 28, 100)
            below = subprocess.run([sys.executable, str(script), "--input", directory],
                                   capture_output=True, text=True, check=False)
            self.assertNotEqual(0, below.returncode)
            self.assertIn("integration lines", below.stderr)
            self.write_report(directory, "integration", 37, 100, 28, 100)
            success = subprocess.run([sys.executable, str(script), "--input", directory],
                                     capture_output=True, text=True, check=False)
            self.assertEqual(0, success.returncode, success.stderr)
            self.assertIn("integration branches: 28/100 (28.00%), minimum 28%: PASS", success.stdout)


if __name__ == "__main__":
    unittest.main()
