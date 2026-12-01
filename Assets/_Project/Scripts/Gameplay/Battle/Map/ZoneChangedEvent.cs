using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Map;

namespace KeepAlive.Gameplay.Battle.Event
{
    /// <summary>
    /// 玩家进入/离开区域。OldZone/NewZone 为 null 表示"无区域"。
    /// 上游：ZoneSystem；下游：刷怪、HUD、环境音
    /// </summary>
    public struct ZoneChangedEvent : IEvent
    {
        public ZoneSO OldZone;
        public ZoneSO NewZone;
    }
}