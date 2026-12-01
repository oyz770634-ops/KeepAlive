# -*- coding: utf-8 -*-
"""只重建 ZombieAnimator.controller：每个动作一个子状态机，内部 Any State 按 Direction 选方向。"""
import re, os, shutil, time

ROOT = r'D:\GithubProject\KeepAlive'
CTRL = ROOT + r'\Assets\_Project\Animation\Enemy\ZombieAnimator.controller'

# ── 备份 ──
bak = CTRL + '.bak'
if os.path.exists(bak):
    bak = CTRL + '.bak' + time.strftime('%H%M%S')
shutil.copy(CTRL, bak)
print('backup ->', os.path.basename(bak))

DIRS = ['Down', 'Up', 'Left', 'Right']
DVAL = {'Down': 0, 'Up': 1, 'Left': 2, 'Right': 3}

STATE = {
    'Idle':   {d: 4100000000000000001 + i for i, d in enumerate(DIRS)},
    'Walk':   {d: 4200000000000000001 + i for i, d in enumerate(DIRS)},
    'Attack': {d: 4300000000000000001 + i for i, d in enumerate(DIRS)},
    'Die':    {d: 4400000000000000001 + i for i, d in enumerate(DIRS)},
}
SM = {'Idle': 4500000000000000001, 'Walk': 4500000000000000002,
      'Attack': 4500000000000000003, 'Die': 4500000000000000004,
      'Base': 4500000000000000010}
CLIP = {
    'Idle':   {d: '8b1e' + format(0x01 + i, '028x') for i, d in enumerate(DIRS)},
    'Walk':   {d: '8b1e' + format(0x11 + i, '028x') for i, d in enumerate(DIRS)},
    'Attack': {d: '8b1e' + format(0x21 + i, '028x') for i, d in enumerate(DIRS)},
    'Die':    {d: '8b1e' + format(0x31 + i, '028x') for i, d in enumerate(DIRS)},
}

_uid = [0]
def nid():
    _uid[0] += 1
    return 4800000000000000000 + _uid[0]

def list_yaml(entries, indent='  - '):
    if not entries:
        return ' []'
    return '\n' + '\n'.join(f'{indent}{e}' for e in entries)

def conds_yaml(conds):
    if not conds:
        return ' []'
    return '\n' + '\n'.join(
        '  - m_ConditionMode: %d\n    m_ConditionEvent: %s\n    m_EventTreshold: %s' % (m, e, t)
        for (m, e, t) in conds)

def state_block(name, sid, clip_guid, trans_ids, pos=(50, 50)):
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
  m_Transitions:{list_yaml(['{{fileID: %d}' % t for t in trans_ids])}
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

def trans_state(tid, dst_state, conds, self_ok=0):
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
  m_TransitionDuration: 0
  m_TransitionOffset: 0
  m_ExitTime: 0.75
  m_HasExitTime: 0
  m_HasFixedDuration: 1
  m_InterruptionSource: 0
  m_OrderedInterruption: 1
  m_CanTransitionToSelf: {self_ok}
'''

def trans_sm(tid, dst_sm, conds, self_ok=0):
    return f'''--- !u!1101 &{tid}
AnimatorStateTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: 
  m_Conditions:{conds_yaml(conds)}
  m_DstStateMachine: {{fileID: {dst_sm}}}
  m_DstState: {{fileID: 0}}
  m_Solo: 0
  m_Mute: 0
  m_IsExit: 0
  serializedVersion: 3
  m_TransitionDuration: 0
  m_TransitionOffset: 0
  m_ExitTime: 0.75
  m_HasExitTime: 0
  m_HasFixedDuration: 1
  m_InterruptionSource: 0
  m_OrderedInterruption: 1
  m_CanTransitionToSelf: {self_ok}
'''

def trans_exit(tid):
    return f'''--- !u!1101 &{tid}
AnimatorStateTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: 
  m_Conditions: []
  m_DstStateMachine: {{fileID: 0}}
  m_DstState: {{fileID: 0}}
  m_Solo: 0
  m_Mute: 0
  m_IsExit: 1
  serializedVersion: 3
  m_TransitionDuration: 0.05
  m_TransitionOffset: 0
  m_ExitTime: 1
  m_HasExitTime: 1
  m_HasFixedDuration: 1
  m_InterruptionSource: 0
  m_OrderedInterruption: 1
  m_CanTransitionToSelf: 0
'''

def trans_machine(tid, dst_sm, conds):
    return f'''--- !u!1109 &{tid}
AnimatorTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: 
  m_Conditions:{conds_yaml(conds)}
  m_DstStateMachine: {{fileID: {dst_sm}}}
  m_DstState: {{fileID: 0}}
  m_Solo: 0
  m_Mute: 0
  m_IsExit: 0
  serializedVersion: 1
