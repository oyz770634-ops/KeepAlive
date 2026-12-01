# -*- coding: utf-8 -*-
"""ZombieAnimator 重建为 BlendTree 结构：Idle/Walk 用 2D Simple Directional，Attack/Die 平铺状态。"""
import re

ROOT = r'D:\GithubProject\KeepAlive'
CTRL = ROOT + r'\Assets\_Project\Animation\Enemy\ZombieAnimator.controller'

DIRS = ['Down', 'Up', 'Left', 'Right']
POS = {'Down': (0, -1), 'Up': (0, 1), 'Left': (-1, 0), 'Right': (1, 0)}
CLIP = {
    'Idle':   {d: '8b1e' + format(0x01 + i, '028x') for i, d in enumerate(DIRS)},
    'Walk':   {d: '8b1e' + format(0x11 + i, '028x') for i, d in enumerate(DIRS)},
    'Attack': {d: '8b1e' + format(0x21 + i, '028x') for i, d in enumerate(DIRS)},
    'Die':    {d: '8b1e' + format(0x31 + i, '028x') for i, d in enumerate(DIRS)},
}

S_IDLE = 4900000000000000001
S_WALK = 4900000000000000002
S_ATTACK = {d: 4900000000000000003 + i for i, d in enumerate(DIRS)}
S_DIE = {d: 4900000000000000007 + i for i, d in enumerate(DIRS)}
BT_IDLE = 5000000000000000001
BT_WALK = 5000000000000000002
SM_BASE = 5000000000000000010

_uid = [0]
def nid():
    _uid[0] += 1
    return 5100000000000000000 + _uid[0]

def conds_yaml(conds):
    if not conds:
        return ' []'
    return '\n' + '\n'.join(
        '  - m_ConditionMode: %d\n    m_ConditionEvent: %s\n    m_EventTreshold: %s' % (m, e, t)
        for (m, e, t) in conds)

def trans_block(tid, dst_state, conds, self_ok=0, het=0, exit_t=0.75, dur=0.0):
    return f'''--- !u!1101 &{tid}
AnimatorStateTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: 
  m_Conditions:{conds_yaml(conds)}
  m_DstStateMachine: {{fileID: 0}}
  m_DstState: {{fileID: {dst_state}}}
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

def blend_tree(bt_id, name, clip_map, x_param, y_param):
    children = []
    for d in DIRS:
        x, y = POS[d]
        children.append(f'''  - serializedVersion: 2
    m_Motion: {{fileID: 7400000, guid: {clip_map[d]}, type: 2}}
    m_Threshold: 1
    m_Position: {{x: {x}, y: {y}}}
    m_TimeScale: 1
    m_CycleOffset: 0
    m_DirectBlendParameter: 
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
  m_BlendParameter: {x_param}
  m_BlendParameterY: {y_param}
  m_MinThreshold: 0
  m_MaxThreshold: 1
  m_UseAutomaticThresholds: 1
  m_NormalizedBlendValues: 0
  m_BlendType: 1
'''

def bt_state(sid, name, bt_id, trans_ids, pos):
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
  m_Motion: {{fileID: {bt_id}}}
  m_Tag: 
  m_SpeedParameter: 
  m_MirrorParameter: 
  m_CycleOffsetParameter: 
  m_TimeParameter: 
'''

def plain_state(sid, name, clip_guid, trans_ids, pos):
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
  m_Motion: {{fileID: 7400000, guid: {clip_guid}, type: 2}}
  m_Tag: 
  m_SpeedParameter: 
  m_MirrorParameter: 
  m_CycleOffsetParameter: 
  m_TimeParameter: 
