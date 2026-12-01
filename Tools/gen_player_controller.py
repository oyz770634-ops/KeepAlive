# -*- coding: utf-8 -*-
"""参照 Zombie.controller 结构生成 Player.controller：BlendTree + Attack/Die 子状态机 + AnyState 方向直进。"""
import re

ROOT = r'D:\GithubProject\KeepAlive'
CTRL = ROOT + r'\Assets\_Project\Animation\Player\Player.controller'
BASE_SM = -5989229967016039534

DIRS = ['Down', 'Up', 'Left', 'Right']
POS = {'Down': (0, -1), 'Up': (0, 1), 'Left': (-1, 0), 'Right': (1, 0)}
THR = {'Down': 0, 'Up': 0.33333334, 'Left': 0.6666667, 'Right': 1}

CLIP = {
    'Idle': {'Down': '37abb127fbf3b3e4fa12b1c6d20bdc91', 'Up': '1f3a3375c0ed0e248b671f6c7e547104',
             'Left': 'c47a5a82af1a7bc4dbdf0133d639074c', 'Right': 'd3551ca0491e6af448f15b6e0c575e43'},
    'Walk': {'Down': 'e6a4c7801e10c7d4cbb326dc26e37b5a', 'Up': 'b872b264807d0c640a2b1b95c5d62ab4',
             'Left': 'fdc5c59ef920b9042863481bae5bf64e', 'Right': 'b842dfc341ddaec419749eb30b654bca'},
    'AttackMelee': {'Down': '7a1e' + format(1, '028x'), 'Up': '7a1e' + format(2, '028x'),
                    'Left': '7a1e' + format(3, '028x'), 'Right': '7a1e' + format(4, '028x')},
    'AttackPistol': {'Down': '7a1e' + format(0x11, '028x'), 'Up': '7a1e' + format(0x12, '028x'),
                     'Left': '7a1e' + format(0x13, '028x'), 'Right': '7a1e' + format(0x14, '028x')},
    'Die': {'Down': '7a1e' + format(0x21, '028x'), 'Up': '7a1e' + format(0x22, '028x'),
            'Left': '7a1e' + format(0x23, '028x'), 'Right': '7a1e' + format(0x24, '028x')},
}

S_IDLE = 6100000000000000001
S_WALK = 6100000000000000002
S_AM = {d: 6100000000000000003 + i for i, d in enumerate(DIRS)}
S_AP = {d: 6100000000000000007 + i for i, d in enumerate(DIRS)}
S_DIE = {d: 6100000000000000011 + i for i, d in enumerate(DIRS)}
BT_IDLE = 6200000000000000001
BT_WALK = 6200000000000000002
SM_AM = 6300000000000000001
SM_AP = 6300000000000000002
SM_DIE = 6300000000000000003

_uid = [0]
def nid():
    _uid[0] += 1
    return 6400000000000000000 + _uid[0]

def conds_yaml(conds):
    if not conds:
        return ' []'
    return '\n' + '\n'.join(
        '  - m_ConditionMode: %d\n    m_ConditionEvent: %s\n    m_EventTreshold: %s' % (m, e, t)
        for (m, e, t) in conds)

def trans(tid, dst, conds, self_ok=0, het=0, exit_t=0.75, dur=0.25):
    return f'''--- !u!1101 &{tid}
AnimatorStateTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: 
  m_Conditions:{conds_yaml(conds)}
  m_DstStateMachine: {{fileID: 0}}
  m_DstState: {{fileID: {dst}}}
  m_Solo: 0
  m_Mute: 0
  m_IsExit: 0
  serializedVersion: 3
  m_TransitionDuration: {dur}
  m_TransitionOffset: 0
  m_ExitTime: {exit_t}
  m_HasExitTime: {het}
  m_HasFixedDuration: 1
  m_InterruptionSource: 0
  m_OrderedInterruption: 1
  m_CanTransitionToSelf: {self_ok}
'''

