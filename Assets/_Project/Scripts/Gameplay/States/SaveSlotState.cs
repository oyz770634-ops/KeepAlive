using KeepAlive.Core;
using KeepAlive.Framework;
using KeepAlive.Framework.FSM;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.UI;
using System.Threading;
using System.Threading.Tasks;

namespace KeepAlive.Gameplay.States
{
    public class SaveSlotState : IState
    {
      
       
        private int _targetSlotIndex = -1;
        /// <summary>
        /// 在进入单人状态时拉取一次存储数据并赋值
        /// </summary>
        /// <param name="ct"></param>
        /// <returns></returns>
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            Logger.Info("SaveSlotState", "进入单人存档选择界面");

            // 1. 先订阅事件
            EventBus.Subscribe<RequestNewSaveEvent>(OnRequestNew);
            EventBus.Subscribe<RequestLoadSaveEvent>(OnRequestLoad);
            EventBus.Subscribe<BackToMainMenuEvent>(OnBack);

            // 2. 打开 UI (Key 必须是你在 Addressable 里配的那个)
            var ui = await UIManager.Instance.OpenUIAsync<SaveSlotUI>("UI_SaveSlotPanel");

            if (ui is SaveSlotUI panel)
            {
                // 3. 读取 4 个槽位的数据并刷新 UI
                SaveSlotMetaData[] metas = new SaveSlotMetaData[4];
                for (int i = 0; i < 4; i++)
                {
                    metas[i] = SaveManager.LoadMetaData(i);
                }
                panel.RefreshSlots(metas);
            }
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("SaveSlotState", "退出单人存档选择界面");

            // 取消订阅
            EventBus.Unsubscribe<RequestNewSaveEvent>(OnRequestNew);
            EventBus.Unsubscribe<RequestLoadSaveEvent>(OnRequestLoad);
            EventBus.Unsubscribe<BackToMainMenuEvent>(OnBack);

            UIManager.Instance.CloseUI("UI_SaveSlotPanel", destroy: true);
            await Task.CompletedTask;
        }

        private void OnBack(BackToMainMenuEvent evt)
        {
            _ = GameFlowManager.Instance.ChangeStateAsync(new MainMenuState());
        }

        private void OnRequestNew(RequestNewSaveEvent evt)
        {
            _targetSlotIndex = evt.SlotIndex;
            Logger.Info("SaveSlotState", $"选择了空槽位 {_targetSlotIndex}，前往选人（后续需要实现弹窗说明）");

            // 新游戏：清空读档数据，否则 Loadout 会误判跳过开局发放
            PlayerSession.CurrentSave = null;
            PlayerSession.SlotIndex = evt.SlotIndex;

            // 切换到选人状态，传入单机模式和槽位
            _ = GameFlowManager.Instance.ChangeStateAsync(
                new CharacterSelectState(GameMode.SinglePlayer, _targetSlotIndex)
            );
        }
        /// <summary>
        /// 点击有数据的存档时正式加载数据并进入游戏
        /// </summary>
        /// <param name="evt"></param>
        private async void OnRequestLoad(RequestLoadSaveEvent evt)
        {
            var meta = SaveManager.LoadMetaData(evt.SlotIndex);
            if (meta == null || !meta.HasData) return;

            PlayerSession.CharacterName = meta.CharacterName;
            PlayerSession.CharacterId = meta.CharacterId;
            PlayerSession.SlotIndex = evt.SlotIndex;

            // 读完整存档（没有大档时为 null → 按新档进战斗）
            PlayerSession.CurrentSave = await SaveManager.LoadAsync<SaveData>(evt.SlotIndex);

            Logger.Info("SaveSlotState", $"读取槽位 {evt.SlotIndex}（{(PlayerSession.CurrentSave != null ? "有档" : "新档")}）");

            _ = GameFlowManager.Instance.ChangeStateAsync(new BattleState());
        }
    }
}