#!/usr/bin/env python3
"""Dump current encounter economy fields (read-only). Usage: dump_encounters.py <Encounters dir>"""
import re,sys,glob,os
keys=['type','baseXpReward','goldReward','enemyHealth','enemyAttackDamage','enemyAttackSpeed','baseResourceYield','minItemCount','maxItemCount']
for f in sorted(glob.glob(os.path.join(sys.argv[1],'*.asset'))):
    t=open(f).read(); r=[]
    for k in keys:
        m=re.search(r'^\s*'+k+r': (\S+)',t,re.M); r.append(f'{k}={m.group(1) if m else "-"}')
    m=re.search(r'lootTablePercentByRarity:\n((?:\s+- \S+\n)+)',t)
    pct=[x.split('- ')[1] for x in m.group(1).strip().split('\n')] if m else []
    print(os.path.basename(f)[:-6],' '.join(r),'pct=',','.join(pct))
