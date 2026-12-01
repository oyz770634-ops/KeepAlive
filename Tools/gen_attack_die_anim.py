# -*- coding: utf-8 -*-
"""生成 AttackMelee/AttackPistol/Die 的空 clip、meta，并把状态机结构与条件接入 Animator.controller。"""
import os, re

ROOT = r'D:\GithubProject\KeepAlive'
ANIM_DIR = os.path.join(ROOT, 'Assets', '_Project', 'Animation', 'Player')
CTRL = os.path.join(ANIM_DIR, 'Animator.controller')

DIR_NAMES = ['Down', 'Up', 'Left', 'Right']          # 0 1 2 3
DIR_VAL = {'Down': 0, 'Up': 1, 'Left': 2, 'Right': 3}

# ── 状态 ID ──
MELEE_ID = {d: 2100000000000000001 + i for i, d in enumerate(DIR_NAMES)}
PISTOL_ID = {d: 2200000000000000001 + i for i, d in enumerate(DIR_NAMES)}
DIE_ID = {d: 2300000000000000001 + i for i, d in enumerate(DIR_NAMES)}
IDLE_ID = {'Down': -2284058788649714492, 'Up': 1815967556153399535,
           'Left': -4366124854426498123, 'Right': 8063394267093708488}

MELEE_SM = 2400000000000000001
PISTOL_SM = 2400000000000000002
DIE_SM = 2400000000000000003
BASE_SM = 9194415754799837177
LOCO_SM = -2110745031559346022

def clip_guid(action, direction):
    idx = {'AttackMelee': 1, 'AttackPistol': 0x11, 'Die': 0x21}[action] + DIR_VAL[direction]
    return '7a1e' + format(idx, '028x')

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
    m_LoopTime: 0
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

def state_block(name, sid, guid, trans_ids, pos):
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

def sm_block(sid, name, states, default_id, y_base=0):
    cs = '\n'.join(
        '  - serializedVersion: 1\n    m_State: {fileID: %d}\n    m_Position: {x: %d, y: %d, z: 0}' % (s[1], 230 + 220 * (i % 2), 90 + 180 * (i // 2))
        for i, s in enumerate(states))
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
  m_ChildStateMachines: []
  m_AnyStateTransitions: []
  m_EntryTransitions: []
  m_StateMachineTransitions: {{}}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {{x: 50, y: 20, z: 0}}
  m_EntryPosition: {{x: 50, y: 120, z: 0}}
  m_ExitPosition: {{x: 800, y: 180, z: 0}}
  m_ParentStateMachinePosition: {{x: 770, y: 20, z: 0}}
  m_DefaultState: {{fileID: {default_id}}}
'''

# ── 1. 生成空 clip + meta ──
created = []
for action in ['AttackMelee', 'AttackPistol', 'Die']:
    for d in DIR_NAMES:
        name = f'{action}_{d}'
        anim_path = os.path.join(ANIM_DIR, name + '.anim')
        meta_path = anim_path + '.meta'
        guid = clip_guid(action, d)
        if not os.path.exists(anim_path):
            open(anim_path, 'w', encoding='utf-8', newline='\n').write(ANIM_TMPL.replace('__NAME__', name))
            created.append(name + '.anim')
        if not os.path.exists(meta_path):
            open(meta_path, 'w', encoding='utf-8', newline='\n').write(META_TMPL.replace('__GUID__', guid))
            created.append(name + '.anim.meta')

# ── 2. 生成状态 / 转换 / 子状态机 YAML ──
blocks = []
next_tid = [100]

def new_tid():
    next_tid[0] += 1
    return 3100000000000000000 + next_tid[0]

def build_action(action, state_ids, sm_id, extra_trans=None):
    """内部 12 条方向转换 + (可选)回到 Idle 的 4 条"""
    out = []
    for i, d in enumerate(DIR_NAMES):
        trans_ids = []
        for j, d2 in enumerate(DIR_NAMES):
            if i == j:
                continue
            tid = new_tid()
            trans_ids.append(tid)
            out.append(trans_block(tid, state_ids[d2], [(6, 'Direction', DIR_VAL[d2])]))
        if extra_trans:
            tid = new_tid()
            trans_ids.append(tid)
            out.append(trans_block(tid, IDLE_ID[d], [], het=1, exit_time=0.9, dur=0.1))
        blocks.append(state_block(f'{action}_{d}', state_ids[d], clip_guid(action, d), trans_ids,
                                  (50, 50)))
    blocks.extend(out)
    blocks.append(sm_block(sm_id, action, [(f'{action}_{d}', state_ids[d]) for d in DIR_NAMES],
                           state_ids['Down']))

build_action('AttackMelee', MELEE_ID, MELEE_SM, extra_trans=True)
build_action('AttackPistol', PISTOL_ID, PISTOL_SM, extra_trans=True)
build_action('Die', DIE_ID, DIE_SM, extra_trans=None)

# Any State 转换（Die 优先，其次攻击）
any_die = trans_block(3600000000000000001, 0, [(1, 'IsDead', 0)], dst_sm=DIE_SM, self_ok=0)
any_melee = trans_block(3600000000000000002, 0, [(1, 'AttackMelee', 0)], dst_sm=MELEE_SM, self_ok=1)
any_pistol = trans_block(3600000000000000003, 0, [(1, 'AttackPistol', 0)], dst_sm=PISTOL_SM, self_ok=1)
blocks.extend([any_die, any_melee, any_pistol])

base_block = f'''--- !u!1107 &{BASE_SM}
AnimatorStateMachine:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: Base Layer
  m_ChildStates: []
  m_ChildStateMachines:
  - serializedVersion: 1
    m_StateMachine: {{fileID: {LOCO_SM}}}
    m_Position: {{x: 270, y: 90, z: 0}}
  - serializedVersion: 1
    m_StateMachine: {{fileID: {MELEE_SM}}}
    m_Position: {{x: 270, y: 250, z: 0}}
  - serializedVersion: 1
    m_StateMachine: {{fileID: {PISTOL_SM}}}
    m_Position: {{x: 270, y: 410, z: 0}}
  - serializedVersion: 1
    m_StateMachine: {{fileID: {DIE_SM}}}
    m_Position: {{x: 270, y: 570, z: 0}}
  m_AnyStateTransitions:
  - {{fileID: 3600000000000000001}}
  - {{fileID: 3600000000000000002}}
  - {{fileID: 3600000000000000003}}
  m_EntryTransitions: []
  m_StateMachineTransitions: {{}}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {{x: 50, y: 20, z: 0}}
  m_EntryPosition: {{x: 50, y: 120, z: 0}}
  m_ExitPosition: {{x: 800, y: 120, z: 0}}
  m_ParentStateMachinePosition: {{x: 800, y: 20, z: 0}}
  m_DefaultState: {{fileID: -2284058788649714492}}
'''

# ── 3. 写入 controller（替换 Base Layer 块及其后的所有内容） ──
text = open(CTRL, encoding='utf-8').read()
anchor = '--- !u!1107 &%d' % BASE_SM
idx = text.index(anchor)
new_text = text[:idx] + '\n'.join(blocks) + '\n' + base_block
open(CTRL, 'w', encoding='utf-8', newline='\n').write(new_text)

print('created files:', created)
print('controller lines:', len(new_text.splitlines()))
print('states:', len(re.findall(r'^--- !u!1102', new_text, re.M)))
print('transitions:', len(re.findall(r'^--- !u!1101', new_text, re.M)))
print('machines:', len(re.findall(r'^--- !u!1107', new_text, re.M)))
