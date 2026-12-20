# Summarises the match CSVs downloaded from the game (end screen or pause menu → "Download CSV").
#
#   python3 tools/csv_summary.py playtests/            (every .csv in the folder)
#   python3 tools/csv_summary.py a.csv b.csv --out docs/playtest_results.md
#
# Each computer's CSV holds every match saved on it, so the same match can be in several files:
# duplicates (same participant code, match number and start time) are counted once.
# Co-op matches are left out, like in the analysis (design section 14.1). Works with older CSVs too:
# columns that didn't exist yet are just skipped. Attack and defense matches get their own sections;
# the defense one says which of the levers in docs/balance_defense.md to try first.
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
                if (r.get("participant_code") or "").upper().startswith("ZZ-"):
                    continue  # the editor self-test (SelfTest.cs) plays as ZZ-999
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


def routes(rows):
    """Step 6: matches per route, and the norovirus route's own numbers."""
    out = []
    P = out.append
    attack = [r for r in rows if r.get("mode", "attack") != "defense"]
    by = {}
    for r in attack:
        by.setdefault(r.get("route") or "?", []).append(r)
    noro = by.get("noro", [])
    if len(by) <= 1 and not noro:
        return out
    P("## Routes")
    P("")
    for name, rs in sorted(by.items()):
        wins = sum(1 for r in rs if r.get("result") == "win")
        P(f"- {name}: {len(rs)} matches, {wins} won.")
    if noro:
        def avg(col):
            vals = [float(r.get(col) or 0) for r in noro if r.get(col) not in (None, "")]
            return sum(vals) / len(vals) if vals else 0.0
        washed = [r for r in noro if r.get("vaccinated") in ("1", "True", "true")]
        P(f"- Norovirus: {avg('hand_washes'):.1f} hand washes and {avg('washed_off'):.1f} viruses washed off per match, "
          f"{avg('vomits'):.1f} vomits. {len(washed)} of {len(noro)} played with the proper hand-washing box.")
        stuck = sum(1 for r in noro if r.get("result") == "loss" and r.get("furthest_region") in ("Door handle", "Palm", "Fingertips"))
        if stuck:
            P(f"- {stuck} norovirus losses ended on the hand: the washes may be too strong (Gut settings: rinseShare, washEvery).")
    P("")
    return out


def perf(rows):
    """Step 5 / roadmap #18: frame rate per Graphics setting, so slow machines show up (both modes)."""
    out = []
    P = out.append
    if not has(rows, "fps_avg"):
        return out
    by = {}
    for r in rows:
        try:
            avg, low = int(float(r.get("fps_avg") or 0)), int(float(r.get("fps_low") or 0))
        except ValueError:
            continue
        if avg > 0:
            by.setdefault(r.get("graphics") or "?", []).append((avg, low))
    if not by:
        return out
    P("## Frame rate (roadmap #18)")
    P("")
    for g, v in sorted(by.items()):
        lows = sorted(l for _, l in v)
        P(f"- Frame rate at {g} graphics ({len(v)} matches): average {round(sum(a for a, _ in v) / len(v))} FPS, "
          f"worst 1% low {lows[0]}" + (" (below 30: try Low graphics on that machine)" if lows[0] < 30 else "") + ".")
    P("")
    return out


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
    if has(rows, "guns_open"):
        opened = Counter(r.get("guns_open") or "-" for r in rows if r.get("guns_open") not in (None, ""))
        if len(opened) > 1:
            P("- Guns open at the end (8.6 unlocks are on, so players didn't all have the same guns): "
              + ", ".join(f"{k}: {v}" for k, v in opened.most_common()) + ".")
            P("")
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


