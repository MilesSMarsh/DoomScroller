#!/usr/bin/env python3
"""Region economy from the authored assets (read-only). Usage: python3 -I region_economy.py <repo root>
Analytic model (no sim): card time/played share from economy-table section 1; type draw by Region typeWeights,
uniform over the region's cards of that type (RegionFeedDrawer); rewards scale linearly with max HP (RewardScaling).
Resource nodes pay every threshold (best case) or first threshold only (floor)."""
import re, sys, os, glob
root = sys.argv[1]; R = os.path.join(root, 'Assets/Resources')
def guid_map(sub):
    m = {}
    for f in glob.glob(f'{R}/{sub}/*.asset'):
        g = re.search(r'guid: (\w+)', open(f + '.meta').read()).group(1); m[g] = f
    return m
ENC = guid_map('Encounters'); MAT = guid_map('MaterialDefinitions')
name = lambda p: os.path.basename(p)[:-6]
def num(t, k, d=0.0):
    m = re.search(r'^\s*' + k + r': (\S+)', t, re.M); return float(m.group(1)) if m else d
def card(path):
    t = open(path).read(); c = dict(name=name(path), type=int(num(t, 'type')), tier=int(num(t, 'difficultyTier')),
        xp=num(t, 'baseXpReward'), gold=num(t, 'goldReward'), hp=num(t, 'enemyHealth'), mn=num(t, 'minItemCount'), mx=num(t, 'maxItemCount'))
    m = re.search(r'percentByRarity:\n((?:    - \S+\n)+)', t); c['pct'] = [float(x) for x in re.findall(r'- (\S+)', m.group(1))] if m else []
    c['thr'] = [(MAT[g] and name(MAT[g]), int(r), int(a)) for g, r, a in re.findall(
        r'rewardMaterial: \{fileID: \d+, guid: (\w+), type: 2\}\n\s+rewardRarity: (\d+)\n\s+rewardAmount: (\d+)', t)]
    c['keychance'] = num(t, 'keyItemDropChance'); return c
def region(fn):
    t = open(f'{R}/Regions/{fn}.asset').read()
    cards = [card(ENC[g]) for g in re.findall(r'^  - \{fileID: 11400000, guid: (\w+)', t.split('typeWeights')[0], re.M)]
    w = {int(a): int(b) for a, b in re.findall(r'- type: (\d+)\n    weight: (\d+)', t)}
    boss = card(ENC[re.search(r'boss: \{fileID: 11400000, guid: (\w+)', t).group(1)])
    return cards, w, boss
SEC = dict(enemy=25, stretch=35, ambush=25, treasure=10, dungeon=100, resource=12, merchant=20, tavern=15, skip=3)
PLAY = dict(enemy=.85, stretch=.9, resource=.9, treasure=1, dungeon=1, merchant=.6, tavern=.3, ambush=1)
TYPE = {0: 'treasure', 1: 'enemy', 2: 'dungeon', 3: 'tavern', 4: 'resource', 6: 'merchant', 7: 'ambush'}
RGOLD = [12, 20, 35, 55, 85]
def exp_items(c):  # expected gear items per card at 100% HP
    return (c['mn'] + c['mx']) / 2
def gear_value(c):
    p = c['pct'] or [100, 0, 0, 0, 0]; s = sum(p) or 1
    return exp_items(c) * sum(RGOLD[i] * p[i] / s for i in range(5))
def rates(cards, w, xpmul):
    tot = sum(w.values()); T = X = G = I = V = 0.0; mats = {}; floor = {}; per = {}
    for ty, wt in w.items():
        kind = TYPE[ty]; cs = [c for c in cards if c['type'] == ty]
        if not cs: continue
        for c in cs:
            k = 'stretch' if (ty == 1 and c['tier'] == 2) else kind
            p = wt / tot / len(cs); pl = PLAY[k]
            T += p * (pl * SEC[k] + (1 - pl) * SEC['skip'])
            X += p * pl * c['xp'] * xpmul; G += p * pl * c['gold']; I += p * pl * exp_items(c); V += p * pl * gear_value(c)
            for i, (m, r, a) in enumerate(c['thr']):
                mats[m] = mats.get(m, 0) + p * pl * a
                if i == 0: floor[m] = floor.get(m, 0) + p * pl * a
    f = 60 / T
    return dict(card_s=T, xp=X * f, gold=G * f, items=I * f, gearval=V * f,
                mats={m: v * f for m, v in mats.items()}, matfloor={m: v * f for m, v in floor.items()})
def cum_xp(l): return sum(round(100 * (1 + .25 * (i - 1))) for i in range(1, l))
if __name__ == '__main__':
    out = {}
    MOVE = {'Enemy_BurrowBadger', 'Enemy_StonehornRam', 'Ambush_GoblinRaidingParty', 'Resource_GrassyQuarry', 'Resource_WildHerbPatch'}
    scen = len(sys.argv) > 2 and sys.argv[2] == 'moved'  # economy table's membership: the 5 cards sit in the Forest
    if scen: print('SCENARIO: 5 cards moved Green Valley -> Forest (economy table 3b membership)')
    regs = {fn: region(fn) for fn in ('Region_GreenValley', 'Region_Forest')}
    if scen:
        gv, fo = regs['Region_GreenValley'], regs['Region_Forest']
        mv = [c for c in gv[0] if c['name'] in MOVE]
        regs['Region_GreenValley'] = ([c for c in gv[0] if c['name'] not in MOVE], gv[1], gv[2])
        regs['Region_Forest'] = (fo[0] + mv, fo[1], fo[2])
    for fn, lv0, lv1 in [('Region_GreenValley', 1, 13), ('Region_Forest', 13, 28)]:
        cards, w, boss = regs[fn]; out[fn] = (cards, w, boss)
        print(f'\n== {fn}: {len(cards)} cards, weights {w}')
        for xm in (1.0, 0.5):
            q = rates(cards, w, xm); mt = sum(q['mats'].values()); mf = sum(q['matfloor'].values())
            need = cum_xp(lv1) - cum_xp(lv0)
            print(f' xpmul {xm}: {q["card_s"]:.1f}s/card  gold/min {q["gold"]:.1f}  xp/min {q["xp"]:.1f}  mats/min {mt:.2f} (floor {mf:.2f})  gear/min {q["items"]:.2f} (~{q["gearval"]:.0f} gold value/min)')
            for h in (1.0, .9, .5): print(f'   at {int(h*100)}% max HP: gold {q["gold"]*h:.1f} xp {q["xp"]*h:.1f} mats {mt*h:.2f}')
            print(f'   levels {lv0}->{lv1} need {need} XP: farm {need/(q["xp"]*.9):.0f} min at 90%')
        print('  mats by name/min (best case):', {m: round(v, 2) for m, v in sorted(q['mats'].items())})
        print('  boss:', boss['name'], 'gold', boss['gold'], 'xp', boss['xp'], 'items', boss['mn'], boss['mx'], 'pct', boss['pct'], 'key', boss['keychance'], 'gear value', round(gear_value(boss)))
        print('  cards: ' + '; '.join(f'{c["name"]}[t{c["type"]}/d{c["tier"]}] xp{c["xp"]:.0f} g{c["gold"]:.0f}' for c in cards if c['type'] in (0, 1, 2, 7)))
        print('  range check: enemy XP min/max', min(c['xp'] for c in cards if c['type'] in (1, 7)), max(c['xp'] for c in cards if c['type'] in (1, 7)))
    for fn in out:
        print('\nResource nodes', fn)
        for c in out[fn][0]:
            if c['type'] == 4: print('  ', c['name'], c['thr'])
