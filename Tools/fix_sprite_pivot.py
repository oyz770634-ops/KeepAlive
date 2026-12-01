# -*- coding: utf-8 -*-
"""把玩家与僵尸图集的 Sprite Pivot 统一改为 Bottom Center（alignment=7, pivot=(0.5,0)）。只动这 9 个 meta。"""
import re

BASE = r'D:\GithubProject\KeepAlive\Assets\_Project\Art\Character\Apocalypse Character Pack'
FILES = [
    BASE + r'\Player\Idle.png.meta',
    BASE + r'\Player\Walk.png.meta',
    BASE + r'\Player\Shoot.png.meta',
    BASE + r'\Player\Stab.png.meta',
    BASE + r'\Player\Death.png.meta',
    BASE + r'\Zombie\Idle.png.meta',
    BASE + r'\Zombie\Walk.png.meta',
    BASE + r'\Zombie\Attack.png.meta',
    BASE + r'\Zombie\Death.png.meta',
]

for p in FILES:
    t = open(p, encoding='utf-8').read()
    before = t
    # 只在 sprite 条目内改：alignment + pivot 成对出现
    t = re.sub(
        r'(      alignment: )\d+(\n      pivot: \{x: )[0-9.]+(, y: )[0-9.]+\}',
        r'\g<1>7\g<2>0.5\g<3>0}',
        t)
    changed = t != before
    if changed:
        open(p, 'w', encoding='utf-8', newline='\n').write(t)
    # 统计
    n7 = len(re.findall(r'      alignment: 7\n      pivot: \{x: 0\.5, y: 0\}', t))
    n0 = len(re.findall(r'      alignment: 0\n      pivot: \{x: 0\.5, y: 0\.5\}', t))
    print(p.split('\\')[-2] + '/' + p.split('\\')[-1], 'changed' if changed else 'unchanged',
          'bottom=', n7, 'center=', n0)
