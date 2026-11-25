# -*- coding: utf-8 -*-
"""生成 KeepAlive 策划案 Plantting.docx（五个部分）。"""
from docx import Document
from docx.shared import Pt, RGBColor, Cm
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

EA = '微软雅黑'
OUT = r'D:\GithubProject\KeepAlive\Plantting.docx'

def set_run(run, size=10.5, bold=False, color=None, italic=False):
    run.font.name = EA
    run.font.size = Pt(size)
    run.bold = bold
    run.italic = italic
    if color is not None:
        run.font.color.rgb = RGBColor(*color)
    run._element.rPr.rFonts.set(qn('w:eastAsia'), EA)

def h(doc, text, level):
    sizes = {0: 24, 1: 16, 2: 13, 3: 11.5, 4: 11}
    p = doc.add_heading('', level=level)
    r = p.add_run(text)
    set_run(r, size=sizes.get(level, 11), bold=True,
            color=(0x1F, 0x3B, 0x5C) if level <= 1 else (0x33, 0x33, 0x33))
    return p

def para(doc, text, bold=False, size=10.5, color=None, space_after=4):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(space_after)
    r = p.add_run(text)
    set_run(r, size=size, bold=bold, color=color)
    return p

def bullet(doc, text, size=10.5):
    p = doc.add_paragraph(style='List Bullet')
    p.paragraph_format.space_after = Pt(2)
    r = p.add_run(text)
    set_run(r, size=size)
    return p

def shade(cell, hex_fill):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement('w:shd')
    shd.set(qn('w:val'), 'clear')
    shd.set(qn('w:fill'), hex_fill)
    tcPr.append(shd)

def table(doc, headers, rows, widths=None):
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = 'Table Grid'
    for i, htxt in enumerate(headers):
        c = t.rows[0].cells[i]
        c.text = ''
        r = c.paragraphs[0].add_run(htxt)
        set_run(r, size=9.5, bold=True, color=(0xFF, 0xFF, 0xFF))
        shade(c, '1F3B5C')
    for row in rows:
        cells = t.add_row().cells
        for i, val in enumerate(row):
            cells[i].text = ''
            r = cells[i].paragraphs[0].add_run(str(val))
            set_run(r, size=9.5)
    if widths:
        for row in t.rows:
            for i, w in enumerate(widths):
                row.cells[i].width = Cm(w)
    return t

