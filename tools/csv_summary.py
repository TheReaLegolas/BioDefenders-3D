# Summarises the match CSVs downloaded from the game (end screen or pause menu → "Download CSV").
#
#   python3 tools/csv_summary.py playtests/            (every .csv in the folder)
#   python3 tools/csv_summary.py a.csv b.csv --out docs/playtest_results.md
#
# Each computer's CSV holds every match saved on it, so the same match can be in several files:
# duplicates (same participant code, match number and start time) are counted once.
# Co-op matches are left out, like in the analysis (design section 14.1). Works with older CSVs too:
# columns that didn't exist yet are just skipped.
import csv
import glob
import os
import statistics
import sys
from collections import Counter, defaultdict


def read_rows(paths):
    files = []
    for p in paths:
        files += sorted(glob.glob(os.path.join(p, "*.csv"))) if os.path.isdir(p) else [p]
    seen, rows = set(), []
    for f in files:
        with open(f, newline="", encoding="utf-8-sig") as fh:
            for r in csv.DictReader(fh):
                key = (r.get("participant_code"), r.get("match_number"), r.get("started_at"))
                if key in seen:
                    continue
                seen.add(key)
                rows.append(r)
    return files, rows


def num(r, col, default=0.0):
    try:
        return float(r.get(col, "") or default)
    except ValueError:
        return default


def has(rows, col):
    return any(col in r and r[col] != "" for r in rows)


def mmss(seconds):
    s = int(round(seconds))
    return f"{s // 60}:{s % 60:02d}"


def mean_of(rows, col):
    """Average over the matches whose CSV has this column (older CSVs don't)."""
    vals = [num(r, col) for r in rows if r.get(col) not in (None, "")]
    return (statistics.mean(vals), vals) if vals else (0.0, [])


def pct(a, b):
    return f"{100 * a / b:.0f}%" if b else "-"


def table(head, body):
    out = ["| " + " | ".join(head) + " |", "|" + "---|" * len(head)]
    out += ["| " + " | ".join(str(c) for c in row) + " |" for row in body]
    return out + [""]


