#!/usr/bin/env python3
"""Collect separate Coverlet reports and summarize coverage by assembly."""

import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent
SUITES = {
    "unit": ("BethanysPieShopAdvanced.UnitTests", "BethanysPieShop.UnitTests.dll"),
    "integration": ("BethanysPieShopAdvanced.IntegrationTests", "BethanysPieShop.IntegrationTests.dll"),
}
PROJECTS = (
    "BethanysPieShop.Admin",
    "BethanysPieShop.AppHost",
    "BethanysPieShop.BusinessLogic",
    "BethanysPieShop.Common",
    "BethanysPieShop.DataAccess",
    "BethanysPieShop.Shared",
    "BethanysPieShop.WebApi",
)


def collector_path():
    props = ET.parse(ROOT / "Directory.Packages.props")
    versions = [item.get("Version") for item in props.findall(".//PackageVersion")
                if item.get("Include") == "coverlet.collector"]
    if len(versions) != 1 or not versions[0]:
        raise ValueError("Expected one centrally managed coverlet.collector version")
    packages = Path(os.environ.get("NUGET_PACKAGES", Path.home() / ".nuget" / "packages"))
    path = packages / "coverlet.collector" / versions[0].lower() / "build" / "netstandard2.0"
    if not path.is_dir():
        raise FileNotFoundError(f"Coverlet collector not found at {path}; restore the solution first")
    return path


def read_report(path):
    root = ET.parse(path).getroot()
    if root.tag != "coverage" or int(root.attrib["lines-covered"]) <= 0:
        raise ValueError(f"Missing or empty coverage in {path}")
    packages = {}
    for package in root.findall("./packages/package"):
        name = package.attrib["name"]
        if name in packages:
            raise ValueError(f"Duplicate package {name} in {path}")
        rates = tuple(float(package.attrib[key]) for key in ("line-rate", "branch-rate"))
        if any(not 0 <= rate <= 1 for rate in rates):
            raise ValueError(f"Invalid coverage rate for {name} in {path}")
        packages[name] = rates
    if not packages:
        raise ValueError(f"No coverage packages in {path}")
    return packages


def validate_suite(suite, report):
    expected = "BethanysPieShop.BusinessLogic" if suite == "unit" else "BethanysPieShop.WebApi"
    if expected not in report or report[expected][0] <= 0:
        raise ValueError(f"{suite} report has no covered lines for {expected}")


def render_summary(reports):
    names = sorted(set(PROJECTS).union(*(set(report) for report in reports.values())))
    lines = [
        "## Coverage by project",
        "",
        "Separate suite results (line / branch); percentages are not combined.",
        "Not instrumented means the assembly was absent from that suite's report.",
        "Coverlet default exclusions apply; generated and migration code is included.",
        "",
        "| Assembly | Unit | Integration |",
        "| --- | ---: | ---: |",
    ]
    for name in names:
        cells = []
        for suite in SUITES:
            rates = reports[suite].get(name)
            cells.append("Not instrumented" if rates is None else
                         f"{rates[0] * 100:.1f}% / {rates[1] * 100:.1f}%")
        lines.append(f"| {name} | {cells[0]} | {cells[1]} |")
    return "\n".join(lines) + "\n"


def collect_suite(suite, collector, configuration, workdir):
    project, assembly = SUITES[suite]
    dll = ROOT / project / "bin" / configuration / "net10.0" / assembly
    if not dll.is_file():
        raise FileNotFoundError(f"Test assembly not found: {dll}; build the solution first")
    result_dir = workdir / suite
    result_dir.mkdir()
    command = ["dotnet", "vstest", str(dll), f"--TestAdapterPath:{collector}",
               "--collect:XPlat Code Coverage", f"--ResultsDirectory:{result_dir}",
               "--logger:trx;LogFileName=results.trx"]
    subprocess.run(command, cwd=ROOT, check=True)
    results = list(result_dir.rglob("results.trx"))
    if len(results) != 1:
        raise ValueError(f"Expected one test result for {suite}, found {len(results)}")
    trx = ET.parse(results[0]).getroot()
    counters = trx.find(".//{*}ResultSummary/{*}Counters")
    if counters is None or int(counters.attrib["executed"]) <= 0 or int(counters.attrib["failed"]) != 0:
        raise ValueError(f"No successful test execution for {suite}: {results[0]}")
    reports = list(result_dir.glob("*/coverage.cobertura.xml"))
    if len(reports) != 1:
        raise ValueError(f"Expected one coverage report for {suite}, found {len(reports)}")
    return reports[0]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--configuration", default="Release")
    parser.add_argument("--output", type=Path, default=ROOT / "TestResults" / "coverage")
    args = parser.parse_args()
    collector = collector_path()
    with tempfile.TemporaryDirectory(prefix="pie-shop-coverage-") as temporary:
        workdir = Path(temporary)
        files = {suite: collect_suite(suite, collector, args.configuration, workdir) for suite in SUITES}
        reports = {suite: read_report(path) for suite, path in files.items()}
        for suite, report in reports.items():
            validate_suite(suite, report)
        summary = render_summary(reports)
        args.output.mkdir(parents=True, exist_ok=True)
        for suite, path in files.items():
            shutil.copyfile(path, args.output / f"{suite}.cobertura.xml")
        (args.output / "summary.md").write_text(summary, encoding="utf-8")
        print(summary)
        if os.environ.get("GITHUB_STEP_SUMMARY"):
            with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as destination:
                destination.write(summary)


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError, ET.ParseError, subprocess.CalledProcessError) as error:
        print(f"Coverage collection failed: {error}", file=sys.stderr)
        sys.exit(1)
