# -*- coding: utf-8 -*-
"""生成僵尸动画：16 个空 clip + ZombieAnimator.controller（Idle/Walk/Attack/Die 各 4 向）。"""
import os, re

ROOT = r'D:\GithubProject\KeepAlive'
ANIM_DIR = os.path.join(ROOT, 'Assets', '_Project', 'Animation', 'Enemy')
CTRL = os.path.join(ANIM_DIR, 'ZombieAnimator.controller')
os.makedirs(ANIM_DIR, exist_ok=True)

DIR_NAMES = ['Down', 'Up', 'Left', 'Right']
DIR_VAL = {'Down': 0, 'Up': 1, 'Left': 2, 'Right': 3}

IDLE_ID = {d: 4100000000000000001 + i for i, d in enumerate(DIR_NAMES)}
WALK_ID = {d: 4200000000000000001 + i for i, d in enumerate(DIR_NAMES)}
ATTACK_ID = {d: 4300000000000000001 + i for i, d in enumerate(DIR_NAMES)}
DIE_ID = {d: 4400000000000000001 + i for i, d in enumerate(DIR_NAMES)}

SM_IDLE = 4500000000000000001
SM_WALK = 4500000000000000002
SM_ATTACK = 4500000000000000003
SM_DIE = 4500000000000000004
SM_BASE = 4500000000000000010

def clip_guid(action, direction):
    base = {'Idle': 0x01, 'Walk': 0x11, 'Attack': 0x21, 'Die': 0x31}[action]
    return '8b1e' + format(base + DIR_VAL[direction], '028x')

ANIM_TMPL = '''%YAML 1.1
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
  m_PPtrCurves: []
  m_SampleRate: 4
  m_WrapMode: 0
  m_Bounds:
    m_Center: {x: 0, y: 0, z: 0}
    m_Extent: {x: 0, y: 0, z: 0}
  m_ClipBindingConstant:
    genericBindings: []
    pptrCurveMapping: []
  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {fileID: 0}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: 1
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

META_TMPL = '''fileFormatVersion: 2
guid: __GUID__
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 7400000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
'''

def state_block(name, sid, guid, trans_ids, pos=(50, 50)):
    tl = '\n'.join('  - {fileID: %d}' % t for t in trans_ids)
    return f'''--- !u!1102 &{sid}
AnimatorState:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Speed: 1
  m_CycleOffset: 0
  m_Transitions:
{tl}
  m_StateMachineBehaviours: []
  m_Position: {{x: {pos[0]}, y: {pos[1]}, z: 0}}
  m_IKOnFeet: 0
  m_WriteDefaultValues: 1
  m_Mirror: 0
  m_SpeedParameterActive: 0
  m_MirrorParameterActive: 0
  m_CycleOffsetParameterActive: 0
  m_TimeParameterActive: 0
  m_Motion: {{fileID: 7400000, guid: {guid}, type: 2}}
  m_Tag: 
  m_SpeedParameter: 
  m_MirrorParameter: 
  m_CycleOffsetParameter: 
  m_TimeParameter: 
'''

def trans_block(tid, dst_state, conds, dst_sm=0, het=0, exit_time=0.75, dur=0.0, self_ok=0):
    if conds:
        cl = '  m_Conditions:\n' + '\n'.join(
            '  - m_ConditionMode: %d\n    m_ConditionEvent: %s\n    m_EventTreshold: %s' % (m, e, t)
            for (m, e, t) in conds)
    else:
        cl = '  m_Conditions: []'
    return f'''--- !u!1101 &{tid}
AnimatorStateTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: 
{cl}
  m_DstStateMachine: {{fileID: {dst_sm}}}
  m_DstState: {{fileID: {dst_state}}}
  m_Solo: 0
  m_Mute: 0
  m_IsExit: 0
  serializedVersion: 3
  m_TransitionDuration: {dur}
  m_TransitionOffset: 0
  m_ExitTime: {exit_time}
  m_HasExitTime: {het}
  m_HasFixedDuration: 1
  m_InterruptionSource: 0
  m_OrderedInterruption: 1
  m_CanTransitionToSelf: {self_ok}
'''

def sm_block(sid, name, states, default_id, child_machines=None, any_trans=None):
    cs = '\n'.join(
        '  - serializedVersion: 1\n    m_State: {fileID: %d}\n    m_Position: {x: %d, y: %d, z: 0}'
        % (s[1], 230 + 220 * (i % 2), 90 + 180 * (i // 2)) for i, s in enumerate(states))
    csm = '\n'.join(
        '  - serializedVersion: 1\n    m_StateMachine: {fileID: %d}\n    m_Position: {x: 270, y: %d, z: 0}'
        % (m[1], 90 + 160 * i) for i, m in enumerate(child_machines)) if child_machines else ''
    anys = '\n'.join('  - {fileID: %d}' % t for t in any_trans) if any_trans else ''
    return f'''--- !u!1107 &{sid}
AnimatorStateMachine:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_ChildStates:
{cs}
  m_ChildStateMachines:
{csm}
  m_AnyStateTransitions:
{anys}
  m_EntryTransitions: []
  m_StateMachineTransitions: {{}}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {{x: 50, y: 20, z: 0}}
  m_EntryPosition: {{x: 50, y: 120, z: 0}}
  m_ExitPosition: {{x: 800, y: 180, z: 0}}
  m_ParentStateMachinePosition: {{x: 770, y: 20, z: 0}}
  m_DefaultState: {{fileID: {default_id}}}
