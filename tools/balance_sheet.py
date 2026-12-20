# Prints the balance tables in docs/balance.md from the current asset values.
# Run from the repo root:  python3 tools/balance_sheet.py game/Assets/Game
# Gun numbers are the code defaults in WeaponSettings.cs (the Weapon settings asset does not store them yet).
import re, glob, os, math, sys
root = sys.argv[1]
def load(p):
    d = {}
    for line in open(p, encoding='utf-8'):
        m = re.match(r'^  (\w+): (.*)$', line.rstrip('\n'))
        if m: d[m.group(1)] = m.group(2)
    return d
guid2 = {}
units = {}
for p in glob.glob(root + '/Data/Units/*.asset'):
    g = re.search(r'guid: (\w+)', open(p + '.meta').read()).group(1)
    d = load(p); guid2[g] = d; units[d['displayName']] = d
def f(d, k, dv=0.0):
    try: return float(d.get(k, dv))
    except: return dv
guns = [("Rifle", 1, 20, 0.22), ("Shotgun", 4, 14, 0.75), ("Sniper", 1, 60, 1.1)]
wave = open(root + '/Data/Wave settings.asset').read()
growth = float(re.search(r'healthGrowthPerDay: ([\d.]+)', wave).group(1))
entries = re.findall(r'- unit: \{fileID: \d+, guid: (\w+), type: 2\}\s+firstDay: (\d+)\s+baseCount: (\d+)\s+extraPerDay: ([\d.]+)\s+maxCount: (\d+)', wave)
out = []
P = out.append
P("## Immune cells: health and time to kill\n")
P("Health on day 1 and day 8 (health grows %d%% per day). Shots = shots to kill one cell with that gun if every virus hits; every virus fired is one from your army. Seconds = time to kill at the gun's fire rate.\n" % round(growth*100))
P("| Cell | Health d1 | Health d8 | Rifle shots / s | Shotgun shots (viruses) / s | Sniper shots / s | Speed | Points on kill |")
P("|---|---|---|---|---|---|---|---|")
order = ["Neutrophil","Macrophage","Mast cell","Dendritic cell","Killer T cell","Plasma cell","Antibodies","Alveolar macrophage","Giant alveolar macrophage"]
for name in order:
    d = units.get(name)
    if not d: continue
    hp1 = f(d,'maxHealth'); boss = d.get('isBoss','0') == '1'
    hp8 = hp1 if boss or name=="Alveolar macrophage" else hp1*(1+growth*7)
    cells=[]
    for gname,pel,dmg,cd in guns:
        per = pel*dmg
        s1 = math.ceil(hp1/per); s8 = math.ceil(hp8/per)
        cost = f"{s1}" if pel==1 else f"{s1} ({s1*pel})"
        cost8 = f"{s8}" if pel==1 else f"{s8} ({s8*pel})"
        cells.append(f"{cost} / {(s1-1)*cd:.1f}s → d8 {cost8} / {(s8-1)*cd:.1f}s")
    P(f"| {name} | {hp1:g} | {hp8:g} | {cells[0]} | {cells[1]} | {cells[2]} | {f(d,'moveSpeed'):g} | {f(d,'pointsOnKill'):g} |")
P("\n## Damage to you (commander: 100 health, +4 per second)\n")
P("| Cell | Attack | Hit | Shots | Cycle (windup + recharge) | Damage per second if every shot hits |")
P("|---|---|---|---|---|---|")
atk = {0:"None",1:"Granule burst",2:"Antibody sniper",3:"Histamine blast",4:"Grab",5:"Assassin"}
for name in order:
    d = units.get(name)
    if not d: continue
    a = int(f(d,'attack'))
    if a in (0,5): continue
    sd = f(d,'shotDamage'); sc = max(1,int(f(d,'shotCount',1))); cyc = f(d,'attackWindup')+f(d,'attackRecharge')
    if a == 4: sc = 1
    P(f"| {name} | {atk[a]} | {sd:g} | {sc} | {cyc:.1f}s | {sd*sc/cyc:.1f} |")
P("\n## Waves: how many cells come each day\n")
names = []
for g,fd,bc,ex,mx in entries:
    names.append((guid2[g]['displayName'], int(fd), int(bc), float(ex), int(mx), f(guid2[g],'maxHealth')))
P("| Day | " + " | ".join(n[0] for n in names) + " | Cells | Total health |")
P("|---" * (len(names)+3) + "|")
for day in range(1, 11):
    row=[]; total=0; hp=0
    for n,fd,bc,ex,mx,h in names:
        if day < fd: row.append("-"); continue
        c = min(mx, bc + math.floor(ex*(day-fd)))
        row.append(str(c)); total += c; hp += c*h*(1+growth*(day-1))
    P(f"| {day} | " + " | ".join(row) + f" | {total} | {hp:.0f} |")
print("\n".join(out))