def state(sid, name, motion_yaml, trans_ids, pos=(50, 50)):
    tl = ' []' if not trans_ids else '\n' + '\n'.join('  - {fileID: %d}' % t for t in trans_ids)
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
  m_Transitions:{tl}
  m_StateMachineBehaviours: []
  m_Position: {{x: {pos[0]}, y: {pos[1]}, z: 0}}
  m_IKOnFeet: 0
  m_WriteDefaultValues: 1
  m_Mirror: 0
  m_SpeedParameterActive: 0
  m_MirrorParameterActive: 0
  m_CycleOffsetParameterActive: 0
  m_TimeParameterActive: 0
  m_Motion: {motion_yaml}
  m_Tag: 
  m_SpeedParameter: 
  m_MirrorParameter: 
  m_CycleOffsetParameter: 
  m_TimeParameter: 
'''

def blend_tree(bt_id, name, clip_map):
    children = []
    for d in DIRS:
        x, y = POS[d]
        children.append(f'''  - serializedVersion: 2
    m_Motion: {{fileID: 7400000, guid: {clip_map[d]}, type: 2}}
    m_Threshold: {THR[d]}
    m_Position: {{x: {x}, y: {y}}}
    m_TimeScale: 1
    m_CycleOffset: 0
    m_DirectBlendParameter: Speed
    m_Mirror: 0''')
    return f'''--- !u!206 &{bt_id}
BlendTree:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Childs:
{chr(10).join(children)}
  m_BlendParameter: MoveX
  m_BlendParameterY: MoveY
  m_MinThreshold: 0
  m_MaxThreshold: 1
  m_UseAutomaticThresholds: 1
  m_NormalizedBlendValues: 0
  m_BlendType: 1
'''

blocks = []

# Idle / Walk 转换（参照僵尸：Idle→Walk Speed>0.01 ExitTime0.8；Walk→Idle Speed<0.01 ExitTime0.9）
t_idle2walk = nid()
t_walk2idle = nid()
blocks.append(trans(t_idle2walk, S_WALK, [(3, 'Speed', 0.01)], self_ok=1, het=1, exit_t=0.8))
blocks.append(trans(t_walk2idle, S_IDLE, [(4, 'Speed', 0.01)], self_ok=1, het=1, exit_t=0.9))

blocks.append(state(S_IDLE, 'Idle', f'{{fileID: {BT_IDLE}}}', [t_idle2walk], (300, 120)))
blocks.append(state(S_WALK, 'Walk', f'{{fileID: {BT_WALK}}}', [t_walk2idle], (290, -30)))

# 攻击/死亡状态（无出边，参照僵尸）
for d in DIRS:
    blocks.append(state(S_AM[d], f'AttackMelee_{d}',
                        f'{{fileID: 7400000, guid: {CLIP["AttackMelee"][d]}, type: 2}}', []))
    blocks.append(state(S_AP[d], f'AttackPistol_{d}',
                        f'{{fileID: 7400000, guid: {CLIP["AttackPistol"][d]}, type: 2}}', []))
    blocks.append(state(S_DIE[d], f'Die_{d}',
                        f'{{fileID: 7400000, guid: {CLIP["Die"][d]}, type: 2}}', []))

# AnyState：Die 4 条（IsDead+方向，self=0）、AttackMelee 4 条、AttackPistol 4 条（self=1）
any_ids = []
dir_cond = {
    'Down': (4, 'MoveY', -0.5),
    'Up': (3, 'MoveY', 0.5),
    'Left': (4, 'MoveX', -0.5),
    'Right': (3, 'MoveX', 0.5),
}
for d in DIRS:
    m, e, t = dir_cond[d]
    tid = nid(); any_ids.append(tid)
    blocks.append(trans(tid, S_DIE[d], [(1, 'IsDead', 0), (m, e, t)], self_ok=0))
for d in DIRS:
    m, e, t = dir_cond[d]
    tid = nid(); any_ids.append(tid)
    blocks.append(trans(tid, S_AM[d], [(1, 'AttackMelee', 0), (m, e, t)], self_ok=1))
for d in DIRS:
    m, e, t = dir_cond[d]
    tid = nid(); any_ids.append(tid)
    blocks.append(trans(tid, S_AP[d], [(1, 'AttackPistol', 0), (m, e, t)], self_ok=1))

# 子状态机
def sm_block(sid, name, pairs):
    cs = '\n'.join('  - serializedVersion: 1\n    m_State: {fileID: %d}\n    m_Position: {x: 400, y: %d, z: 0}'
                   % (s, 100 - i * 100) for i, (s, _) in enumerate(pairs))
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
  m_ExitPosition: {{x: 800, y: 120, z: 0}}
  m_ParentStateMachinePosition: {{x: 800, y: 20, z: 0}}
  m_DefaultState: {{fileID: {pairs[0][0]}}}
'''

