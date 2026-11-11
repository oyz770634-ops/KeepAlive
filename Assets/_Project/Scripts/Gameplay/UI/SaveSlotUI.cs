using UnityEngine;
using UnityEngine.UI;
using KeepAlive.Core;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Data;

namespace KeepAlive.Gameplay.UI
{
    public class SaveSlotUI : UIBase
    {
        [SerializeField] private SaveSlotItemUI[] _slotItems; // 把 4 个 Item 拖进来
        [SerializeField] private Button _btnBack;

        public override void OnInit()
        {
            _btnBack.onClick.AddListener(() => EventBus.Publish(new BackToMainMenuEvent()));
        }

        /// <summary>
        /// 由 State 调用，刷新整个面板
        /// </summary>
        /// <param name="allMetaData"></param>
        public void RefreshSlots(SaveSlotMetaData[] allMetaData)
        {
            for (int i = 0; i < _slotItems.Length; i++)
            {
                if (i < allMetaData.Length)
                {
                    _slotItems[i].SetData(allMetaData[i]);
                }
            }
        }
    }
}