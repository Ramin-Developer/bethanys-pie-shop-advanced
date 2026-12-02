import tempfile
import unittest
from pathlib import Path

from coverage import read_report, render_summary, validate_suite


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


if __name__ == "__main__":
    unittest.main()