blocks.append(sm_block(SM_AM, 'AttackMelee', [(S_AM[d], d) for d in DIRS]))
blocks.append(sm_block(SM_AP, 'AttackPistol', [(S_AP[d], d) for d in DIRS]))
blocks.append(sm_block(SM_DIE, 'Die', [(S_DIE[d], d) for d in DIRS]))

# BlendTree
blocks.append(blend_tree(BT_IDLE, 'Idle', CLIP['Idle']))
blocks.append(blend_tree(BT_WALK, 'Walk', CLIP['Walk']))

# Base Layer
child_states = '\n'.join(
    '  - serializedVersion: 1\n    m_State: {fileID: %d}\n    m_Position: {x: %d, y: %d, z: 0}' % (s, x, y)
    for s, x, y in [(S_IDLE, 300, 120), (S_WALK, 290, -30)])
child_sms = '\n'.join(
    '  - serializedVersion: 1\n    m_StateMachine: {fileID: %d}\n    m_Position: {x: 300, y: %d, z: 0}' % (sm, y)
    for sm, y in [(SM_AM, 240), (SM_AP, 350), (SM_DIE, 460)])
anys = '\n'.join('  - {fileID: %d}' % t for t in any_ids)

base_sm = f'''--- !u!1107 &{BASE_SM}
AnimatorStateMachine:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: Base Layer
  m_ChildStates:
{child_states}
  m_ChildStateMachines:
{child_sms}
  m_AnyStateTransitions:
{anys}
  m_EntryTransitions: []
  m_StateMachineTransitions: {{}}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {{x: 50, y: 20, z: 0}}
  m_EntryPosition: {{x: 50, y: 120, z: 0}}
  m_ExitPosition: {{x: 780, y: 50, z: 0}}
  m_ParentStateMachinePosition: {{x: 800, y: 20, z: 0}}
  m_DefaultState: {{fileID: {S_IDLE}}}
'''

controller = '''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!91 &9100000
AnimatorController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Player
  serializedVersion: 5
  m_AnimatorParameters:
  - m_Name: Speed
    m_Type: 1
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  - m_Name: MoveX
    m_Type: 1
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  - m_Name: MoveY
    m_Type: 1
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  - m_Name: IsDead
    m_Type: 4
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  - m_Name: IsCrouching
    m_Type: 4
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  - m_Name: AttackMelee
    m_Type: 9
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  - m_Name: AttackPistol
    m_Type: 9
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  m_AnimatorLayers:
  - serializedVersion: 5
    m_Name: Base Layer
    m_StateMachine: {fileID: __BASE_SM__}
    m_Mask: {fileID: 0}
    m_Motions: []
    m_Behaviours: []
    m_BlendingMode: 0
    m_SyncedLayerIndex: -1
    m_DefaultWeight: 0
    m_IKPass: 0
    m_SyncedLayerAffectsTiming: 0
    m_Controller: {fileID: 9100000}
'''.replace('__BASE_SM__', str(BASE_SM))

text = controller + '\n'.join(blocks) + '\n' + base_sm
open(CTRL, 'w', encoding='utf-8', newline='\n').write(text)

anchors = set(re.findall(r'^--- !u!\d+ &(-?\d+)', text, re.M))
refs = set(re.findall(r'fileID: (-?\d+)', text))
missing = [r for r in refs if r not in ('0', '7400000', '9100000') and r not in anchors]
print('states', text.count('--- !u!1102'), 'blendtrees', text.count('--- !u!206'),
      'trans', text.count('--- !u!1101'), 'machines', text.count('--- !u!1107'), 'missing', missing)
