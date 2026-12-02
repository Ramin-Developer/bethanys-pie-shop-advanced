#!/usr/bin/env python3
"""Check independent suite-wide Cobertura coverage against agreed floors."""

import argparse
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

THRESHOLDS = {
	"unit": {"lines": 29, "branches": 52},
	"integration": {"lines": 37, "branches": 28},
}


def check_report(suite, path):
	root = ET.parse(path).getroot()
	if root.tag != "coverage":
		raise ValueError(f"Invalid Cobertura root in {path}")

	failures = []
	for metric, minimum in THRESHOLDS[suite].items():
		covered = int(root.attrib[f"{metric}-covered"])
		valid = int(root.attrib[f"{metric}-valid"])
		if valid <= 0 or covered < 0 or covered > valid:
			raise ValueError(f"Invalid {metric} counts in {path}: {covered}/{valid}")
		actual = covered * 100 / valid
		passed = covered * 100 >= minimum * valid
		print(f"{suite} {metric}: {covered}/{valid} ({actual:.2f}%), minimum {minimum}%: "
			  f"{'PASS' if passed else 'FAIL'}")
		if not passed:
			failures.append(f"{suite} {metric}: {covered}/{valid} below {minimum}%")
	return failures


def main():
	parser = argparse.ArgumentParser(description=__doc__)
	parser.add_argument("--input", type=Path, default=Path("TestResults") / "coverage")
	args = parser.parse_args()
	failures = []
	for suite in THRESHOLDS:
		failures.extend(check_report(suite, args.input / f"{suite}.cobertura.xml"))
	if failures:
		raise ValueError("Coverage thresholds not met: " + "; ".join(failures))


if __name__ == "__main__":
	try:
		main()
	except (OSError, ValueError, KeyError, ET.ParseError) as error:
		print(f"Coverage check failed: {error}", file=sys.stderr)
		sys.exit(1)
