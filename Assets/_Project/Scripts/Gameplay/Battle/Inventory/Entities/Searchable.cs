using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Save;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace KeepAlive.Gameplay.Battle.Entities
{
    /// <summary>
    /// 可搜索能力组件：挂在任意物体上即可被 E 搜索（箱子/柜子/车复用）。
    /// 职责：交互入口 + 掉落生成 + 已搜状态/刷新计时 + 广播事件。
    /// 动画/音效通过 OnSearched/OnRefreshed 外部监听，本类不直接处理。
    /// </summary>
    public class Searchable : MonoBehaviour, IInteractable, ISaveable
    {
        [Header("配置")]
        [SerializeField] private LootContainerConfigSO _config;   // 掉落表 + 刷新间隔
        [SerializeField] private LootItem _lootItemPrefab;        // 生成掉落物用的预制体

        [Header("内置表现（可选，留空则交外部处理）")]
        [SerializeField] private SpriteRenderer _renderer;   // 内置变暗目标
        [SerializeField] private Color _searchedColor = new Color(0.55f, 0.55f, 0.55f, 1f);   // 已搜颜色

        [Header("事件（动画/音效外部监听）")]
        public UnityEvent OnSearched;     // 搜索发生时触发
        public UnityEvent OnRefreshed;    // 刷新恢复时触发

        private bool _searched;        // 是否已搜
        private float _searchedAt;     // 上次搜索时间（刷新计时）

        // ── IInteractable ──

        /// <summary>交互提示。上游：PlayerInteraction.NotifyPromptChanged；下游：无</summary>
        public string GetPrompt()
        {
            if (_config == null) return string.Empty;
            return _searched ? "已搜刮" : "[E] 搜索";
        }

        /// <summary>E 交互入口。上游：PlayerInteraction.Update；下游：Search
        /// 交互。联机：发搜索请求（服务器生成）；单机：本地生成。</summary>
        public void Interact(PlayerStatus playerStatus, PlayerEquipment equipment)
        {
            if (_config == null || _searched) return;

            if (NetworkController.Instance != null && NetworkController.Instance.IsMultiplayer)
            {
                NetworkController.Instance.SendSearchChest(BuildChestKey());
                return;
            }

            Search();
        }
        // ── 逻辑 ──

        /// <summary>执行一次搜索：按掉落表生成物品并进入已搜状态。上游：Interact；下游：PoolManager.Spawn / LootItem.Setup / ApplySearchedVisual</summary>
        private void Search()
        {
            var drops = _config.LootTable != null
                ? _config.LootTable.GenerateLoot()
                : new List<(BaseItemConfigSO config, int amount)>();

            foreach (var drop in drops)
            {
                if (_lootItemPrefab == null || PoolManager.Instance == null) break;

                var loot = PoolManager.Instance.Spawn(_lootItemPrefab, 5);
                if (loot == null) continue;

                Vector3 offset = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.8f, 0.8f), 0f);
                loot.transform.position = transform.position + offset;
                loot.Setup(drop.config, _lootItemPrefab, drop.amount);
            }

            _searched = true;
            _searchedAt = Time.time;
            ApplySearchedVisual();
        }

        /// <summary>刷新计时：间隔到后恢复可搜。上游：Unity Update；下游：ApplyRefreshedVisual</summary>
        private void Update()
        {
            if (!_searched || _config == null) return;
            if (_config.RefreshInterval <= 0f) return;   // 0 = 只搜一次

            if (Time.time - _searchedAt >= _config.RefreshInterval)
            {
                _searched = false;
                ApplyRefreshedVisual();
            }
        }

        // ── 表现与事件 ──

        /// <summary>进入已搜状态：内置变暗 + 广播事件。上游：Search；下游：OnSearched</summary>
        private void ApplySearchedVisual()
        {
            if (_renderer != null) _renderer.color = _searchedColor;
            OnSearched?.Invoke();
        }

        /// <summary>恢复可搜：恢复颜色 + 广播事件。上游：Update；下游：OnRefreshed</summary>
        private void ApplyRefreshedVisual()
        {
            if (_renderer != null) _renderer.color = Color.white;
            OnRefreshed?.Invoke();
        }

        // ── ISaveable ──
        public string SaveKey => "Searchable";

        public void Capture(SaveData data)
        {
            data.Chests.Add(new ChestSaveData
            {
                ChestKey = BuildChestKey(),
                Searched = _searched,
            });
        }

        public void Restore(SaveData data)
        {
            if (data?.Chests == null) return;

            string key = BuildChestKey();
            foreach (var chest in data.Chests)
            {
                if (chest.ChestKey != key) continue;

                _searched = chest.Searched;
                if (_searched) ApplySearchedVisual();
                break;
            }
        }

        /// <summary>生成场景层级路径（唯一标识）。上游：Capture/Restore；下游：无</summary>
        public string BuildChestKey()
        {
            var t = transform;
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }

        /// <summary>生成掉落内容（不实例化，供服务器）。上游：GameServerLoop。</summary>
        public List<(BaseItemConfigSO config, int amount)> GenerateDrops()
        {
            return _config?.LootTable != null
                ? _config.LootTable.GenerateLoot()
                : new List<(BaseItemConfigSO, int)>();
        }

        /// <summary>设置已搜状态（网络同步）。上游：NetworkController.OnChestSearched；下游：ApplySearchedVisual</summary>
        public void SetSearched(bool searched)
        {
            _searched = searched;
            if (_searched) ApplySearchedVisual();
            else ApplyRefreshedVisual();
        }

    }
}