'''

blocks = []

# Idle / Walk 状态（先建转换引用）
t_idle_to_walk = nid()
t_walk_to_idle = nid()
blocks.append(trans_block(t_idle_to_walk, S_WALK, [(3, 'Speed', 0.01)]))
blocks.append(trans_block(t_walk_to_idle, S_IDLE, [(4, 'Speed', 0.01)]))

blocks.append(bt_state(S_IDLE, 'Idle', BT_IDLE, [t_idle_to_walk], (200, 300)))
blocks.append(bt_state(S_WALK, 'Walk', BT_WALK, [t_walk_to_idle], (200, 150)))
blocks.append(blend_tree(BT_IDLE, 'Idle', CLIP['Idle'], 'MoveX', 'MoveY'))
blocks.append(blend_tree(BT_WALK, 'Walk', CLIP['Walk'], 'MoveX', 'MoveY'))

# Attack / Die 平铺状态
dir_cond = {
    'Down': (4, 'MoveY', -0.5),
    'Up': (3, 'MoveY', 0.5),
    'Left': (4, 'MoveX', -0.5),
    'Right': (3, 'MoveX', 0.5),
}
for d in DIRS:
    # Attack 状态 + 回 Idle + Any State 入口
    t_exit = nid()
    blocks.append(plain_state(S_ATTACK[d], f'Zombie_Attack_{d}', CLIP['Attack'][d],
                              [t_exit], (450 + DIRS.index(d) * 180, 150)))
    blocks.append(trans_block(t_exit, S_IDLE, [], het=1, exit_t=1, dur=0.05))
    # Die 状态（无出边）
    blocks.append(plain_state(S_DIE[d], f'Zombie_Die_{d}', CLIP['Die'][d], [],
                              (450 + DIRS.index(d) * 180, 0)))

# Any State：Die（IsDead + 方向，self=0）、Attack（Attack + 方向，self=1）
any_ids = []
for d in DIRS:
    m, e, t = dir_cond[d]
    tid = nid(); any_ids.append(tid)
    blocks.append(trans_block(tid, S_DIE[d], [(1, 'IsDead', 0), (m, e, t)], self_ok=0))
for d in DIRS:
    m, e, t = dir_cond[d]
    tid = nid(); any_ids.append(tid)
    blocks.append(trans_block(tid, S_ATTACK[d], [(1, 'Attack', 0), (m, e, t)], self_ok=1))

child_states = '\n'.join(
    '  - serializedVersion: 1\n    m_State: {fileID: %d}\n    m_Position: {x: %d, y: %d, z: 0}' % (s, x, y)
    for s, x, y in [(S_IDLE, 200, 300), (S_WALK, 200, 150)]
    + [(S_ATTACK[d], 450 + i * 180, 150) for i, d in enumerate(DIRS)]
    + [(S_DIE[d], 450 + i * 180, 0) for i, d in enumerate(DIRS)])
anys = '\n'.join('  - {fileID: %d}' % t for t in any_ids)

sm = f'''--- !u!1107 &{SM_BASE}
AnimatorStateMachine:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: Base Layer
  m_ChildStates:
{child_states}
  m_ChildStateMachines: []
  m_AnyStateTransitions:
{anys}
  m_EntryTransitions: []
  m_StateMachineTransitions: {{}}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {{x: -60, y: 220, z: 0}}
  m_EntryPosition: {{x: -60, y: 300, z: 0}}
  m_ExitPosition: {{x: 1200, y: 300, z: 0}}
  m_ParentStateMachinePosition: {{x: 1200, y: 220, z: 0}}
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
  m_Name: ZombieAnimator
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
  - m_Name: Attack
    m_Type: 9
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  m_AnimatorLayers:
  - serializedVersion: 5
    m_Name: Base Layer
    m_StateMachine: {fileID: %d}
    m_Mask: {fileID: 0}
    m_Motions: []
    m_Behaviours: []
    m_BlendingMode: 0
    m_SyncedLayerIndex: -1
    m_DefaultWeight: 0
    m_IKPass: 0
    m_SyncedLayerAffectsTiming: 0
    m_Controller: {fileID: 9100000}
''' % SM_BASE

text = controller + '\n'.join(blocks) + '\n' + sm
open(CTRL, 'w', encoding='utf-8', newline='\n').write(text)

anchors = set(re.findall(r'^--- !u!\d+ &(-?\d+)', text, re.M))
refs = set(re.findall(r'fileID: (-?\d+)', text))
missing = [r for r in refs if r not in ('0', '7400000', '9100000') and r not in anchors]
print('states', text.count('--- !u!1102'), 'blendtrees', text.count('--- !u!206'),
      'trans', text.count('--- !u!1101'), 'machines', text.count('--- !u!1107'), 'missing', missing)
print('empty-value lines:', [i for i, l in enumerate(text.splitlines(), 1)
                            if re.match(r'^  m_\w+:\s*$', l)][:10])
