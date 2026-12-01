# -*- coding: utf-8 -*-
"""把 ZombieAnimator 重构为平铺结构：16 个状态在同一状态机内，全部连线为状态间转换。"""
import os, re

ROOT = r'D:\GithubProject\KeepAlive'
ANIM_DIR = os.path.join(ROOT, 'Assets', '_Project', 'Animation', 'Enemy')
CTRL = os.path.join(ANIM_DIR, 'ZombieAnimator.controller')

DIRS = ['Down', 'Up', 'Left', 'Right']
DIR_VAL = {'Down': 0, 'Up': 1, 'Left': 2, 'Right': 3}

IDS = {
    'Idle': {d: 4100000000000000001 + i for i, d in enumerate(DIRS)},
    'Walk': {d: 4200000000000000001 + i for i, d in enumerate(DIRS)},
    'Attack': {d: 4300000000000000001 + i for i, d in enumerate(DIRS)},
    'Die': {d: 4400000000000000001 + i for i, d in enumerate(DIRS)},
}
ACTIONS = ['Idle', 'Walk', 'Attack', 'Die']
SM_ID = 4500000000000000010

def clip_guid(action, d):
    base = {'Idle': 0x01, 'Walk': 0x11, 'Attack': 0x21, 'Die': 0x31}[action]
    return '8b1e' + format(base + DIR_VAL[d], '028x')

STATE_TMPL = '''--- !u!1102 &__ID__
AnimatorState:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: __NAME__
  m_Speed: 1
  m_CycleOffset: 0
  m_Transitions:__TRANS__
  m_StateMachineBehaviours: []
  m_Position: {x: __X__, y: __Y__, z: 0}
  m_IKOnFeet: 0
  m_WriteDefaultValues: 1
  m_Mirror: 0
  m_SpeedParameterActive: 0
  m_MirrorParameterActive: 0
  m_CycleOffsetParameterActive: 0
  m_TimeParameterActive: 0
  m_Motion: {fileID: 7400000, guid: __GUID__, type: 2}
  m_Tag: 
  m_SpeedParameter: 
  m_MirrorParameter: 
  m_CycleOffsetParameter: 
  m_TimeParameter: 
'''

TRANS_TMPL = '''--- !u!1101 &__ID__
AnimatorStateTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: 
  m_Conditions:__CONDS__
  m_DstStateMachine: {fileID: 0}
  m_DstState: {fileID: __DST__}
  m_Solo: 0
  m_Mute: 0
  m_IsExit: 0
  serializedVersion: 3
  m_TransitionDuration: __DUR__
  m_TransitionOffset: 0
  m_ExitTime: __EXIT__
  m_HasExitTime: __HET__
  m_HasFixedDuration: 1
  m_InterruptionSource: 0
  m_OrderedInterruption: 1
  m_CanTransitionToSelf: __SELF__
'''

uid = [0]
def new_id():
    uid[0] += 1
    return 4700000000000000000 + uid[0]

state_trans = {aid: [] for aid in ACTIONS}   # action -> {direction: [transition ids]}
for a in ACTIONS:
    state_trans[a] = {d: [] for d in DIRS}

trans_blocks = []

def add_trans(src_action, src_dir, dst_action, dst_dir, conds=None,
              het=0, exit_t=0.75, dur=0.0, self_ok=0):
    tid = new_id()
    state_trans[src_action][src_dir].append(tid)
    if conds:
        cl = ''
        for m, e, t in conds:
            cl += '\n  - m_ConditionMode: %d\n    m_ConditionEvent: %s\n    m_EventTreshold: %s' % (m, e, t)
    else:
        cl = ' []'
    trans_blocks.append(TRANS_TMPL
                        .replace('__ID__', str(tid))
                        .replace('__CONDS__', cl)
                        .replace('__DST__', str(IDS[dst_action][dst_dir]))
                        .replace('__DUR__', str(dur))
                        .replace('__EXIT__', str(exit_t))
                        .replace('__HET__', str(het))
                        .replace('__SELF__', str(self_ok)))
    return tid

