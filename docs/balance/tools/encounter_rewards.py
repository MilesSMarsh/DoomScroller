#!/usr/bin/env python3
"""Per-encounter proposed rewards. Usage: encounter_rewards.py <Encounters dir>  (prints Markdown rows).
Base values per region tier x role come from economy_model.py's table; enemy HP scales fights
(factor clamp(hp / tier-role mean HP, 0.75, 1.35)). 'L' = later regions (Desert onward), provisional = Forest x1.6."""
import re, sys, os
BASE = {  # tier: role -> (gold, xp, items)
 'GV': dict(normal=(6,28,'0-1'), stretch=(16,50,'1-2'), ambush=(12,45,'1-1'), treasure=(30,40,'1-2'), dungeon=(28,70,'2-3'), res=5),
 'F':  dict(normal=(12,52,'0-1'), stretch=(32,95,'1-2'), ambush=(24,85,'1-1'), treasure=(60,75,'1-2'), dungeon=(55,130,'2-3'), res=8),
}
BASE['L'] = {k:(tuple([round(v[0]*1.6),round(v[1]*1.6),v[2]]) if k!='res' else 12) for k,v in BASE['F'].items()}
BASE['L']['res']=12
E = [  # (asset, tier, role)
 ('Enemy_Wolf','GV','normal'),('Enemy_RogueSlime','GV','normal'),('Enemy_QuillbackBoar','GV','normal'),
 ('Enemy_MarshLeech','GV','normal'),('Enemy_DewdropSlime','GV','normal'),('Enemy_GriskGoblin','GV','normal'),
 ('Enemy_WidowSpider','GV','stretch'),('Ambush_Bandit','GV','ambush'),('Ambush_HighwayCutthroat','GV','ambush'),
 ('Dungeon_WidowsThicket','GV','dungeon'),('Treasure_GlitteringChest','GV','treasure'),
 ('Resource_SturdyTree','GV','res'),('Resource_LargeThicket','GV','res'),('Resource_LargeBoulder','GV','res'),
 ('Resource_IronVein','GV','res'),('Resource_SilverVein','GV','res'),('Resource_WebbedHollow','GV','res'),
 ('Enemy_Frostfang','F','normal'),('Enemy_BurrowBadger','F','normal'),('Enemy_StonehornRam','F','normal'),
 ('Enemy_FrostTouchedWraith','F','stretch'),('Ambush_GoblinRaidingParty','F','ambush'),
 ('Dungeon_FrostfangHollow','F','dungeon'),('Dungeon_SunkenCistern','F','dungeon'),('Treasure_SunkenCache','F','treasure'),
 ('Resource_AncientOak','F','res'),('Resource_WildHerbPatch','F','res'),('Resource_FrozenCache','F','res'),('Resource_GrassyQuarry','F','res'),
 ('Enemy_CinderWisp','L','normal'),('Enemy_RustboundGolem','L','normal'),('Enemy_EmberforgeWarden','L','stretch'),
 ('Enemy_BonewroughtSentinel','L','stretch'),('Enemy_HollowCrownRevenant','L','stretch'),('Ambush_IroncladRaider','L','ambush'),
 ('Dungeon_EmberforgeRuins','L','dungeon'),('Dungeon_BonewroughtDepths','L','dungeon'),('Dungeon_HollowCrownCrypt','L','dungeon'),
 ('Resource_SulfurVent','L','res'),
]
d = sys.argv[1]
def field(t,k):
    m=re.search(r'^\s*'+k+r': (\S+)',t,re.M); return m.group(1) if m else None
info={}
for a,_,_ in E:
    t=open(os.path.join(d,a+'.asset')).read(); info[a]=(field(t,'baseXpReward'),field(t,'goldReward'),field(t,'enemyHealth'),field(t,'minItemCount'),field(t,'maxItemCount'),field(t,'baseResourceYield'))
mean={}
for tier in BASE:
    for role in ('normal','stretch','ambush','dungeon','treasure'):
        hp=[int(info[a][2]) for a,t,r in E if t==tier and r==role and info[a][2]]
        mean[(tier,role)]=sum(hp)/len(hp) if hp else 1
def r5(x): return max(1,int(round(x/ (5 if x>=50 else 1))*(5 if x>=50 else 1)))
print("| Asset | Tier | Role | Gold now > proposed | XP now > proposed | Items / materials (proposed) |")
print("|---|---|---|---|---|---|")
for a,tier,role in E:
    xp,g,hp,mn,mx,ry=info[a]; b=BASE[tier]
    if role=='res':
        print(f"| {a} | {tier} | resource | - | - | baseResourceYield {ry or 'default'} > {b['res']}; secondary chance GV 0.10, Forest 0.15, later 0.15; x1; gold/XP 0 |"); continue
    G,X,items=b[role]
    f=min(1.35,max(0.75,int(hp)/mean[(tier,role)])) if role in('normal','stretch','ambush') and hp else 1
    G,X=r5(G*f),r5(X*f)
    if role=='treasure' and a=='Treasure_GlitteringChest': items='1-2'
    if role=='stretch' and tier=='L': items='1-2'
    print(f"| {a} | {tier} | {role} | {g or 'unset'} > {G} | {xp} > {X} | gear {items} (bands per role, section 3) |")
