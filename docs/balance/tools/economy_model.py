#!/usr/bin/env python3
"""Economy model for docs/balance/economy-table.md. Pure arithmetic, no game files read.
Usage: python3 -I economy_model.py
All values are at 100% max HP; 'typical' applies TYPICAL_HP (average max HP of a player
who loses ~15% of fights at 10% each against the 1%/36s regen)."""
SEC = dict(enemy=25, stretch=35, ambush=25, treasure=10, dungeon=100, resource=12, merchant=20, tavern=15, skip=3)
# share of cards drawn (feed mix, after the no-ambush grace period)
MIX = dict(enemy=.50, stretch=.05, resource=.22, treasure=.06, dungeon=.04, merchant=.05, tavern=.06, ambush=.02)
PLAY = dict(enemy=.85, stretch=.9, resource=.9, treasure=1, dungeon=1, merchant=.6, tavern=.3, ambush=1)  # share played, rest skipped
REG = {
 'Green Valley': dict(xp=dict(enemy=28, stretch=50, ambush=45, treasure=40, dungeon=70),
                      gold=dict(enemy=6, stretch=16, ambush=12, treasure=30, dungeon=28),
                      res_yield=5, res_secondary=0.10, loot_chance=dict(enemy=.5, stretch=1.5, ambush=1, treasure=1.5, dungeon=2.5),
                      exit_level=13, boss_gold=150, boss_xp=200, boss_loot=(4,6), extra_min=8),
 'Forest':       dict(xp=dict(enemy=52, stretch=95, ambush=85, treasure=75, dungeon=130),
                      gold=dict(enemy=12, stretch=32, ambush=24, treasure=60, dungeon=55),
                      res_yield=8, res_secondary=0.15, loot_chance=dict(enemy=.5, stretch=1.5, ambush=1, treasure=1.5, dungeon=2.5),
                      exit_level=28, boss_gold=320, boss_xp=450, boss_loot=(5,7), extra_min=12),
}
TYPICAL_HP = 0.90
def cum_xp(level):  # PlayerProgression: 100*(1+0.25*(l-1)) to leave level l
    return sum(round(100*(1+.25*(l-1))) for l in range(1, level))
def rates(r):
    t = x = g = m = loots = 0.0
    for k, share in MIX.items():
        p = PLAY[k]; played = share*p; skipped = share*(1-p)
        t += played*SEC[k] + skipped*SEC['skip']
        if k in r['xp']: x += played*r['xp'][k]
        if k in r['gold']: g += played*r['gold'][k]
        if k == 'resource': m += played*(r['res_yield'] + r['res_secondary'])
        if k in r['loot_chance']: loots += played*r['loot_chance'][k]
    return dict(card_s=t, xp_min=60*x/t, gold_min=60*g/t, mats_min=60*m/t, items_min=60*loots/t)
prev_entry = 0
sink_gold_by_region = {}
print(f"cards: avg {sum(SEC[k]*MIX[k] for k in MIX):.1f}s raw; TYPICAL_HP={TYPICAL_HP}")
tot_gold = 0; tot_time = 0; start_level = 1
for name, r in REG.items():
    q = rates(r)
    xp_need = cum_xp(r['exit_level']) - cum_xp(start_level)
    farm_min = xp_need/(q['xp_min']*TYPICAL_HP)
    clear = farm_min + r['extra_min']  # + boss attempts, Village/shop/craft visits
    gold_total = q['gold_min']*TYPICAL_HP*farm_min + r['boss_gold']
    print(f"\n{name}: card {q['card_s']:.1f}s/card avg, {60/q['card_s']:.2f} cards/min")
    print(f"  at 100% HP: xp/min {q['xp_min']:.1f}  gold/min {q['gold_min']:.1f}  mats/min {q['mats_min']:.1f}  gear items/min {q['items_min']:.2f}")
    print(f"  typical ({TYPICAL_HP:.0%}): xp/min {q['xp_min']*TYPICAL_HP:.1f}  gold/min {q['gold_min']*TYPICAL_HP:.1f}  mats/min {q['mats_min']*TYPICAL_HP:.1f}")
    print(f"  levels {start_level}->{r['exit_level']}: {xp_need} XP; farm {farm_min:.0f} min + {r['extra_min']} min boss/village = clear {clear:.0f} min")
    print(f"  gold earned over region ~{gold_total:.0f}; mats ~{q['mats_min']*TYPICAL_HP*farm_min:.0f}")
    sink_gold_by_region[name] = (q, clear, gold_total)
    tot_time += clear; tot_gold += gold_total; start_level = r['exit_level']
gv, fo = sink_gold_by_region['Green Valley'][0], sink_gold_by_region['Forest'][0]
print(f"\nForest/GV efficiency: mats/min x{fo['mats_min']/gv['mats_min']:.2f}, gold/min x{fo['gold_min']/gv['gold_min']:.2f}, xp/min x{fo['xp_min']/gv['xp_min']:.2f}")
print(f"Forest clear/GV clear = {sink_gold_by_region['Forest'][1]/sink_gold_by_region['Green Valley'][1]:.2f}")
# sinks (proposed prices)
alch = sum(20+15*l for l in range(7)); alch_m = sum(2+l for l in range(7))
print(f"\nAlchemist full Revive track (7 lvls, proposed 20+15/lvl gold, 2+1/lvl mats): {alch} gold, {alch_m} mats")
GV = [12,30,55,100,180]
emp = [1.5,2.5,4,6]
print("Empower gold (goldValue x mult), proposed goldValue", GV, ":", [round(GV[i]*emp[i]) for i in range(4)])
print("Reroll gold (1.5x):", [round(v*1.5) for v in GV])
print("Market tiers {30,75,160}; Merchant 3.0x goldValue:", [round(v*3.0) for v in GV])
# no-farming streak: multiplier by consecutive no-risk plays
mult = [1.0, 1.0, 0.8, 0.6, 0.45, 0.35]
print("\nstreak mult (play #1..6+):", mult, " 10 straight Resource plays pay", round(sum(mult[min(i,5)] for i in range(10)),2), "of 10 nominal")
# tavern refill
print("Tavern refill proposed 10+5/lvl per potion; 3 potions at lvl0:", 3*10, "g =", f"{3*10/(gv['gold_min']*TYPICAL_HP):.1f} GV-min of income")
# restoration: 15% true max = 15*36s = 9 min regen
print(f"Restoration 15 percent of true max == {15*36/60:.1f} min of natural regen")
