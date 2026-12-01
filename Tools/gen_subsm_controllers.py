# -*- coding: utf-8 -*-
"""重建 Player 与 Zombie 的 AnimatorController 为「子状态机 + 内部 Any State 按方向选状态」结构。"""
import re

ROOT = r'D:\GithubProject\KeepAlive'
ANIM_P = ROOT + r'\Assets\_Project\Animation\Player'
ANIM_Z = ROOT + r'\Assets\_Project\Animation\Enemy'

DIRS = ['Down', 'Up', 'Left', 'Right']
DVAL = {'Down': 0, 'Up': 1, 'Left': 2, 'Right': 3}

P_STATE = {
    'Idle': {'Down': -2284058788649714492, 'Up': 1815967556153399535,
             'Left': -4366124854426498123, 'Right': 8063394267093708488},
    'Walk': {'Down': 2000000000000000001, 'Up': 2000000000000000002,
             'Left': 2000000000000000003, 'Right': 2000000000000000004},
    'AttackMelee': {'Down': 2100000000000000001, 'Up': 2100000000000000002,
                    'Left': 2100000000000000003, 'Right': 2100000000000000004},
    'AttackPistol': {'Down': 2200000000000000001, 'Up': 2200000000000000002,
                     'Left': 2200000000000000003, 'Right': 2200000000000000004},
    'Die': {'Down': 2300000000000000001, 'Up': 2300000000000000002,
            'Left': 2300000000000000003, 'Right': 2300000000000000004},
}
P_SM = {'Idle': 2192096484023830846, 'Walk': 4508277021004949483,
        'AttackMelee': 2400000000000000001, 'AttackPistol': 2400000000000000002,
        'Die': 2400000000000000003, 'Base': 9194415754799837177}