def summarise(rows):
    out = []
    P = out.append
    solo = [r for r in rows if r.get("coop", "0") in ("0", "", "False", "false")]
    left_out = len(rows) - len(solo)
    rows = [r for r in solo if r.get("mode", "attack") == "attack"]
    n = len(rows)
    P(f"**{n} attack matches** by {len({r.get('participant_code') for r in rows})} players"
      + (f" ({left_out} co-op matches left out)" if left_out else "") + ".")
    P("")
    if n == 0:
        return out

    # ---------- Results ----------
    results = Counter(r.get("result", "") for r in rows)
    P("## Results")
    P("")
    out += table(["Result", "Matches", "Share"], [(k or "-", v, pct(v, n)) for k, v in results.most_common()])
    for vac in ("0", "1"):
        sub = [r for r in rows if r.get("vaccinated") == vac]
        if sub:
            wins = sum(r.get("result") == "win" for r in sub)
            P(f"- {'Vaccinated' if vac == '1' else 'Not vaccinated'} Ali: {len(sub)} matches, {wins} wins ({pct(wins, len(sub))}).")
    P("")

    # ---------- Time and progress ----------
    durations = [num(r, "duration_s") for r in rows if num(r, "duration_s") > 0]
    P("## Time and progress")
    P("")
    if durations:
        P(f"- Match length: median **{mmss(statistics.median(durations))}**, shortest {mmss(min(durations))}, longest {mmss(max(durations))}.")
    wins = [num(r, "duration_s") for r in rows if r.get("result") == "win" and num(r, "duration_s") > 0]
    if wins:
        P(f"- Time to win: median **{mmss(statistics.median(wins))}**, fastest {mmss(min(wins))}.")
    days = Counter(int(num(r, "day_reached")) for r in rows)
    P("- Day reached: " + ", ".join(f"day {d}: {c}" for d, c in sorted(days.items())) + ".")
    retreats = [num(r, "retreats") for r in rows]
    P(f"- Retreats per match: average {statistics.mean(retreats):.1f}.")
    P("")

    # ---------- Where and why people lose ----------
    losses = [r for r in rows if r.get("result") == "loss"]
    if losses:
        P("## Where and why people lose")
        P("")
        out += table(["Furthest area", "Losses"], Counter(r.get("furthest_region") or "-" for r in losses).most_common())
        newer = [r for r in losses if "defeat_cause" in r and r["defeat_cause"] is not None]
        if has(newer, "defeat_cause"):
            out += table(["Main cause (defeat_cause)", "Losses"], Counter(r.get("defeat_cause") or "-" for r in newer).most_common())

    # ---------- Playing ----------
    P("## How people play")
    P("")
    forms = Counter()
    for r in rows:
        for part in (r.get("forms_fired") or "").split(";"):
            if "=" in part:
                k, v = part.split("=", 1)
                forms[k] += int(float(v or 0))
    if forms:
        total = sum(forms.values())
        out += table(["Form fired", "Viruses", "Share"], [(k, v, pct(v, total)) for k, v in forms.most_common()])
    for col, head in [("guns_fired", "Gun"), ("specials_used", "Special / item")]:
        c = Counter()
        for r in rows:
            for part in (r.get(col) or "").split(";"):
                if "=" in part:
                    k, v = part.split("=", 1)
                    c[k] += int(float(v or 0))
        if c:
            total = sum(c.values())
            out += table([head, "Times", "Share"], [(k, v, pct(v, total)) for k, v in c.most_common()])
    muts = Counter()
    for r in rows:
        for m in (r.get("mutations") or "").split(";"):
            if m:
                muts[m] += 1
    if muts:
        out += table(["Mutation", "Bought in", "Share of matches"], [(k, v, pct(v, n)) for k, v in muts.most_common()])
    P(f"- Average per match: {statistics.mean(num(r, 'cells_infected') for r in rows):.0f} cells infected, "
      f"{statistics.mean(num(r, 'units_fired') for r in rows):.0f} viruses fired, "
      f"{statistics.mean(num(r, 'commander_deaths') for r in rows):.1f} commander deaths, "
      f"{statistics.mean(num(r, 'coughs') for r in rows):.1f} coughs.")
    P("")

    # ---------- Teaching signals ----------
    P("## Teaching signals")
    P("")
    vaccinated = [r for r in rows if r.get("vaccinated") == "1"]
    if vaccinated:
        used = sum(r.get("mutant_vs_vaccinated") == "1" for r in vaccinated)
        P(f"- Used the mutant against a vaccinated Ali (learning goal 6): **{used} of {len(vaccinated)}** vaccinated matches ({pct(used, len(vaccinated))}).")
    P(f"- Dendritic cells caught: average {mean_of(rows, 'dendritic_caught')[0]:.1f} per match"
      + (f", escaped {mean_of(rows, 'dendritic_escaped')[0]:.1f}." if has(rows, "dendritic_escaped") else "."))
    for col, text in [("cards_shown", "enemy cards shown"), ("calm_cards_shown", "field-notes cards shown"),
                      ("encyclopedia_cards_opened", "encyclopedia cards opened")]:
        avg, vals = mean_of(rows, col)
        if vals:
            P(f"- {text.capitalize()}: average {avg:.1f}, {sum(v > 0 for v in vals)} of {len(vals)} matches had at least one.")
    if has(rows, "antibiotic_event"):
        P(f"- Matches that reached the antibiotic event: {sum(r.get('antibiotic_event') == '1' for r in rows)}.")
    if has(rows, "boss_defeated"):
        P(f"- Boss defeated: {sum(r.get('boss_defeated') == '1' for r in rows)} matches.")
    P("")

    if has(rows, "achievements_earned"):
        ach = Counter()
        for r in rows:
            for a in (r.get("achievements_earned") or "").split(";"):
                if a:
                    ach[a] += 1
        if ach:
            P("## Achievements earned")
            P("")
            out += table(["Achievement", "Times"], ach.most_common())

    # ---------- Per player ----------
    P("## Per player")
    P("")
    per = defaultdict(list)
    for r in rows:
        per[r.get("participant_code") or "-"].append(r)
    body = []
    for code, rs in sorted(per.items()):
        w = [num(r, "duration_s") for r in rs if r.get("result") == "win"]
        body.append((code, len(rs), sum(r.get("result") == "win" for r in rs),
                     max(int(num(r, "day_reached")) for r in rs), mmss(min(w)) if w else "-"))
    out += table(["Code", "Matches", "Wins", "Best day", "Fastest win"], body)
    return out


def main(argv):
    args, out_path = [], None
    i = 0
    while i < len(argv):
        if argv[i] == "--out" and i + 1 < len(argv):
            out_path = argv[i + 1]
            i += 2
        else:
            args.append(argv[i])
            i += 1
    if not args:
        print(__doc__ or "usage: python3 tools/csv_summary.py <folder or csv files> [--out file.md]")
        return 1
    files, rows = read_rows(args)
    lines = ["# Playtest results", "", f"From {len(files)} CSV file(s).", ""] + summarise(rows)
    text = "\n".join(lines)
    if out_path:
        with open(out_path, "w", encoding="utf-8") as fh:
            fh.write(text + "\n")
        print(f"Wrote {out_path}")
    else:
        print(text)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
