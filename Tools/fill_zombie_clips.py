# -*- coding: utf-8 -*-
"""把僵尸图集按行(下/上/右/左)切分写入对应方向的 clip。"""
import os, re

ROOT = r'D:\GithubProject\KeepAlive'
SHEET_DIR = os.path.join(ROOT, 'Assets', '_Project', 'Art', 'Character', 'Apocalypse Character Pack', 'Zombie')
ANIM_DIR = os.path.join(ROOT, 'Assets', '_Project', 'Animation', 'Enemy')

DIRS = ['Down', 'Up', 'Right', 'Left']      # 行顺序（y 从高到低）
RATE = {'Idle': 4, 'Walk': 4, 'Attack': 15, 'Die': 4}
SHEET_OF = {'Idle': 'Idle', 'Walk': 'Walk', 'Attack': 'Attack', 'Die': 'Death'}
LOOP = {'Idle': 1, 'Walk': 1, 'Attack': 0, 'Die': 0}

CLIP_TMPL = '''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!74 &7400000
AnimationClip:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: __NAME__
  serializedVersion: 7
  m_Legacy: 0
  m_Compressed: 0
  m_UseHighQualityCurve: 1
  m_RotationCurves: []
  m_CompressedRotationCurves: []
  m_EulerCurves: []
  m_PositionCurves: []
  m_ScaleCurves: []
  m_FloatCurves: []
  m_PPtrCurves:
  - serializedVersion: 2
    curve:__CURVE__
    attribute: m_Sprite
    path: 
    classID: 212
    script: {fileID: 0}
    flags: 2
  m_SampleRate: __RATE__
  m_WrapMode: 0
  m_Bounds:
    m_Center: {x: 0, y: 0, z: 0}
    m_Extent: {x: 0, y: 0, z: 0}
  m_ClipBindingConstant:
    genericBindings:
    - serializedVersion: 2
      path: 0
      attribute: 0
      script: {fileID: 0}
      typeID: 212
      customType: 23
      isPPtrCurve: 1
      isIntCurve: 0
      isSerializeReferenceCurve: 0
    pptrCurveMapping:__MAPPING__
  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {fileID: 0}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: __STOP__
    m_OrientationOffsetY: 0
    m_Level: 0
    m_CycleOffset: 0
    m_HasAdditiveReferencePose: 0
    m_LoopTime: __LOOP__
    m_LoopBlend: 0
    m_LoopBlendOrientation: 0
    m_LoopBlendPositionY: 0
    m_LoopBlendPositionXZ: 0
    m_KeepOriginalOrientation: 0
    m_KeepOriginalPositionY: 1
    m_KeepOriginalPositionXZ: 0
    m_HeightFromFeet: 0
    m_Mirror: 0
  m_EditorCurves: []
  m_EulerEditorCurves: []
  m_HasGenericRootTransform: 0
  m_HasMotionFloatCurves: 0
  m_Events: []
'''

def fmt(v):
    s = ('%.8f' % v).rstrip('0').rstrip('.')
    return s if s else '0'

def parse_sheet(sheet):
    p = os.path.join(SHEET_DIR, sheet + '.png.meta')
    t = open(p, encoding='utf-8').read()
    guid = re.search(r'guid: ([0-9a-f]{32})', t).group(1)
    body = t.split('sprites:')[1]
    items = re.findall(
        r'name: (\S+)\n      rect:\n        serializedVersion: 2\n        x: (-?\d+)\n        y: (-?\d+)'
        r'.*?internalID: (-?\d+)', body, re.S)
    rows = {}
    for name, x, y, iid in items:
        num = int(re.search(r'(\d+)$', name).group(1))
        rows.setdefault(int(y), []).append((num, int(iid), name))
    for y in rows:
        rows[y].sort()
    # 行顺序：y 从高到低
    ordered = [rows[y] for y in sorted(rows.keys(), reverse=True)]
    return guid, ordered

written = []
for action in ['Idle', 'Walk', 'Attack', 'Die']:
    guid, rows = parse_sheet(SHEET_OF[action])
    if len(rows) != 4:
        raise SystemExit(f'{action}: 行数不是 4 -> {len(rows)}')
    counts = [len(r) for r in rows]
    if len(set(counts)) != 1:
        raise SystemExit(f'{action}: 各行帧数不一致 {counts}')
    n = counts[0]
    rate = RATE[action]
    for di, d in enumerate(DIRS):
        frames = rows[di]
        curve = '\n'.join(
            "    - time: %s\n      value: {fileID: %d, guid: %s, type: 3}" % (fmt(k / rate), iid, guid)
            for k, (num, iid, name) in enumerate(frames))
        mapping = '\n'.join("    - {fileID: %d, guid: %s, type: 3}" % (iid, guid)
                            for num, iid, name in frames)
        text = (CLIP_TMPL
                .replace('__NAME__', f'Zombie_{action}_{d}')
                .replace('__CURVE__', '\n' + curve)
                .replace('__MAPPING__', '\n' + mapping)
                .replace('__RATE__', str(rate))
                .replace('__STOP__', fmt(n / rate))
                .replace('__LOOP__', str(LOOP[action])))
        path = os.path.join(ANIM_DIR, f'Zombie_{action}_{d}.anim')
        open(path, 'w', encoding='utf-8', newline='\n').write(text)
        written.append(f'Zombie_{action}_{d}: {n}帧 @{rate}fps')

print('\n'.join(written))
