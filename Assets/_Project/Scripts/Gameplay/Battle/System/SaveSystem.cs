using KeepAlive.Gameplay.Data;
using UnityEngine;

namespace KeepAlive.Gameplay.Save
{
    /// <summary>存档收集/分发：遍历场景内 ISaveable。上游：BattleState；下游：各系统 Capture/Restore</summary>
    public static class SaveSystem
    {
        public static void CaptureInto(SaveData data)
        {
            if (data == null) return;

            var saveables = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var mb in saveables)
                if (mb is ISaveable s)
                    s.Capture(data);
        }

        public static void Apply(SaveData data)
        {
            if (data == null) return;

            var saveables = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var mb in saveables)
                if (mb is ISaveable s)
                    s.Restore(data);
        }
    }
}