namespace KeepAlive.Gameplay.Data
{
    public static class PlayerSession
    {
        public static int PlayerId = -1;
        public static string CharacterName = "Survivor";
        public static int CharacterId = 1;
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