'''

# ── 1. clip + meta ──
created = []
for action in ['Idle', 'Walk', 'Attack', 'Die']:
    for d in DIR_NAMES:
        name = f'Zombie_{action}_{d}'
        anim_path = os.path.join(ANIM_DIR, name + '.anim')
        meta_path = anim_path + '.meta'
        loop = 1 if action in ('Idle', 'Walk') else 0
        if not os.path.exists(anim_path):
            open(anim_path, 'w', encoding='utf-8', newline='\n').write(
                ANIM_TMPL.replace('__NAME__', name).replace('__LOOP__', str(loop)))
            created.append(name + '.anim')
        if not os.path.exists(meta_path):
            open(meta_path, 'w', encoding='utf-8', newline='\n').write(
                META_TMPL.replace('__GUID__', clip_guid(action, d)))
            created.append(name + '.meta')

# ── 2. 状态 / 转换 ──
blocks = []
counter = [0]
def new_tid():
    counter[0] += 1
    return 4600000000000000000 + counter[0]

def add_trans_to(state_id, tid):
    for k, b in enumerate(blocks):
        if b.startswith(f'--- !u!1102 &{state_id}'):
            blocks[k] = b.replace('  m_Transitions:\n', f'  m_Transitions:\n  - {{fileID: {tid}}}\n', 1)

def build_action(action, ids):
    out = []
    for i, d in enumerate(DIR_NAMES):
        tids = []
        for j, d2 in enumerate(DIR_NAMES):
            if i == j: continue
            tid = new_tid(); tids.append(tid)
            out.append(trans_block(tid, ids[d2], [(6, 'Direction', DIR_VAL[d2])]))
        blocks.append(state_block(f'Zombie_{action}_{d}', ids[d], clip_guid(action, d), tids))
    blocks.extend(out)

build_action('Idle', IDLE_ID)
build_action('Walk', WALK_ID)
build_action('Attack', ATTACK_ID)
build_action('Die', DIE_ID)

# Idle → Walk / Walk → Idle（同方向）
for d in DIR_NAMES:
    t1 = new_tid()
    blocks.append(trans_block(t1, WALK_ID[d], [(3, 'Speed', 0.01)]))
    add_trans_to(IDLE_ID[d], t1)
    t2 = new_tid()
    blocks.append(trans_block(t2, IDLE_ID[d], [(4, 'Speed', 0.01)]))
    add_trans_to(WALK_ID[d], t2)

# Attack 播完回同方向 Idle
for d in DIR_NAMES:
    t = new_tid()
    blocks.append(trans_block(t, IDLE_ID[d], [], het=1, exit_time=0.9, dur=0.1))
    add_trans_to(ATTACK_ID[d], t)

# Any State：Die 优先，其次 Attack
any_die = trans_block(4700000000000000002, 0, [(1, 'IsDead', 0)], dst_sm=SM_DIE, self_ok=0)
any_attack = trans_block(4700000000000000001, 0, [(1, 'Attack', 0)], dst_sm=SM_ATTACK, self_ok=1)

blocks.append(sm_block(SM_DIE, 'Die', [(f'Zombie_Die_{d}', DIE_ID[d]) for d in DIR_NAMES], DIE_ID['Down']))
blocks.append(sm_block(SM_ATTACK, 'Attack', [(f'Zombie_Attack_{d}', ATTACK_ID[d]) for d in DIR_NAMES], ATTACK_ID['Down']))
blocks.append(sm_block(SM_WALK, 'Walk', [(f'Zombie_Walk_{d}', WALK_ID[d]) for d in DIR_NAMES], WALK_ID['Down']))
blocks.append(sm_block(SM_IDLE, 'Idle', [(f'Zombie_Idle_{d}', IDLE_ID[d]) for d in DIR_NAMES], IDLE_ID['Down']))
blocks.extend([any_die, any_attack])

controller = f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!91 &9100000
AnimatorController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: ZombieAnimator
  serializedVersion: 5
  m_AnimatorParameters:
  - m_Name: Speed
    m_Type: 1
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {{fileID: 9100000}}
  - m_Name: Direction
    m_Type: 3
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {{fileID: 9100000}}
  - m_Name: IsDead
    m_Type: 4
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {{fileID: 9100000}}
  - m_Name: Attack
    m_Type: 9
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {{fileID: 9100000}}
  m_AnimatorLayers:
  - serializedVersion: 5
    m_Name: Base Layer
    m_StateMachine: {{fileID: {SM_BASE}}}
    m_Mask: {{fileID: 0}}
    m_Motions: []
    m_Behaviours: []
    m_BlendingMode: 0
    m_SyncedLayerIndex: -1
    m_DefaultWeight: 0
    m_IKPass: 0
    m_SyncedLayerAffectsTiming: 0
    m_Controller: {{fileID: 9100000}}
'''

base = sm_block(SM_BASE, 'Base Layer', [], IDLE_ID['Down'],
                child_machines=[('Idle', SM_IDLE), ('Walk', SM_WALK), ('Attack', SM_ATTACK), ('Die', SM_DIE)],
                any_trans=[4700000000000000002, 4700000000000000001])

text = controller + '\n'.join(blocks) + '\n' + base
open(CTRL, 'w', encoding='utf-8', newline='\n').write(text)

print('created:', len(created), 'files')
print('lines:', len(text.splitlines()))
print('states:', len(re.findall(r'^--- !u!1102', text, re.M)))
print('transitions:', len(re.findall(r'^--- !u!1101', text, re.M)))
print('machines:', len(re.findall(r'^--- !u!1107', text, re.M)))
anchors = set(re.findall(r'^--- !u!\d+ &(-?\d+)', text, re.M))
refs = set(re.findall(r'fileID: (-?\d+)', text))
print('missing refs:', [r for r in refs if r not in ('0', '7400000') and r not in anchors])
