using KeepAlive.Core;
using ResourcesWork;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KeepAlive.Framework.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        /// <summary>
        /// 合并 _uiCache + _uiHandles + 可见状态
        /// </summary>
        private class UIData
        {
            public UIBase UI;
            public IResourceHandle Handle;
            public bool IsVisible;
        }

        /// <summary>
        /// 隐藏 UI 的最大保留数量，超过则 LRU 淘汰最旧的
        /// </summary>
        private const int MaxHiddenUICount = 5;
        /// <summary>
        /// 已加载 UI 的唯一真相（注册表）
        /// </summary>
        private readonly Dictionary<string, UIData> _uidata = new();
        /// <summary>
        /// 并发去重，key 是 uiKey，value 是本次加载的 TCS。同一个 key 同时只允许一个真正加载，后来的调用者 await 这个 TCS，等第一个加载完再走缓存路径拿结果。
        /// </summary>
        private readonly Dictionary<string, TaskCompletionSource<UIBase>> _loadingTasks = new();
        /// <summary>
        /// 加载中被要求关闭的意图
        /// </summary>
        private readonly HashSet<string> _pendingClose = new();
        /// <summary>
        /// 返回栈
        /// </summary>
        private readonly Stack<string> _uiStack = new();
        /// <summary>
        /// 四个 Canvas 根
        /// </summary>
        private readonly Dictionary<UILayer, Transform> _layerRoots = new();
        /// <summary>
        /// LRU 队列
        /// </summary>
        private readonly Queue<string> _hiddenOrder = new();          

        // ── 初始化 ─────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureEventSystem();
            InitLayerRoots();
        }

        private void EnsureEventSystem()
        {
            // EventSystem.current 会自动处理激活状态的对象
            // 如果 current 为空，再兜底全场景找一次激活的 EventSystem
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
            {
                // 若项目用新 Input System，请换用 InputSystemUIInputModule
                //new GameObject("[EventSystem]", typeof(EventSystem), typeof(StandaloneInputModule));
                // 1. 实例化出来
                var esGo = new GameObject("[EventSystem]", typeof(EventSystem), typeof(InputSystemUIInputModule));
                // 2. 核心修复：设置它为 UIManager 的子节点
                esGo.transform.SetParent(this.transform);
                KeepAlive.Core.Logger.Info("UIManager", "自动创建 EventSystem（项目中没有找到）");
            }
        }
        

        private void InitLayerRoots()
        {
            foreach (UILayer layer in Enum.GetValues(typeof(UILayer)))
            {
                var go = new GameObject($"Canvas_{layer}",
                    typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                go.transform.SetParent(transform);

                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = (int)layer * 100;

                // 新增：配置 CanvasScaler
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080); // 你的设计基准分辨率
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                // Match 为 0 表示以宽度为准，1 表示以高度为准。横屏游戏通常设为 0.5 或 1
                scaler.matchWidthOrHeight = 0.5f;

                _layerRoots[layer] = go.transform;
            }
        }

        /// <summary>
        /// 打开
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="uiKey"></param>
        /// <param name="layer"></param>
        /// <returns></returns>

        public async Task<UIBase> OpenUIAsync<T>(string uiKey, UILayer layer = UILayer.Normal)
            where T : UIBase
        {
            // 1. 缓存命中
            if (_uidata.TryGetValue(uiKey, out var existing))
            {
                if (existing.UI is not T)   // 校验
                {
                    KeepAlive.Core.Logger.Error("UIManager", $"类型不匹配: {uiKey} 已缓存为 {existing.UI?.GetType().Name}，请求 {typeof(T).Name}");
                    return null;
                }
                // 用户又点了打开，撤销之前的关闭意图
                _pendingClose.Remove(uiKey);
                ShowUI(existing);
                return existing.UI;
            }

            // 2. 并发拦截
            if (_loadingTasks.TryGetValue(uiKey, out var pending))
            {
                try
                {
                    await pending.Task;
                }
                catch (Exception e)
                {
                    KeepAlive.Core.Logger.Error("UIManager", $"等待加载失败 {uiKey}: {e.Message}");
                    return null;
                }

                // 唤醒后重走缓存逻辑（此时缓存已就绪）
                if (_uidata.TryGetValue(uiKey, out var loaded))
                {
                    ShowUI(loaded);
                    return loaded.UI;
                }
                return null;  // 加载成功但未进缓存（如 pendingClose 触发）
            }
            _pendingClose.Remove(uiKey);   // 只在这里清
            // 3. 全新加载
            var tcs = new TaskCompletionSource<UIBase>();
            _loadingTasks[uiKey] = tcs;

            try
            {
                var resHandle = await ResourceManager.LoadAssetAsync<GameObject>(uiKey);
                if (resHandle == null || resHandle.Asset == null)
                {
                    resHandle?.Dispose();  // 补 Dispose
                    var err = $"加载界面预制体失败: {uiKey}";
                    KeepAlive.Core.Logger.Error("UIManager", err);
                    tcs.SetException(new Exception(err));
                    return null;
                }

                // 加载中被关闭 → 销毁并释放
                if (_pendingClose.Remove(uiKey))
                {
                    resHandle.Dispose();
                    var cancelErr = $"加载完成时已被取消: {uiKey}";
                    KeepAlive.Core.Logger.Info("UIManager", cancelErr);
                    tcs.SetException(new Exception(cancelErr));
                    return null;
                }

                var go = Instantiate(resHandle.Asset, _layerRoots[layer]);
                var ui = go.GetComponent<T>();

                if (ui == null)
                {
                    var typeErr = $"预制体上缺少脚本 {typeof(T).Name}: {uiKey}";
                    KeepAlive.Core.Logger.Error("UIManager", typeErr);
                    Destroy(go);
                    resHandle.Dispose();
                    tcs.SetException(new Exception(typeErr));
                    return null;
                }

                ui.Init(uiKey, layer);
                ui.OnInit();

                var data = new UIData { UI = ui, Handle = resHandle, IsVisible = true };
                _uidata[uiKey] = data;

                ui.OnShow();
                PushToStack(uiKey);

                tcs.SetResult(ui);
                KeepAlive.Core.Logger.Info("UIManager", $"打开界面成功: {uiKey}");
                return ui;
            }
            catch (Exception e)
            {
                KeepAlive.Core.Logger.Exception("UIManager", e, $"打开界面异常 {uiKey}");
                tcs.TrySetException(e);
                return null;
            }
            finally
            {
                _loadingTasks.Remove(uiKey);
            }
        }

        /// <summary>
        /// 关闭
        /// </summary>
        /// <param name="uiKey"></param>
        /// <param name="destroy"></param>

        public void CloseUI(string uiKey, bool destroy = false)
        {
            // 1. 已加载 → 正常关闭
            if (_uidata.TryGetValue(uiKey, out var data))
            {
                if (!data.IsVisible) return;   // 已隐藏，不重复关闭
                data.UI?.OnHide();
                data.IsVisible = false;
                RemoveFromStack(uiKey);

                if (destroy)
                {
                    DestroyUIData(data);
                    _uidata.Remove(uiKey);
                }
                else
                {
                    _hiddenOrder.Enqueue(uiKey);
                    TrimHiddenUI();   // 超阈值淘汰最旧的隐藏 UI
                }
                return;
            }

            // 2. 加载中 → 标记延迟关闭
            if (_loadingTasks.ContainsKey(uiKey))
            {
                _pendingClose.Add(uiKey);
                KeepAlive.Core.Logger.Info("UIManager", $"加载中，标记为延迟关闭: {uiKey}");
            }
        }

        /// <summary>
        /// 关闭所有 UI（切场景、断线、回登录等）。
        /// SceneLoader.LoadSceneAsync 切场景时必须调用此方法。
        /// </summary>
        public void CloseAll(bool destroy = true)
        {
            // 加载中的也标记为 pendingClose
            foreach (var key in _loadingTasks.Keys)
                _pendingClose.Add(key);

            foreach (var data in _uidata.Values)
            {
                if (data.UI != null)
                {
                    data.UI.OnHide();
                    data.IsVisible = false;
                    if (destroy)
                    {
                        data.UI.OnDestroyUI();
                        Destroy(data.UI.gameObject);
                    }
                }
                if (destroy)
                {
                    data.Handle?.Dispose();
                    data.Handle = null;
                }
            }

            if (destroy)
            {
                _uidata.Clear();
                _hiddenOrder.Clear();
                _uiStack.Clear();
            }
            KeepAlive.Core.Logger.Info("UIManager", $"CloseAll (destroy={destroy})");
        }

        /// <summary>
        /// 返回
        /// </summary>

        public void Back()
        {
            if (_uiStack.Count == 0) return;

            string topKey = _uiStack.Pop();
            CloseUI(topKey, destroy: false);

            if (_uiStack.Count > 0)
            {
                string newTop = _uiStack.Peek();
                if (_uidata.TryGetValue(newTop, out var data) && data.UI != null)
                {
                    // 补齐 SetActive(true)
                    data.UI.gameObject.SetActive(true);
                    data.UI.OnShow();
                    data.IsVisible = true;
                }
            }
        }

        /// <summary>
        /// 提供给设置界面的方法
        /// </summary>
        /// <param name="scaleFactor"></param>
        public void SetUIScale(float scaleFactor)
        {
            // scaleFactor 通常传 0.8f (小), 1.0f (中), 1.2f (大)
            foreach (var canvasRoot in _layerRoots.Values)
            {
                if (canvasRoot.TryGetComponent<CanvasScaler>(out var scaler))
                {
                    // 如果是 ScaleWithScreenSize 模式，Unity 官方建议用 scaleFactor 来微调全局缩放
                    scaler.scaleFactor = scaleFactor;
                }
            }
            KeepAlive.Core.Logger.Info("UIManager", $"UI 缩放已调整为: {scaleFactor}");
        }

        // ── 内部辅助 ───────────────────────────────────────────
        /// <summary>
        /// 显示UI
        /// </summary>
        /// <param name="data"></param>
        private void ShowUI(UIData data)
        {
            if (data.UI == null) return;
            data.UI.gameObject.SetActive(true);
            data.UI.OnShow();
            data.IsVisible = true;
            PushToStack(data.UI.UIKey);
            KeepAlive.Core.Logger.Info("UIManager", $"显示界面: {data.UI.UIKey}");
        }
        /// <summary>
        /// 移除UI
        /// </summary>
        /// <param name="data"></param>
        private void DestroyUIData(UIData data)
        {
            if (data.UI != null)
            {
                data.UI.OnDestroyUI();
                Destroy(data.UI.gameObject);
            }
            data.Handle?.Dispose();
            data.Handle = null;
        }
        /// <summary>
        /// LRU淘汰
        /// </summary>
        private void TrimHiddenUI()
        {
            while (_hiddenOrder.Count > MaxHiddenUICount)
            {
                string evictKey = _hiddenOrder.Dequeue();
                if (_uidata.TryGetValue(evictKey, out var data) && !data.IsVisible && data.UI != null)
                {
                    DestroyUIData(data);
                    _uidata.Remove(evictKey);
                    KeepAlive.Core.Logger.Info("UIManager", $"LRU 淘汰隐藏界面: {evictKey}");
                }
            }
        }
        /// <summary>
        /// UI压栈
        /// </summary>
        /// <param name="uiKey"></param>
        private void PushToStack(string uiKey)
        {
            // 栈顶就是目标 → 不动
            if (_uiStack.Count > 0 && _uiStack.Peek() == uiKey) return;

            // 栈里已有但不在栈顶 → 移除旧位置，push 到栈顶
            if (_uiStack.Contains(uiKey)) RemoveFromStack(uiKey);
            _uiStack.Push(uiKey);
        }
        /// <summary>
        /// UI出栈
        /// </summary>
        /// <param name="uiKey"></param>
        private void RemoveFromStack(string uiKey)
        {
            if (!_uiStack.Contains(uiKey)) return;

            var temp = new List<string>();
            while (_uiStack.Count > 0)
            {
                var k = _uiStack.Pop();
                if (k != uiKey) temp.Add(k);
            }
            for (int i = temp.Count - 1; i >= 0; i--)
                _uiStack.Push(temp[i]);
        }
    }
}