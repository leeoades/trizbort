#!/usr/bin/env python3
"""What a language pack needs doing, and putting translations back into it (Lee, 7 Dec 2026).

The mechanical half of translating (agent-docs/translating.md): this script makes the lists, edits the files and
checks them, so whoever translates (a person or an agent) only decides the words.

  python scripts/lang-todo.py de                 # the to-do list for German, as CSV, on the screen
  python scripts/lang-todo.py de -o de-todo.csv  # ... into a file
  python scripts/lang-todo.py de --since recast-v0.18.0-beta
  python scripts/lang-todo.py de --apply de-todo.csv   # put the filled-in translations into lang/de.json
  python scripts/lang-todo.py --check            # check every pack (the tests check the same)

The to-do list has a row for each string that's:
  missing  in English, with no translation yet
  changed  translated, but its English has changed since --since (by default the newest recast-v tag), so the
           translation may say something the app no longer does
  removed  in the pack, but no longer in English (--apply takes these out)
with the English, the English it had before (changed rows), the translation there is now, and context.csv's where
and notes. Fill in the translation column and give the file back with --apply: rows left empty are skipped, so the
list can be done a screen at a time. --apply checks every translation it writes (the {0} blanks, one access key, the
spaces at each end, the names kept) and writes nothing if any is wrong.
"""

import argparse
import csv
import io
import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
LANG = ROOT / "lang"
SOURCE = "en-GB"

# Names kept as written in every language: the same list as LanguagePackTests.Names.
NAMES = ["Recast", "Trizbort", "Automap", "Inform", "TADS", "ZIL", "Adventuron", "Hugo", "Alan", "Quest", "Markdown",
         "PNG", "PDF", "SVG", "JPEG", "BMP", "GitHub"]

COLUMNS = ["status", "key", "english", "previous_english", "translation", "where", "notes"]


def read_pack(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def write_pack(path, pack, order):
    """The pack's strings in the English file's order, as the repository keeps them (two spaces, LF, UTF-8)."""
    strings = pack["strings"]
    pack["strings"] = {key: strings[key] for key in order if key in strings}
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(pack, ensure_ascii=False, indent=2) + "\n")


def context():
    rows = {}
    with open(LANG / "context.csv", encoding="utf-8", newline="") as f:
        for row in csv.reader(f):
            if row and row[0] != "key":
                rows[row[0]] = row + [""] * (4 - len(row))
    return rows


def english_at(ref):
    """en-GB's strings as they were at a git ref (a tag or commit), or None if git can't say."""
    try:
        text = subprocess.run(["git", "show", f"{ref}:lang/{SOURCE}.json"], cwd=ROOT, capture_output=True, check=True,
                              encoding="utf-8").stdout
        return json.loads(text.lstrip("﻿"))["strings"]
    except (subprocess.CalledProcessError, FileNotFoundError, ValueError):
        return None


def newest_release_tag():
    try:
        return subprocess.run(["git", "describe", "--tags", "--abbrev=0", "--match", "recast-v*"], cwd=ROOT,
                              capture_output=True, check=True, encoding="utf-8").stdout.strip()
    except (subprocess.CalledProcessError, FileNotFoundError):
        return None


def problems(key, english, text):
    """What's wrong with a translation, as the tests see it."""
    found = []
    blanks = lambda s: sorted(re.findall(r"\{\d+\}", s))
    if blanks(text) != blanks(english):
        found.append("keep each {0} blank")
    if text.count("_") > 1:
        found.append("one access key (_) at most")
    lead = lambda s: s[:len(s) - len(s.lstrip())]
    trail = lambda s: s[len(s.rstrip()):]
    if lead(text) != lead(english) or trail(text) != trail(english) or text.count("\n") != english.count("\n"):
        found.append("keep the spaces and line breaks at each end, and the number of line breaks")
    for name in NAMES:
        if re.search(rf"\b{name}\b", english) and not re.search(rf"\b{name}", text):
            found.append(f"keep the name {name}")
    return [f"{key}: {problem}" for problem in found]


