# Makes docs/teacher_biology_review.md from docs/biology_to_check.md, grouped by topic for the biology teacher.
# Run from the repo root:  python3 tools/teacher_doc.py
# New facts that aren't in a topic yet land in "Not sorted yet" at the end: add their numbers to TOPICS.
import re

TOPICS = [
    ("1. How viruses (and flu) copy themselves", "Learning goal 1", [1, 2, 3, 37, 43, 44, 45, 64, 87, 97]),
    ("2. Flu's own proteins", "Learning goals 1 and 6", [29, 30, 31, 32, 38, 39, 40, 54, 55, 56, 84, 85, 86, 88, 89, 90, 91]),
    ("3. Mutation, drift and vaccines", "Learning goal 6", [9, 10, 23, 33, 78, 83, 92, 98, 99]),
    ("4. The airway and the first lines of defence", "Learning goal 3", [12, 13, 14, 15, 16, 17, 25, 26, 27, 35, 41, 42, 57, 58, 59, 60, 93, 95]),
    ("5. Innate immunity: fast and general", "Learning goal 4", [4, 5, 28, 34, 46, 48, 49, 51, 52, 62, 63, 65, 66, 67, 68, 72, 94]),
    ("6. Adaptive immunity: slower but specific", "Learning goal 4", [6, 7, 8, 19, 20, 47, 50, 53, 61, 69, 70, 71, 73, 80]),
    ("7. Antibiotics", "Learning goal 5", [11, 21, 24, 96]),
    ("8. Symptoms, spreading and care", "Learning goal 2", [18, 22, 36, 74, 75, 76, 77, 79, 81]),
    ("9. Short game lines that repeat facts above", "", [82]),
]

rows = {}
for line in open("docs/biology_to_check.md", encoding="utf-8"):
    m = re.match(r"^\| (\d+) \|", line)
    if m:
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        fact = cells[1] if len(cells) > 1 else ""
        # Older rows have no "where" column: those facts are planned for later parts of the game.
        where = cells[2] if len(cells) > 3 else "(planned: not in the game yet)"
        rows[int(m.group(1))] = (fact, where)

out = [
    "# Biology review for the teacher",
    "",
    "Pathogen Commander (TÜBİTAK 2204-A). Every biology fact the game uses, grouped by topic.",
    f"{len(rows)} facts. Made from `biology_to_check.md` by `tools/teacher_doc.py`; the numbers match that file.",
    "",
    "**How to check:** mark each line ✅ correct, ⚠️ needs changing (write what), or ❓ unsure.",
    "\"Where\" says where a student meets the fact in the game, so you can judge if the wording fits a high-school student.",
    "",
]
used = set()
for title, goal, nums in TOPICS:
    out += [f"## {title}", ""]
    if goal:
        out += [f"*{goal} (design document section 17).*", ""]
    out += ["| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |", "|---|---|---|---|---|"]
    for n in nums:
        if n in rows:
            fact, where = rows[n]
            out.append(f"| {n} | {fact} | {where} | | |")
            used.add(n)
    out.append("")
rest = sorted(set(rows) - used)
if rest:
    out += ["## Not sorted yet", "", "| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |", "|---|---|---|---|---|"]
    out += [f"| {n} | {rows[n][0]} | {rows[n][1]} | | |" for n in rest]
    out.append("")
out += ["---", "", "Checked by: ____________________   Date: ____________", ""]
open("docs/teacher_biology_review.md", "w", encoding="utf-8").write("\n".join(out))
print(f"{len(rows)} facts, {len(rest)} not sorted.")