# 1) 每组动作内部 4 向互转
for a in ACTIONS:
    for d in DIRS:
        for d2 in DIRS:
            if d == d2:
                continue
            add_trans(a, d, a, d2, [(6, 'Direction', DIR_VAL[d2])])

# 2) Idle ⇄ Walk（同方向，Speed 条件）
for d in DIRS:
    add_trans('Idle', d, 'Walk', d, [(3, 'Speed', 0.01)])
    add_trans('Walk', d, 'Idle', d, [(4, 'Speed', 0.01)])

# 3) Attack 播完回同向 Idle
for d in DIRS:
    add_trans('Attack', d, 'Idle', d, None, het=1, exit_t=0.9, dur=0.1)

# 4) 状态块
state_blocks = []
pos_y = {'Idle': 420, 'Walk': 270, 'Attack': 120, 'Die': -30}
for ai, a in enumerate(ACTIONS):
    for di, d in enumerate(DIRS):
        tl = '\n' + '\n'.join('  - {fileID: %d}' % t for t in state_trans[a][d])
        state_blocks.append(STATE_TMPL
                            .replace('__ID__', str(IDS[a][d]))
                            .replace('__NAME__', f'Zombie_{a}_{d}')
                            .replace('__TRANS__', tl)
                            .replace('__X__', str(200 + di * 260))
                            .replace('__Y__', str(pos_y[a]))
                            .replace('__GUID__', clip_guid(a, d)))

# 5) Any State：Die 优先 + Attack 按方向
any_blocks = []
def any_trans(dst_id, conds, self_ok):
    tid = new_id()
    cl = ''
    for m, e, t in conds:
        cl += '\n  - m_ConditionMode: %d\n    m_ConditionEvent: %s\n    m_EventTreshold: %s' % (m, e, t)
    any_blocks.append(TRANS_TMPL
                      .replace('__ID__', str(tid))
                      .replace('__CONDS__', cl)
                      .replace('__DST__', str(dst_id))
                      .replace('__DUR__', '0.0')
                      .replace('__EXIT__', '0.75')
                      .replace('__HET__', '0')
                      .replace('__SELF__', str(self_ok)))
    return tid

any_ids = []
any_ids.append(any_trans(IDS['Die']['Down'], [(1, 'IsDead', 0)], 0))
for d in DIRS:
    any_ids.append(any_trans(IDS['Attack'][d], [(1, 'Attack', 0), (6, 'Direction', DIR_VAL[d])], 1))

# 6) 状态机（单层）
child_states = '\n'.join(
    '  - serializedVersion: 1\n    m_State: {fileID: %d}\n    m_Position: {x: %d, y: %d, z: 0}'
    % (IDS[a][d], 200 + i * 260, pos_y[a]) for a in ACTIONS for i, d in enumerate(DIRS))
any_list = '\n'.join('  - {fileID: %d}' % t for t in any_ids)

sm = f'''--- !u!1107 &{SM_ID}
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
{any_list}
  m_EntryTransitions: []
  m_StateMachineTransitions: {{}}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {{x: -60, y: 420, z: 0}}
  m_EntryPosition: {{x: -60, y: 270, z: 0}}
  m_ExitPosition: {{x: 1300, y: 270, z: 0}}
  m_ParentStateMachinePosition: {{x: 1300, y: 420, z: 0}}
  m_DefaultState: {{fileID: {IDS['Idle']['Down']}}}
'''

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
    m_StateMachine: {{fileID: {SM_ID}}}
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

text = controller + ''.join(state_blocks) + ''.join(trans_blocks) + ''.join(any_blocks) + sm
open(CTRL, 'w', encoding='utf-8', newline='\n').write(text)

anchors = set(re.findall(r'^--- !u!\d+ &(-?\d+)', text, re.M))
refs = set(re.findall(r'fileID: (-?\d+)', text))
print('lines:', len(text.splitlines()))
print('states:', text.count('--- !u!1102'), 'transitions:', text.count('--- !u!1101'),
      'machines:', text.count('--- !u!1107'))
print('missing refs:', [r for r in refs if r not in ('0', '7400000', '9100000') and r not in anchors])
