# -*- coding: utf-8 -*-
"""只把 Attack/Die 相关 AnyState 转换的 TransitionDuration 0.25 改为 0，其它不动。"""
import re

FILES = [
    r'D:\GithubProject\KeepAlive\Assets\_Project\Animation\Enemy\Zombie.controller',
    r'D:\GithubProject\KeepAlive\Assets\_Project\Animation\Player\Player.controller',
]
KEYS = ('IsDead', 'Attack', 'AttackMelee', 'AttackPistol')

for path in FILES:
    text = open(path, encoding='utf-8').read()
    blocks = re.split(r'(?=^--- !u!)', text, flags=re.M)
    changed = 0
    out = []
    for b in blocks:
        if b.startswith('--- !u!1101') and any(f'm_ConditionEvent: {k}' in b for k in KEYS):
            newb = b.replace('m_TransitionDuration: 0.25', 'm_TransitionDuration: 0')
            if newb != b:
                changed += 1
            b = newb
        out.append(b)
    open(path, 'w', encoding='utf-8', newline='\n').write(''.join(out))
    print(path.split('\\')[-1], 'changed transitions:', changed)
