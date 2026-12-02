using KeepAlive.Gameplay.Data;

namespace KeepAlive.Gameplay.Save
{
    /// <summary>可存档系统：自行捕获/恢复状态。上游：SaveManager 分发；下游：各系统</summary>
    public interface ISaveable
    {
        string SaveKey { get; }

        void Capture(SaveData data);
        void Restore(SaveData data);
    }
}