'''

def sm_block(sid, name, states, default_id, any_trans, child_machines=None, sm_trans=None):
    if states:
        cs = '\n' + '\n'.join(
            '  - serializedVersion: 1\n    m_State: {fileID: %d}\n    m_Position: {x: %d, y: %d, z: 0}'
            % (s, 230 + 220 * (i % 2), 90 + 180 * (i // 2)) for i, s in enumerate(states))
    else:
        cs = ' []'
    if child_machines:
        csm = '\n' + '\n'.join(
            '  - serializedVersion: 1\n    m_StateMachine: {fileID: %d}\n    m_Position: {x: 270, y: %d, z: 0}'
            % (m, 90 + 160 * i) for i, m in enumerate(child_machines))
    else:
        csm = ' []'
    anys = list_yaml(['{{fileID: %d}' % t for t in any_trans])
    if sm_trans:
        rows = []
        for src, tids in sm_trans:
            rows.append('  - first: {fileID: %d}\n    second:' % src)
            for t in tids:
                rows.append('    - {fileID: %d}' % t)
        smt = '\n' + '\n'.join(rows)
    else:
        smt = ' {}'
    return f'''--- !u!1107 &{sid}
AnimatorStateMachine:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_ChildStates:{cs}
  m_ChildStateMachines:{csm}
  m_AnyStateTransitions:{anys}
  m_EntryTransitions: []
  m_StateMachineTransitions:{smt}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {{x: 50, y: 20, z: 0}}
  m_EntryPosition: {{x: 50, y: 120, z: 0}}
  m_ExitPosition: {{x: 800, y: 180, z: 0}}
  m_ParentStateMachinePosition: {{x: 770, y: 20, z: 0}}
  m_DefaultState: {{fileID: {default_id}}}
'''

blocks = []
# 1) 每个动作子状态机：4 状态 + 内部 Any State(Direction)
for action in ['Idle', 'Walk', 'Attack', 'Die']:
    sid_map = STATE[action]
    for d in DIRS:
        tid_exit = nid() if action == 'Attack' else None
        blocks.append(state_block(f'Zombie_{action}_{d}', sid_map[d], CLIP[action][d],
                                  [tid_exit] if tid_exit else [], (50, 50)))
        if tid_exit:
            blocks.append(trans_exit(tid_exit))
    any_ids = []
    self_ok = 1 if action == 'Attack' else 0
    for d in DIRS:
        t = nid()
        any_ids.append(t)
        blocks.append(trans_state(t, sid_map[d], [(6, 'Direction', DVAL[d])], self_ok))
    blocks.append(sm_block(SM[action], action, [sid_map[d] for d in DIRS],
                           sid_map['Down'], any_ids))

# 2) Base 层 Any State：Die 优先，Attack 其次（入口指向子状态机，self=0）
base_any_blocks = [
    trans_sm(nid(), SM['Die'], [(1, 'IsDead', 0)], 0),
    trans_sm(nid(), SM['Attack'], [(1, 'Attack', 0)], 0),
]
blocks.extend(base_any_blocks)
base_any_ids = [int(re.search(r'^--- !u!1101 &(\d+)', b, re.M).group(1)) for b in base_any_blocks]

# 3) Base 层 StateMachineTransitions：Idle<->Walk(Speed)、Attack->Idle(Exit 后)
smt_list = []
t = trans_machine(nid(), SM['Walk'], [(3, 'Speed', 0.01)])
blocks.append(t); smt_list.append((SM['Idle'], [int(re.search(r'&(\d+)', t).group(1))]))
t = trans_machine(nid(), SM['Idle'], [(4, 'Speed', 0.01)])
blocks.append(t); smt_list.append((SM['Walk'], [int(re.search(r'&(\d+)', t).group(1))]))
t = trans_machine(nid(), SM['Idle'], [])
blocks.append(t); smt_list.append((SM['Attack'], [int(re.search(r'&(\d+)', t).group(1))]))

# 4) Base 层
blocks.append(sm_block(SM['Base'], 'Base Layer', [], STATE['Idle']['Down'],
                       base_any_ids,
                       child_machines=[SM[a] for a in ['Idle', 'Walk', 'Attack', 'Die']],
                       sm_trans=smt_list))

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
  - m_Name: Direction
    m_Type: 3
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
    m_StateMachine: {fileID: 4500000000000000010}
    m_Mask: {fileID: 0}
    m_Motions: []
    m_Behaviours: []
    m_BlendingMode: 0
    m_SyncedLayerIndex: -1
    m_DefaultWeight: 0
    m_IKPass: 0
    m_SyncedLayerAffectsTiming: 0
    m_Controller: {fileID: 9100000}
'''

text = controller + '\n'.join(blocks)
open(CTRL, 'w', encoding='utf-8', newline='\n').write(text)

anchors = set(re.findall(r'^--- !u!\d+ &(-?\d+)', text, re.M))
refs = set(re.findall(r'fileID: (-?\d+)', text))
missing = [r for r in refs if r not in ('0', '7400000', '9100000') and r not in anchors]
print('states', text.count('--- !u!1102'), 'trans', text.count('--- !u!1101') + text.count('--- !u!1109'),
      'machines', text.count('--- !u!1107'), 'missing', missing)
# 检查空值键（避免上次的 YAML 格式问题）
bad = [l for l in text.splitlines() if re.match(r'^  m_\w+:\s*$', l)]
print('empty-value lines:', bad)