def todo(code, since, out):
    english = read_pack(LANG / f"{SOURCE}.json")["strings"]
    pack = read_pack(LANG / f"{code}.json")["strings"]
    before = english_at(since) if since else None
    if since and before is None:
        print(f"Couldn't read lang/{SOURCE}.json at {since}: no 'changed' rows.", file=sys.stderr)
    notes = context()
    rows = []
    for key, text in english.items():
        where, note = notes.get(key, ["", "", "", ""])[2:4]
        if key not in pack:
            rows.append(["missing", key, text, "", "", where, note])
        elif before is not None and key in before and before[key] != text:
            rows.append(["changed", key, text, before[key], pack[key], where, note])
    for key, text in pack.items():
        if key not in english:
            rows.append(["removed", key, "", "", text, "", ""])
    writer = csv.writer(out, lineterminator="\n")
    writer.writerow(COLUMNS)
    writer.writerows(rows)
    counts = {status: sum(1 for row in rows if row[0] == status) for status in ("missing", "changed", "removed")}
    print(f"{code}: {counts['missing']} missing, {counts['changed']} changed since {since or '(no ref)'}, "
          f"{counts['removed']} removed; {len(english)} strings in English.", file=sys.stderr)


def apply(code, todo_file):
    english_pack = read_pack(LANG / f"{SOURCE}.json")
    english = english_pack["strings"]
    path = LANG / f"{code}.json"
    pack = read_pack(path)
    with open(todo_file, encoding="utf-8-sig", newline="") as f:
        rows = list(csv.DictReader(f))
    found, written, removed = [], 0, 0
    for row in rows:
        key, text = row.get("key", ""), row.get("translation", "")
        if row.get("status") == "removed":
            if pack["strings"].pop(key, None) is not None:
                removed += 1
            continue
        if not text or key not in english:
            continue
        found += problems(key, english[key], text)
        if pack["strings"].get(key) != text:
            pack["strings"][key] = text
            written += 1
    if found:
        print("Nothing written: put these right first.", file=sys.stderr)
        print("\n".join(found), file=sys.stderr)
        return 1
    write_pack(path, pack, list(english))
    print(f"lang/{code}.json: {written} written, {removed} removed.", file=sys.stderr)
    return 0


def check():
    english = read_pack(LANG / f"{SOURCE}.json")["strings"]
    found = []
    for path in sorted(LANG.glob("*.json")):
        if path.name == "languages.json" or path.stem == SOURCE:
            continue
        for key, text in read_pack(path)["strings"].items():
            if key in english:
                found += [f"{path.stem} {problem}" for problem in problems(key, english[key], text)]
    print("\n".join(found) if found else "Every pack is fine.", file=sys.stderr)
    return 1 if found else 0


def main():
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("code", nargs="?", help="the language's code, as its file is named: de, fr, en-US ...")
    parser.add_argument("--since", help="git ref to compare the English with (default: the newest recast-v tag)")
    parser.add_argument("-o", "--output", help="write the to-do list here instead of to the screen")
    parser.add_argument("--apply", metavar="CSV", help="put the translations from a filled-in to-do list into the pack")
    parser.add_argument("--check", action="store_true", help="check every pack")
    args = parser.parse_args()
    if args.check:
        return check()
    if not args.code:
        parser.error("give a language code, or --check")
    if not (LANG / f"{args.code}.json").exists():
        parser.error(f"there's no lang/{args.code}.json: copy lang/{SOURCE}.json to start one (lang/README.md)")
    if args.apply:
        if not Path(args.apply).exists():
            parser.error(f"there's no {args.apply}")
        return apply(args.code, args.apply)
    since = args.since or newest_release_tag()
    if args.output:
        with open(args.output, "w", encoding="utf-8", newline="") as out:
            todo(args.code, since, out)
    else:
        todo(args.code, since, sys.stdout)
    return 0


if __name__ == "__main__":
    sys.exit(main())