def labeled(doc, label, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(2)
    r1 = p.add_run(label)
    set_run(r1, bold=True)
    r2 = p.add_run(text)
    set_run(r2)
    return p

doc = Document()

# ═══════════════ 封面 ═══════════════
p = doc.add_paragraph(); p.paragraph_format.space_after = Pt(120)
r = p.add_run('KeepAlive 策划案'); set_run(r, size=30, bold=True, color=(0x1F,0x3B,0x5C))
p = doc.add_paragraph(); p.paragraph_format.space_after = Pt(8)
r = p.add_run('单机单地图生存射击 · 第二阶段开发总纲'); set_run(r, size=15, color=(0x59,0x59,0x59))
p = doc.add_paragraph(); p.paragraph_format.space_after = Pt(30)
r = p.add_run('版本 v1.0 · 2025-11'); set_run(r, size=11, color=(0x8C,0x8C,0x8C))

# 目录说明
h(doc, '文档结构', 1)
for line in ['第一部分　策划（L0 Demo 定义 / L1 玩法循环 / L2 主体域与系统 / L3 功能闭环 / L4 逻辑与表现包）',
             '第二部分　内容定义（内容清单表 / 数值配置规范）',
             '第三部分　资源（美术规范 / 动画规范 / 音频规范与触发点清单）',
             '第四部分　开发（系统设计文档模板 / 功能开发流程 / 目录与场景规范）',
             '第五部分　验收（逻辑层 DoD / 表现验收 / 闭环开发流总览）']:
    para(doc, line, size=11)
doc.add_page_break()

# ═══════════════ 第一部分 策划 ═══════════════
h(doc, '第一部分　策划', 1)

h(doc, '1.1 L0：Demo 定义', 2)
labeled(doc, '一句话体验承诺：', '玩家在末日小岛上，靠搜刮与制作在丧尸威胁下生存，集齐材料修船逃生。')
h(doc, '15 分钟一局剧本', 3)
bullet(doc, '0–3 分钟：出生，搜索最近的房屋，拿到基础物资。')
bullet(doc, '3–8 分钟：遭遇丧尸（战斗或躲避），发现资源点，开始制作。')
bullet(doc, '8–12 分钟：木板收集、危险区推进、背包空间吃紧。')
bullet(doc, '12–15 分钟：修船、摆脱追击、结算。')
para(doc, '验收：任意读者读完剧本后，能一句话说出"这游戏在玩什么"。', bold=True)

h(doc, '1.2 L1：玩法循环（5 条）', 2)
table(doc,
      ['循环', '说明', '作用'],
      [['核心循环', '搜刮 → 获得资源 → 变得更强 → 进入更危险区域 → 搜刮', '局内主线行为模式'],
       ['生存压力', '状态值不断衰减，寻找水和食物维持状态，并进一步探索', '推动探索的底层压力'],
       ['战斗循环', '搜寻中遇丧尸，清理或躲避，并搜寻物资', '提高资源获取的难度与压力'],
       ['决策循环', '搜刮获取不同资源，有限背包空间下的取舍决策', '空间决策的乐趣'],
       ['制作循环', '用现有物品等价或亏损换取缓解现状的物资，或制作变强工具', '提高决策选择，消耗材料']],
      widths=[2.6, 9.0, 4.6])
para(doc, '验收：每条循环能独立描述"玩家动机 → 行为 → 回报"。', bold=True)

h(doc, '1.3 L2：主体域与系统', 2)
para(doc, 'L2 分两级：先按"谁"分主体域（L2-A），再在每个域下分系统（L2-B）。', bold=True)
h(doc, 'L2-A 主体域（7 个）', 3)
table(doc,
      ['域', '管什么', '对应代码'],
      [['世界/地图', '场景、区域、容器、物资点、出口、室内外', 'System/MapSpawner、Searchable、Boat、MapConfig'],
       ['玩家', '移动、瞄准、输入、生存、背包、装备、使用', 'Entities/Player/*、Inventory/Entities/Player/*'],
       ['怪物', 'AI、刷怪、攻击、受击、掉落', 'Core/AI、States/EnemyStates、EnemySpawnSystem'],
       ['物品', '分类、掉落、拾取、材料、合成产物', 'Inventory/Data/*、LootItem'],
       ['武器/战斗', '武器、弹道、伤害、噪音', 'WeaponController、Bullet、IWeaponBehavior'],
       ['流程', '开局、结算、胜负、重开', 'BattleState、ResultState'],
       ['表现', 'HUD、音效、动画、特效（横切所有域）', 'UI/*、Inventory/UI/*']],
      widths=[2.6, 7.2, 6.4])
h(doc, 'L2-B 系统（每域下的能力）', 3)
table(doc,
      ['域', '系统'],
      [['世界/地图', '区域划分（危险度/室内外）、容器搜索、物资刷新、出口交付'],
       ['玩家', '移动、输入、生存数值、背包、装备、物品使用、武器持有'],
       ['怪物', 'AI 状态机、刷怪、攻击、受击反馈、掉落'],
       ['物品', '分类配置、掉落表、拾取、堆叠/空间、制作配方'],
       ['武器/战斗', '开火策略、弹道、命中判定、噪音'],
       ['流程', '开局发放、通关、死亡、结算'],
       ['表现', 'HUD、音效、动画、特效、UI 面板']],
      widths=[3.0, 13.2])
h(doc, '循环 × 域矩阵', 3)
table(doc,
      ['循环', '世界/地图', '玩家', '怪物', '物品', '武器/战斗', '流程', '表现'],
      [['搜刮', '容器/刷新', '背包/拾取', '—', '掉落表', '—', '—', 'HUD/UI'],
       ['生存', '—', '数值/消耗', '—', '消耗品', '—', '—', 'HUD/音效'],
       ['战斗', '—', '输入/移动', 'AI/刷怪', '—', '开火/弹道', '—', '特效/枪声'],
       ['决策', '—', '背包空间', '—', '物品价值', '—', '—', '背包 UI'],
       ['制作', '—', '交互', '—', '配方/材料', '—', '—', '制作 UI'],
       ['推进', '区域/出口', '交付', '—', '木板', '—', '结算', '—']],
      widths=[1.8, 2.3, 2.3, 2.0, 2.2, 2.4, 1.5, 1.7])
para(doc, '验证方法：每个循环的每个动作都能落到某个域的系统上；有动作找不到系统支撑，即清单遗漏。', bold=True)

h(doc, '1.4 L3：功能闭环清单（37 个）', 2)
para(doc, '闭环 = 一个玩家意图 → 一次世界响应 → 一个反馈。状态：✅ 逻辑完成 / 🟡 半成品 / ❌ 全缺。')
l3 = [
 ('世界/地图', '容器搜索', 'E 搜索容器 → 掉落生成 → 变暗', '✅ 逻辑 / 🟡 表现'),
 ('世界/地图', '容器搜索', '等待刷新 → 恢复可搜', '✅'),
 ('世界/地图', '物资刷新', '开局随机放置箱子/木板', '✅'),
 ('世界/地图', '出口交付', 'E 逐个交木板 → 进度提示', '✅'),
 ('世界/地图', '出口交付', '交满 3 个 → 通关 → 结算', '✅'),
 ('世界/地图', '区域划分', '进入危险区 → 敌人/物资变化', '❌'),
 ('世界/地图', '区域划分', '进室内 → 屋顶遮罩 + 镜头', '❌'),
 ('世界/地图', '区域划分', '地面类型 → 脚步声（可选）', '❌'),
 ('玩家', '移动', '输入 → 移动/冲刺/蹲伏 → 位移+动画', '✅'),
 ('玩家', '输入', '开背包 → 输入闸门', '✅'),
 ('玩家', '生存', '时间 → 饥/渴/温衰减 → 归零扣血', '✅'),
 ('玩家', '生存', '被咬概率 → 出血 → 持续掉血', '✅'),
 ('玩家', '背包', 'F 拾取 → 入包/堆叠/部分拾取', '✅'),
 ('玩家', '背包', '拖拽 → 格子移动/旋转', '🟡 UI'),
 ('玩家', '背包', '点击 → 装备/卸下', '✅'),
 ('玩家', '背包', '拖到右面板 → 丢弃', '🟡 UI'),
 ('玩家', '使用', '点击消耗品 → 回血/食/水/止血', '✅'),
 ('玩家', '武器持有', '装备主武器 → 手上换模型', '✅'),
 ('玩家', '武器持有', '主/副切换（1/2 键）', '❌'),
 ('怪物', 'AI', '看见/听到 → 追击 → 攻击 → 脱离', '✅'),
 ('怪物', '刷怪', '计时 → 刷新 → 上限 → 回收', '✅'),
 ('怪物', '攻击', '咬到玩家 → 伤害 + 出血', '✅'),
 ('怪物', '掉落', '死亡 → 掉落表 → 掉落物', '✅'),
 ('物品', '分类', '物品定义（配置文件）', '✅ 骨架'),
 ('物品', '掉落/拾取', '掉落物生成/查询/拾取', '✅'),
 ('物品', '制作', '打开制作面板 → 显示可用配方', '❌'),
 ('物品', '制作', '选配方 → 校验材料 → 扣除', '❌'),
 ('物品', '制作', '合成完成 → 产物入包', '❌'),
 ('武器/战斗', '开火', '左键 → 门禁 → 发射', '✅'),
 ('武器/战斗', '开火', '近战 → 范围 → 伤害击退', '✅'),
 ('武器/战斗', '开火', 'R/空枪 → 换弹', '✅'),
 ('武器/战斗', '弹道', '碰撞 → 伤害/穿透/击退/闪红', '✅'),
 ('武器/战斗', '噪音', '开枪 → 敌人被吸引', '✅'),
 ('流程', '开局', '出生 → 发放装备', '✅'),
 ('流程', '结算', '死亡 → 2 秒 → 结算', '✅'),
 ('流程', '结算', '通关 → 结算', '✅'),
 ('流程', '重开', '回主菜单 → 新局随机', '✅'),
]
table(doc, ['域', '系统', '闭环（意图 → 响应 → 反馈）', '状态'], l3, widths=[2.0, 2.4, 8.2, 3.2])
para(doc, '合计：✅ 约 30 个（逻辑层），🟡 3 个（背包 UI），❌ 7 个（制作 3、区域 3、主副切换 1）。', bold=True)
para(doc, '判定标准：一个意图；可独立验收；逻辑/表现可分离；依赖只看"已完成"的闭环。')

h(doc, '1.5 L4：逻辑包 + 表现包', 2)
h(doc, '拆分方法', 3)
table(doc,
      ['包', '要素', '回答什么'],
      [['逻辑包', '① 数据契约', '需要哪些字段/枚举/配置（先定数据形状，改它 = 重构）'],
       ['逻辑包', '② 规则', '允许/拒绝、数值怎么算'],
       ['逻辑包', '③ 触发入口', '谁发起（按键/交互/事件）'],
       ['逻辑包', '④ 对外接口', '方法 + 事件（给表现层与其他系统）'],
       ['逻辑包', '⑤ 验收清单', '逻辑 6 条 DoD'],
       ['表现包', '① 资源清单', '要什么图/音/动画'],
       ['表现包', '② 驱动', '订阅哪个事件 / 读哪个数据'],
       ['表现包', '③ 反馈', '动画/音效/UI/特效'],
       ['表现包', '④ 验收', '观感（到位/节奏/可读性）']],
      widths=[2.2, 3.2, 10.8])
h(doc, '三条原则', 3)
bullet(doc, '逻辑先验收、表现后开工（逻辑 6 条全过才做表现，否则特效掩盖逻辑 bug）。')
bullet(doc, '逻辑包不依赖表现（占位资源即可验收）。')
bullet(doc, '每个包 0.5–3 天可交付，太大再拆、太小合并。')

h(doc, '1.6 七个缺失闭环的 L4 包', 2)
h(doc, '总览与依赖', 3)
para(doc, 'A 地图区域（先做）：闭环 6 区域划分 → 闭环 7 室内外 → 闭环 8 地面类型（可选）。')
para(doc, 'B 制作（依赖物品材料）：物品分类补全（材料）→ 闭环 26 → 27 → 28。')
para(doc, 'C 武器切换（依赖武器分类 + 长枪内容）：闭环 19。')

h(doc, 'A-1 闭环 6：进入危险区（区域划分）', 4)
labeled(doc, '意图/响应/反馈：', '移动到新区域 → 识别所在区域并发事件 → HUD 区域提示。')
labeled(doc, '逻辑包 · 数据契约：', 'ZoneSO { ZoneId, 名称, 危险等级 }；ZoneMarker（Trigger，绑定 ZoneSO）。')
labeled(doc, '逻辑包 · 规则：', '进入/离开 ZoneMarker 更新当前区域；同一区域不重复发事件。')
labeled(doc, '逻辑包 · 接口：', 'ZoneManager.GetCurrentZone()；ZoneChangedEvent { from, to }。')
labeled(doc, '逻辑包 · 验收：', '进区/出区事件正确；当前区域可查询；重复进入不重复发。')
labeled(doc, '逻辑包 · 扩展预留：', 'ZoneSO 加敌人倍率/物资倍率字段（本期不消费）。')
labeled(doc, '表现包：', '订阅 ZoneChangedEvent → HUD 区域名淡入淡出 + 危险区色调；验收：进危险区有可感知提示。')

h(doc, 'A-2 闭环 7：进室内 → 屋顶遮罩 + 镜头', 4)
labeled(doc, '意图/响应/反馈：', '走进房屋 → 判定室内外状态 → 屋顶消失 + 镜头拉近。')
labeled(doc, '逻辑包 · 数据契约：', 'IndoorZone（Trigger，绑定屋顶 Tilemap 引用）；IsIndoor 状态。')
labeled(doc, '逻辑包 · 接口：', 'IndoorStateChangedEvent { isIndoor, house }。')
labeled(doc, '逻辑包 · 验收：', '进出房屋事件正确、IsIndoor 可查询；多房屋按 house 区分（本期单房屋）。')
labeled(doc, '表现包：', 'RoofController 屋顶层 alpha 淡出（0.3s）；CameraController orthographicSize 平滑缩小/恢复；验收：进房屋顶消失+镜头拉近，出房恢复无跳动。')

h(doc, 'A-3 闭环 8：地面类型 → 脚步声（可选）', 4)
labeled(doc, '意图/响应/反馈：', '走不同地面 → 查询脚下类型 → 不同脚步音效。')
labeled(doc, '逻辑包：', 'GroundType { Grass, Concrete, Indoor, Water }；GroundDetector 查脚下 Tile；变化时发 GroundChangedEvent。验收：日志显示类型随移动变化。')
labeled(doc, '表现包：', 'FootstepAudio 订阅事件 + 移动状态；每种地面 1–2 个脚步音效。')

h(doc, 'B-1 闭环 26：打开制作面板', 4)
labeled(doc, '意图/响应/反馈：', '打开制作 → 显示配方列表（按材料是否足够标记）→ 面板打开 + 高亮。')
labeled(doc, '逻辑包 · 数据契约：', 'RecipeSO { outputConfig, inputs[{config,count}], craftTime }；RecipeListSO { recipes[] }（预留解锁/地图字段）。')
labeled(doc, '逻辑包 · 规则：', '材料足够 → CanCraft=true；不足 → 可见但置灰。')
labeled(doc, '逻辑包 · 接口：', 'CraftSystem.GetRecipes()；CraftSystem.CanCraft(recipe)。')
labeled(doc, '逻辑包 · 验收：', '占位列表显示全部配方；材料变化时可用状态正确刷新。')
labeled(doc, '表现包：', '面板底图/配方行/材料图标；订阅 OnInventoryChanged 重算 CanCraft；开启动画、置灰、缺料红字。')

h(doc, 'B-2 闭环 27：选配方 → 校验 → 扣除', 4)
labeled(doc, '逻辑包 · 规则：', '材料不足拒绝；制作中禁止重复发起；本期不做取消。')
labeled(doc, '逻辑包 · 接口：', 'CraftSystem.TryCraft(recipe)；OnCraftStarted / OnCraftFailed(reason)。')
labeled(doc, '逻辑包 · 验收：', '材料够 → 扣对数量；不够 → 拒绝不扣；重复点 → 忽略。（材料扣除复用 ConsumeByConfig）')
labeled(doc, '表现包：', '进度条动画、成功/失败音效。')

h(doc, 'B-3 闭环 28：合成完成 → 产物入包', 4)
labeled(doc, '逻辑包 · 规则：', '计时到 → AddItem(产物)；背包满 → 掉落地上（复用现有掉落逻辑）。')
labeled(doc, '逻辑包 · 接口：', 'OnCraftCompleted(outputConfig)。')
labeled(doc, '逻辑包 · 验收：', '产物进包；背包满 → 掉地上；耗时正确。')
labeled(doc, '表现包：', '产物飞入背包动画 + 成功音效。')

h(doc, 'C-1 闭环 19：主/副武器切换', 4)
labeled(doc, '意图/响应/反馈：', '按 1/2 切换主/副武器 → 当前手持槽切换 → 手上模型切换。')
labeled(doc, '逻辑包 · 数据契约：', 'RangedWeaponConfigSO.Category { Primary 长枪, Secondary 手枪 }；PlayerInventory.CurrentSlot（当前手持槽）。')
labeled(doc, '逻辑包 · 规则：', '长枪→主槽、手枪/刀→副槽（装备分流）；按 1 切主槽、按 2 切副槽；槽空忽略。')
labeled(doc, '逻辑包 · 接口：', 'PlayerInventory.SetCurrentSlot(type)；OnCurrentSlotChanged。')
labeled(doc, '逻辑包 · 验收：', '装备分流正确；切换只切有武器的槽；空槽不变。')
labeled(doc, '表现包：', 'PlayerEquipment 从"监听主槽"改为"监听当前手持槽"；切枪音效（可选）。依赖：武器分类字段 + 长枪内容（可临时把某武器配成 Primary 测试）。')

h(doc, '1.7 建议开发顺序', 2)
table(doc,
      ['顺序', '包', '理由'],
      [['1', '物品分类补全（材料）', '制作的前置，也是内容量缺口'],
       ['2', '闭环 26 → 27 → 28（制作）', '最大玩法缺口，做完决策循环才完整'],
       ['3', '闭环 6 区域 → 7 室内外', '地图/房屋是探索的载体，做完搜刮有层次'],
       ['4', '闭环 19 主副切换', '需要长枪内容，放最后'],
       ['5', '闭环 8 脚步声', '表现向，最后补']],
      widths=[1.6, 6.2, 8.4])
doc.add_page_break()

# ═══════════════ 第二部分 内容定义 ═══════════════
h(doc, '第二部分　内容定义', 1)

h(doc, '2.1 内容清单表（四张，状态：✅ 完成 / 🟡 占位 / ❌ 缺失 / ⏳ 待定）', 2)
h(doc, '表 1：物品清单', 3)
table(doc,
      ['类别', '物品名', '配置资产', '图标', '尺寸(格)', '堆叠', '图标状态', '逻辑状态', '备注'],
      [['远程武器', 'Pistol', 'Pistol.asset', 'Pistol.png', '1×4', '1', '✅', '✅', '主/副槽待定'],
       ['近战武器', 'Dagger', 'Dagger.asset', '—', '1×2', '1', '🟡', '✅', ''],
       ['弹药', '9mm', '9mm.asset', '—', '1×1', '60', '🟡', '✅', ''],
       ['消耗品', 'Water', 'Water.asset', '—', '1×1', '5', '🟡', '✅', '口渴+40'],
       ['消耗品', 'Bandage', 'Bandage.asset', '—', '1×1', '5', '🟡', '✅', '止血'],
       ['消耗品', 'FirstAidKit', 'FirstAidKit.asset', '—', '2×2', '1', '🟡', '✅', '回血 40'],
       ['材料', 'Plank 木板', 'Plank.asset', '—', '1×1', '20', '🟡', '✅', '船交付'],
       ['材料', 'Cloth 布', '❌', '—', '1×1', '20', '❌', '❌', '制作绷带'],
       ['材料', 'Metal 铁', '❌', '—', '1×1', '20', '❌', '❌', '制作工具'],
       ['装备', 'Backpack', 'NewBackpack.asset', '—', '2×2', '1', '🟡', '✅', '容器 5×4'],
       ['装备', 'Coat', 'Coat.asset', '—', '2×2', '1', '🟡', '✅', '保暖'],
       ['工具', '❌', '—', '—', '—', '—', '❌', '❌', '制作系统配套']],
      widths=[1.7, 2.4, 2.6, 1.7, 1.4, 1.0, 1.5, 1.5, 2.4])
h(doc, '表 2：敌人清单', 3)
table(doc,
      ['种类', '配置资产', '预制体', '血量', '速度', '攻击', '掉落表', '动画', '状态'],
      [['普通僵尸', 'NewEnemyConfig.asset', 'EnemyEntity.prefab', '50', '2', '10', 'EnemyLootTable', '🟡', '✅逻辑/🟡表现'],
       ['跑尸', '❌', '—', '—', '—', '—', '—', '❌', '⏳'],
       ['胖尸', '❌', '—', '—', '—', '—', '—', '❌', '⏳']],
      widths=[2.0, 3.2, 2.8, 1.2, 1.2, 1.2, 2.6, 1.0, 1.6])
h(doc, '表 3：配方清单（制作系统用）', 3)
table(doc,
      ['产物', '材料1×数量', '材料2×数量', '材料3×数量', '耗时(s)', '状态'],
      [['绷带', '布×2', '—', '—', '1.0', '❌'],
       ['燃烧瓶', '酒瓶×1', '布×1', '汽油×1', '2.0', '❌'],
       ['修理工具', '铁×2', '木板×1', '—', '2.0', '❌'],
       ['木板', '木材×1', '—', '—', '1.0', '❌（示例）']],
      widths=[3.0, 2.6, 2.6, 2.6, 1.8, 2.0])
h(doc, '表 4：地图/场景清单', 3)
table(doc,
      ['类别', '名称', '内容', '点位/触发器', '状态'],
      [['地图', '主岛', 'Tilemap 地面/墙/装饰', '出生点、ChestPoints、ItemPoints、船', '✅ 基础'],
       ['建筑', '房屋A', '室内区域 + 屋顶层 + 柜子', 'IndoorZone（待加）', '❌'],
       ['区域', '危险区', '敌人密度/物资', 'ZoneMarker（待加）', '❌'],
       ['出口', '船', '木板×3 交付', 'Boat 组件', '✅']],
      widths=[1.8, 2.2, 5.6, 4.6, 1.8])

h(doc, '2.2 数值配置规范', 2)
bullet(doc, '原则：所有可变数值都在 ScriptableObject 里，代码只读不写死。')
bullet(doc, '约定：一份 SO 一份配置；新建内容先建配置再写逻辑（已有：PlayerConfigSO / EnemyConfigSO / MapConfigSO）。')
bullet(doc, '物品尺寸与堆叠、敌人参数、生存速率、掉落概率、噪音半径等全部走 SO 字段。')
bullet(doc, '新增数值表（待补）：生存衰减基准值表、敌人难度阶梯表、配方数值表。')
doc.add_page_break()

# ═══════════════ 第三部分 资源 ═══════════════
h(doc, '第三部分　资源', 1)

h(doc, '3.1 美术规范', 2)
h(doc, '像素与世界单位（PPU）', 3)
para(doc, '公式：世界单位尺寸 = 像素尺寸 ÷ PPU。Unity 默认 PPU=100 是"过大/过小"的根源。', bold=True)
table(doc,
      ['项', '规定'],
      [['像素基准', '1 个地面格 = 16×16（或 32×32，二选一一次定死）'],
       ['PPU', 'PPU = 像素基准（16 或 32）→ 1 tile = 1×1 世界单位'],
       ['对照（PPU=16）', '16px=1格；32px=2格；24px=1.5格；8px=半格'],
       ['导入设置', 'Pixels Per Unit=16；Filter Mode=Point（像素风）；Compression=None'],
       ['命名规范', 'char_player_walk_0 / tile_grass_01 / icon_item_plank（程序按名索引）'],
       ['图层顺序', 'SortingLayer：地面 < 角色 < 屋顶 < 特效']],
      widths=[3.2, 13.0])
h(doc, '动画规格（每个角色一张表）', 3)
table(doc,
      ['项', '例（玩家）'],
      [['动作清单', 'Idle / Walk / Sprint / Crouch / Attack / Reload / Hurt / Dead'],
       ['方向数', '2 向（左右翻转，最省）或 4 向'],
       ['每动作帧数', 'Walk=4 帧、Attack=3 帧……'],
       ['帧率', 'Walk=8fps、Attack=12fps'],
       ['参数契约（铁律）', '沿用 Speed / IsDead / IsCrouching 参数名，换装动画必须同名']],
      widths=[4.0, 12.2])

h(doc, '3.2 音频规范', 2)
h(doc, '音效资源规范', 3)
table(doc,
      ['项', '规定'],
      [['命名', 'sfx_<系统>_<对象>_<动作>，如 sfx_weapon_pistol_fire'],
       ['格式', 'WAV 短音效（<2s）；OGG 长音效（环境/音乐）'],
       ['音量层级', '环境 -12dB / 音效 -6dB / UI -10dB'],
       ['触发方式', '走 AudioManager（已有），不直接 PlayClipAtPoint']],
      widths=[3.2, 13.0])
h(doc, '音频触发点清单 —— 已有通路（✅ 已接，缺素材）', 3)
table(doc,
      ['触发点', '代码位置', '音效字段', '素材', '优先级'],
      [['枪械开火', 'WeaponController.TryFire', 'FireSound', '❌', '⭐⭐'],
       ['空枪', 'WeaponController.TryFire（无弹）', 'EmptySound', '❌', '⭐'],
       ['换弹', 'WeaponController.TryReload', 'ReloadSound', '❌', '⭐⭐'],
       ['子弹命中', 'Bullet.OnTriggerEnter2D', 'HitSound', '❌', '⭐⭐']],
      widths=[2.6, 6.0, 3.0, 1.6, 1.6])
h(doc, '音频触发点清单 —— 待接通路（❌ 需新增触发）', 3)
table(doc,
      ['触发点', '建议事件来源', '音效命名', '优先级'],
      [['近战挥砍', 'MeleeSwingBehavior.Fire', 'sfx_melee_swing', '⭐⭐'],
       ['玩家受伤', 'PlayerStatus.TakeDamage', 'sfx_player_hurt', '⭐⭐'],
       ['玩家死亡', 'PlayerStatus.HandleDied', 'sfx_player_die', '⭐⭐'],
       ['敌人受击', 'EnemyEntity.TakeDamage', 'sfx_enemy_hit', '⭐⭐'],
       ['敌人死亡', 'EnemyEntity.HandleDied', 'sfx_enemy_die', '⭐⭐'],
       ['拾取物品', 'LootItem.PickUp', 'sfx_pickup', '⭐'],
       ['搜索容器', 'Searchable.Search', 'sfx_search_open', '⭐⭐'],
       ['容器刷新', 'Searchable.Update（刷新时）', 'sfx_search_refresh', '⭐'],
       ['丢弃物品', 'PlayerItemUser.Drop', 'sfx_drop', '⭐'],
       ['使用物品', 'PlayerItemUser.TryUse', '按效果分（喝水/吃药）', '⭐'],
       ['脚步（走）', '移动 + GroundType', 'sfx_footstep_<ground>', '⭐⭐'],
       ['开门', 'IndoorZone 进入', 'sfx_door_open', '⭐'],
       ['交木板', 'Boat.Interact', 'sfx_boat_deliver', '⭐'],
       ['通关', 'LevelCompletedEvent', 'sfx_boat_depart', '⭐⭐'],
       ['UI 点击', 'Button onClick', 'sfx_ui_click', '⭐']],
      widths=[2.6, 6.2, 5.0, 1.6])
doc.add_page_break()

# ═══════════════ 第四部分 开发 ═══════════════
h(doc, '第四部分　开发', 1)

h(doc, '4.1 系统设计文档模板（L4 逻辑包的详细版）', 2)
para(doc, '定位：策划案 L4 是"做什么"，设计文档是"怎么做"（数据/类/接口/衔接/边界/扩展）。')
table(doc,
      ['要素', '内容'],
      [['① 数据契约', '字段类型、默认值、序列化（如 RecipeSO 字段清单）'],
       ['② 类结构', '哪个类、挂哪个物体、职责（如 CraftSystem 挂制作台）'],
       ['③ 方法签名', '公开接口（如 CraftSystem.GetRecipes() → IReadOnlyList<RecipeSO>）'],
       ['④ 衔接点', '改哪个文件、复用哪个方法（如材料扣除复用 ConsumeByConfig）'],
       ['⑤ 边界异常', '拒绝条件与约定（如制作中死亡：中断、不退还，本期约定）'],
       ['⑥ 扩展点', '预留字段（如 RecipeListSO 预留 mapFilter 解锁字段）']],
      widths=[3.0, 13.2])

h(doc, '4.2 功能开发流程（7 步模板）', 2)
table(doc,
      ['步骤', '产出'],
      [['① 确定功能与验收', '一句话闭环 + 逻辑层 6 条验收清单'],
       ['② 调研实现方式', '2–3 种方案对比 + 选定方案'],
       ['③ 依赖分析（三问）', '数据源是什么 / 谁消费 / 前置后置'],
       ['④ 职责划分', '哪些脚本参与；谁逻辑、谁数据、谁表现'],
       ['⑤ 契约设计', '数据字段与枚举 + 事件签名 + 查询方法'],
       ['⑥ 实现顺序', '数据先行 → 逻辑 → 表现（消费者逐个加）'],
       ['⑦ 验收', '按①的 6 条跑一遍（占位资源即可判定）']],
      widths=[4.4, 11.8])

h(doc, '4.3 目录与场景规范（简）', 2)
bullet(doc, '代码按域组织（与 L2-A 一致）：Entities/Player、Core/AI、Inventory/Data、System 等，命名空间暂不迁移。')
bullet(doc, '资产：Prefabs/Configs（SO）、Prefabs/Entities（实体）、Art（图标/角色/环境）、Audio（音效）。')
bullet(doc, '场景：MainScene（主菜单）→ BattleScene（战斗，Addressables）。')
bullet(doc, 'Git：.meta 与源文件一起提交；改资源前先保存场景。')
doc.add_page_break()

# ═══════════════ 第五部分 验收 ═══════════════
h(doc, '第五部分　验收', 1)

h(doc, '5.1 逻辑层验收（6 条 DoD）', 2)
table(doc,
      ['#', '标准', '怎么查'],
      [['1', '主路径通', '正常流程走一遍（占位资源）'],
       ['2', '分支路径全', '失败/边界/重复触发不崩、行为正确'],
       ['3', '数据正确', '日志验证关键数值变化'],
       ['4', '状态闭环', '能进能出、无残留（重进数据不脏）'],
       ['5', '契约稳定', '事件签名/数据字段定稿，之后不再大改'],
       ['6', '接口不泄漏实现', '表现方只需读数据 + 订阅事件']],
      widths=[1.0, 4.6, 10.6])
para(doc, '核心原则：逻辑层验收完全不依赖美术资源。6 条全过 → 可进表现层。', bold=True)

h(doc, '5.2 表现层验收', 2)
bullet(doc, '到位：该有的都有（资源无缺失）。')
bullet(doc, '节奏：时机与速度合适（淡入淡出、动作时长）。')
bullet(doc, '可读性：玩家一眼看懂发生了什么（不靠猜）。')

h(doc, '5.3 L4 包验收清单模板', 2)
para(doc, '【包：制作 27 选配方→校验→扣除】', bold=True)
bullet(doc, '□ 材料够 → 扣对数量')
bullet(doc, '□ 材料不够 → 拒绝且不扣')
bullet(doc, '□ 重复点 → 忽略')
bullet(doc, '□ 背包满 → 产物掉地上')
bullet(doc, '□ 制作中死亡 → 按约定（中断/完成）')
para(doc, '个人项目：L4 包里的验收标准直接当测试清单勾选，不另写 QA 文档。')

h(doc, '5.4 闭环开发流总览（六环节）', 2)
table(doc,
      ['环节', '文档/规范', '现状'],
      [['① 策划', 'L0–L4 策划案', '✅ 本文件'],
       ['② 内容定义', '内容清单表 + 数值配置规范', '✅ 本文件（表随开发更新）'],
       ['③ 资源', '美术/动画/音频规范 + 触发点清单', '✅ 本文件（素材待补）'],
       ['④ 开发', '系统设计文档 + 7 步流程 + 目录规范', '✅ 本文件（逐包执行）'],
       ['⑤ 验收', '逻辑 6 条 DoD + 表现验收 + 包验收清单', '✅ 本文件'],
       ['⑥ 发布', 'Git 规范 + 打包流程', '⏳ 收尾阶段再定']],
      widths=[2.6, 8.4, 5.2])

doc.save(OUT)
print('saved:', OUT)
