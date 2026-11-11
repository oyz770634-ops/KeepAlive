using ProtoBuf;
using System;

namespace KeepAlive.Gameplay.Data
{
    [Serializable]
    public class SaveSlotMetaData
    {
         public int SlotIndex;           // 槽位号 (0-3)
         public bool HasData;            // 是否有存档
         public string CharacterName;    // 角色名
         public int CharacterId;         // 角色ID（用于显示头像）
         public int SurvivalDays;        // 生存天数
         public string LastSaveTime;     // 最后保存时间
    }
}