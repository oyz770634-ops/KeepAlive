using KeepAlive.Gameplay.Battle.Data;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.System
{
    /// <summary>
    /// 生存数值系统：饥饿衰减与归零扣血的规则（纯逻辑，无 Unity 生命周期依赖）。
    /// 抽取自 PlayerStatus，未来可搬到服务器执行权威规则。
    /// </summary>
    public class SurvivalSystem
    {
        private readonly PlayerRuntimeData _data;   // 玩家运行时数据（生存数值的唯一真相）
        private readonly PlayerConfigSO _config;    // 生存参数配置（衰减速率与伤害）

        private float _tickTimer;   // 节拍计时：累计 deltaTime，满 1 秒执行一次

        /// <summary>装备保暖减免比例（0~1）。写入：PlayerStatus.Update；读取：ApplyDecays</summary>
        public float TemperatureResistance { get; set; }


        public SurvivalSystem(PlayerRuntimeData data, PlayerConfigSO config)
        {
            _data = data;
            _config = config;
        }

        /// <summary>
        /// 每帧驱动，内部按 1 秒节拍执行。
        /// 上游：PlayerStatus.Update
        /// 下游：PlayerRuntimeData.ConsumeHunger / TakeDamage
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (_data == null || _data.IsDead) return;

            _tickTimer += deltaTime;
            if (_tickTimer < 1f) return;
            _tickTimer -= 1f;           
            ApplyDecays();       // 三项衰减
            ApplyZeroEffects();  // 归零扣血
            ApplyBleeding();     // 出血扣血
        }      

        /// <summary>衰减饥饿/口渴/温度（温度受保暖减免）。上游：Tick；下游：PlayerRuntimeData.ConsumeHunger/ConsumeThirst/ModifyTemperature</summary>
        private void ApplyDecays()
        {
            if (_config.HungerDecayRate > 0f)
                _data.ConsumeHunger(_config.HungerDecayRate);

            if (_config.ThirstDecayRate > 0f)
                _data.ConsumeThirst(_config.ThirstDecayRate);

            if (_config.TemperatureDecayRate > 0f)
            {
                float resist = Mathf.Clamp01(TemperatureResistance);
                _data.ModifyTemperature(-_config.TemperatureDecayRate * (1f - resist));
            }
        }

        /// <summary>饥饿/口渴/温度任一归零，按对应速率扣血。上游：Tick；下游：PlayerRuntimeData.TakeDamage</summary>
        private void ApplyZeroEffects()
        {
            if (_data.CurrentHunger <= 0f && _config.StarvationDamageRate > 0f)
                _data.TakeDamage(_config.StarvationDamageRate);

            if (_data.CurrentThirst <= 0f && _config.ThirstDamageRate > 0f)
                _data.TakeDamage(_config.ThirstDamageRate);

            if (_data.Temperature <= 0f && _config.HypothermiaDamageRate > 0f)
                _data.TakeDamage(_config.HypothermiaDamageRate);
        }

        /// <summary>出血状态持续扣血。上游：Tick；下游：PlayerRuntimeData.TakeDamage</summary>
        private void ApplyBleeding()
        {
            if (!_data.IsBleeding) return;
            if (_config.BleedDamageRate > 0f)
                _data.TakeDamage(_config.BleedDamageRate);
        }
    }
}