def summarise_defense(rows):
    """Defense matches (mode = defense): the numbers docs/balance_defense.md asks for."""
    out = []
    P = out.append
    solo = [r for r in rows if r.get("coop", "0") in ("0", "", "False", "false")]
    rows = [r for r in solo if r.get("mode") == "defense"]
    n = len(rows)
    if n == 0:
        return out
    P("")
    P("# Defense mode")
    P("")
    P(f"**{n} defense matches** by {len({r.get('participant_code') for r in rows})} players.")
    P("")

    P("## Results")
    P("")
    results = Counter(r.get("result", "") for r in rows)
    out += table(["Result", "Matches", "Share"], [(k or "-", v, pct(v, n)) for k, v in results.most_common()])
    losses = [r for r in rows if r.get("result") == "loss"]
    if losses:
        P("- Losses by day: " + ", ".join(f"day {d}: {c}" for d, c in sorted(Counter(int(num(r, "day_reached")) for r in losses).items())) + ".")
    wins = [num(r, "duration_s") for r in rows if r.get("result") == "win" and num(r, "duration_s") > 0]
    if wins:
        P(f"- Time to win: median **{mmss(statistics.median(wins))}** (the sheet expects 5-7 minutes).")
    P("")

    P("## Balance (compare with docs/balance_defense.md)")
    P("")
    lowest, lv = mean_of(rows, "healthy_lowest_pct")
    end, _ = mean_of(rows, "healthy_end_pct")
    spent, sv = mean_of(rows, "energy_spent")
    if lv:
        P(f"- Healthy cells: lowest point average **{lowest:.0f}%**, at the end {end:.0f}% (you lose under 40%).")
    # Energy that came in (start 10, +8 per wave held, +0.25 per virus): the sheet's start numbers.
    left = [10 + 8 * num(r, "waves_survived") + int(0.25 * num(r, "viruses_killed")) - num(r, "energy_spent")
            for r in rows if r.get("energy_spent") not in (None, "")]
    if sv:
        P(f"- Energy spent: average **{spent:.0f}**; left unspent at the end about {statistics.mean(left):.0f} "
          "(estimated with the start numbers; a full match brings in about 96).")
    killed, _ = mean_of(rows, "viruses_killed")
    P(f"- Viruses destroyed: average {killed:.0f} (129 come in over 7 days, plus what infected cells release).")
    carried = [r for r in rows if num(r, "samples_carried") > 0]
    P(f"- Carried a sample to the lymph node: **{len(carried)} of {n}** matches"
      + (f", first carry on day {statistics.median(num(r, 'carry_day') for r in carried):.0f} (median)." if carried else "."))
    fever = [num(r, "fever_s") for r in rows]
    P(f"- Fever used in {sum(f > 0 for f in fever)} of {n} matches (average {statistics.mean(fever):.0f} s).")
    P(f"- Gave the antibiotic: {sum(r.get('antibiotic_used') == '1' for r in rows)} of {n} matches (it does nothing to flu).")
    P("")

    # Which lever to try first: the order in docs/balance_defense.md.
    P("## What to change first")
    P("")
    tips = []
    if lv and lowest < 50:
        tips.append("Too hard: healthy cells dip under 50% on average. Lower `deepLandingShare` (0.2 → 0.1) or give 4 neutrophils per pack.")
    elif lv and lowest > 80:
        tips.append("Too easy: healthy cells stay over 80%. Raise flu `extraPerDay` (3 → 4) or `deepLandingShare` (→ 0.3).")
    if left and statistics.mean(left) > 20:
        tips.append("Energy is left over (over 20 unspent on average): lower `energyPerWave` (8 → 5).")
    if n and len(carried) < n / 2:
        tips.append("Most players never carry a sample: the radio line or the SAMPLE marker needs to be louder.")
    if not tips:
        tips.append("Nothing stands out yet. Keep the numbers and test with more players.")
    for t in tips:
        P(f"- {t}")
    P("")

    P("## Per player")
    P("")
    per = defaultdict(list)
    for r in rows:
        per[r.get("participant_code") or "-"].append(r)
    body = []
    for code, rs in sorted(per.items()):
        body.append((code, len(rs), sum(r.get("result") == "win" for r in rs),
                     max(int(num(r, "day_reached")) for r in rs),
                     f"{min(num(r, 'healthy_lowest_pct') for r in rs):.0f}%",
                     sum(num(r, "samples_carried") > 0 for r in rs)))
    out += table(["Code", "Matches", "Wins", "Best day", "Lowest healthy", "Matches with a carry"], body)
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
    lines = ["# Playtest results", "", f"From {len(files)} CSV file(s).", ""] + summarise(rows) + summarise_defense(rows) + routes(rows) + perf(rows)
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
