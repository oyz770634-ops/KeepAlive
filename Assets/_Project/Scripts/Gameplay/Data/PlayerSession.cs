namespace KeepAlive.Gameplay.Data
{
    public static class PlayerSession
    {
        public static int PlayerId = -1;
        public static string CharacterName = "Survivor";
        public static int CharacterId = 1;

        public static int SlotIndex = -1;          // 当前玩的槽位（-1 = 无档/已死）
        public static SaveData CurrentSave;        // 读档时加载的数据（null = 新档）
    }

    public class PlayerInfo
    {
        public int PlayerId;
        public string CharacterName;
        public int CharacterId;
        public bool IsHost;
        public int SlotIndex;
    }
}