P_CLIP = {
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

Z_STATE = {
    'Idle': {'Down': 4100000000000000001, 'Up': 4100000000000000002,
             'Left': 4100000000000000003, 'Right': 4100000000000000004},
    'Walk': {'Down': 4200000000000000001, 'Up': 4200000000000000002,
             'Left': 4200000000000000003, 'Right': 4200000000000000004},
    'Attack': {'Down': 4300000000000000001, 'Up': 4300000000000000002,
               'Left': 4300000000000000003, 'Right': 4300000000000000004},
    'Die': {'Down': 4400000000000000001, 'Up': 4400000000000000002,
            'Left': 4400000000000000003, 'Right': 4400000000000000004},
}
Z_SM = {'Idle': 4500000000000000001, 'Walk': 4500000000000000002,
        'Attack': 4500000000000000003, 'Die': 4500000000000000004,
        'Base': 4500000000000000010}
Z_CLIP = {
    'Idle': {'Down': '8b1e' + format(0x01, '028x'), 'Up': '8b1e' + format(0x02, '028x'),
             'Left': '8b1e' + format(0x03, '028x'), 'Right': '8b1e' + format(0x04, '028x')},
    'Walk': {'Down': '8b1e' + format(0x11, '028x'), 'Up': '8b1e' + format(0x12, '028x'),
             'Left': '8b1e' + format(0x13, '028x'), 'Right': '8b1e' + format(0x14, '028x')},
    'Attack': {'Down': '8b1e' + format(0x21, '028x'), 'Up': '8b1e' + format(0x22, '028x'),
               'Left': '8b1e' + format(0x23, '028x'), 'Right': '8b1e' + format(0x24, '028x')},
    'Die': {'Down': '8b1e' + format(0x31, '028x'), 'Up': '8b1e' + format(0x32, '028x'),
            'Left': '8b1e' + format(0x33, '028x'), 'Right': '8b1e' + format(0x34, '028x')},
}

_uid = [0]
def nid():
    _uid[0] += 1
    return 4800000000000000000 + _uid[0]

def fmt_list(items, indent='  '):
    if not items:
        return ' []'
    return '\n' + '\n'.join(f'{indent}- {{fileID: {i}}}' for i in items)

def state_block(name, sid, clip_guid, trans_ids, pos):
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
  m_Transitions:{fmt_list(trans_ids)}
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

def conds_yaml(conds):
    if not conds:
        return ' []'
    return '\n' + '\n'.join(
        '  - m_ConditionMode: %d\n    m_ConditionEvent: %s\n    m_EventTreshold: %s' % (m, e, t)
        for (m, e, t) in conds)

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
    anys = fmt_list(any_trans, '  ')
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

def build(actions, state_ids, sm_ids, clip_ids, attack_names, params, out_path, controller_name, entry_state_id):
    global _uid
    _uid = [0]
    blocks = []
    for action in actions:
        sid_map = state_ids[action]
        for d in DIRS:
            tid_exit = nid() if action in attack_names else None
            blocks.append(state_block(f'{action}_{d}', sid_map[d], clip_ids[action][d],
                                      [tid_exit] if tid_exit else [], (50, 50)))
            if tid_exit:
                blocks.append(trans_exit(tid_exit))
        any_ids = []
        self_ok = 1 if action in attack_names else 0
        for d in DIRS:
            t = nid()
            any_ids.append(t)
            blocks.append(trans_state(t, sid_map[d], [(6, 'Direction', DVAL[d])], self_ok))
        blocks.append(sm_block(sm_ids[action], action, [sid_map[d] for d in DIRS],
                               sid_map['Down'], any_ids))
    base_any_blocks = []
    base_any_blocks.append(trans_sm(nid(), sm_ids['Die'], [(1, 'IsDead', 0)], 0))
    for a in attack_names:
        trig = 'AttackMelee' if a == 'AttackMelee' else ('AttackPistol' if a == 'AttackPistol' else 'Attack')
        base_any_blocks.append(trans_sm(nid(), sm_ids[a], [(1, trig, 0)], 0))
    for b in base_any_blocks:
        blocks.append(b)
    base_any_ids = [int(re.search(r'^--- !u!1101 &(\d+)', b, re.M).group(1)) for b in base_any_blocks]
    smt_list = []
    t = trans_machine(nid(), sm_ids['Walk'], [(3, 'Speed', 0.01)])
    blocks.append(t); smt_list.append((sm_ids['Idle'], [int(re.search(r'&(\d+)', t).group(1))]))
    t = trans_machine(nid(), sm_ids['Idle'], [(4, 'Speed', 0.01)])
    blocks.append(t); smt_list.append((sm_ids['Walk'], [int(re.search(r'&(\d+)', t).group(1))]))
    for a in attack_names:
        t = trans_machine(nid(), sm_ids['Idle'], [])
        blocks.append(t); smt_list.append((sm_ids[a], [int(re.search(r'&(\d+)', t).group(1))]))
    blocks.append(sm_block(sm_ids['Base'], 'Base Layer', [], entry_state_id,
                           base_any_ids,
                           child_machines=[sm_ids[a] for a in actions],
                           sm_trans=smt_list))
    plist = ''
    for pn, pt in params:
        plist += f'''  - m_Name: {pn}
    m_Type: {pt}
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {{fileID: 9100000}}
'''
    controller = f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!91 &9100000
AnimatorController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {controller_name}
  serializedVersion: 5
  m_AnimatorParameters:
{plist}  m_AnimatorLayers:
  - serializedVersion: 5
    m_Name: Base Layer
    m_StateMachine: {{fileID: {sm_ids['Base']}}}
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
    text = controller + '\n'.join(blocks)
    open(out_path, 'w', encoding='utf-8', newline='\n').write(text)
    anchors = set(re.findall(r'^--- !u!\d+ &(-?\d+)', text, re.M))
    refs = set(re.findall(r'fileID: (-?\d+)', text))
    missing = [r for r in refs if r not in ('0', '7400000', '9100000') and r not in anchors]
    print(f'{controller_name}: states={text.count("--- !u!1102")} '
          f'trans={text.count("--- !u!1101") + text.count("--- !u!1109")} '
          f'machines={text.count("--- !u!1107")} missing={missing}')

build(['Idle', 'Walk', 'AttackMelee', 'AttackPistol', 'Die'], P_STATE, P_SM, P_CLIP,
      ['AttackMelee', 'AttackPistol'],
      [('Speed', 1), ('IsDead', 4), ('IsCrouching', 4), ('Direction', 3), ('AttackMelee', 9), ('AttackPistol', 9)],
      ANIM_P + r'\Animator.controller', 'Animator', P_STATE['Idle']['Down'])
build(['Idle', 'Walk', 'Attack', 'Die'], Z_STATE, Z_SM, Z_CLIP, ['Attack'],
      [('Speed', 1), ('Direction', 3), ('IsDead', 4), ('Attack', 9)],
      ANIM_Z + r'\ZombieAnimator.controller', 'ZombieAnimator', Z_STATE['Idle']['Down'])
