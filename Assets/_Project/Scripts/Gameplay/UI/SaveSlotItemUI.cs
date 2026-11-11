using KeepAlive.Core;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Events.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.UI
{
    public class SaveSlotItemUI : MonoBehaviour
    {
        [Header("状态组")]
        [SerializeField] private GameObject _groupEmpty;
        [SerializeField] private GameObject _groupData;

        [Header("按钮 (分别绑定)")]
        [SerializeField] private Button _btnEmptyClick; // 挂在 Group_Empty 上的按钮
        [SerializeField] private Button _btnDataClick;  // 挂在 Group_Data 上的按钮
        [SerializeField] private Button _btnDelete;     // 删除按钮

        [Header("Data Info")]
        [SerializeField] private TextMeshProUGUI _txtName;
        [SerializeField] private TextMeshProUGUI _txtDays;
        [SerializeField] private TextMeshProUGUI _txtTime;
        // [SerializeField] private Image _imgAvatar; 

        private int _slotIndex;

        private void Awake()
        {
            // 分别绑定点击事件
            if (_btnEmptyClick != null) _btnEmptyClick.onClick.AddListener(OnClickEmptySlot);
            if (_btnDataClick != null) _btnDataClick.onClick.AddListener(OnClickDataSlot);
            if (_btnDelete != null) _btnDelete.onClick.AddListener(OnClickDelete);
        }

        /// <summary>
        /// 由 SaveSlotUI 调用，注入数据并切换显示状态
        /// </summary>
        public void SetData(SaveSlotMetaData data)
        {
            _slotIndex = data.SlotIndex;
            bool hasData = data.HasData;

            // 切换空/有档状态组
            _groupEmpty.SetActive(!hasData);
            _groupData.SetActive(hasData);

            // 删除按钮只有在有数据时才显示
            if (_btnDelete != null) _btnDelete.gameObject.SetActive(hasData);

            if (hasData)
            {
                _txtName.text = data.CharacterName;
                _txtDays.text = $"Day: {data.SurvivalDays}";
                _txtTime.text = data.LastSaveTime;
                // 后续加头像映射：
                // _imgAvatar.sprite = ... 
            }
        }

        // ── 点击回调 ──

        private void OnClickEmptySlot()
        {
            Logger.Info("UI", $"点击了空槽位 {_slotIndex}");
            EventBus.Publish(new RequestNewSaveEvent { SlotIndex = _slotIndex });
        }

        private void OnClickDataSlot()
        {
            Logger.Info("UI", $"点击了已有存档的槽位 {_slotIndex}");
            EventBus.Publish(new RequestLoadSaveEvent { SlotIndex = _slotIndex });
        }

        private void OnClickDelete()
        {
            Logger.Info("UI", $"点击了删除槽位 {_slotIndex}");

            // 简单粗暴的直接删除（后续可以加二次确认弹窗）
            SaveManager.DeleteSave(_slotIndex);

            // 删除后，让 UI 重新变为空状态
            SetData(new SaveSlotMetaData { SlotIndex = _slotIndex, HasData = false });
        }
    }
}