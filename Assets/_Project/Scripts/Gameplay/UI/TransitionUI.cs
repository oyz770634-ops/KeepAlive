using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KeepAlive.Core;
using KeepAlive.Framework.Scene;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Framework.UI
{
    /// <summary>
    /// 常驻过场 UI，不归 UIManager 管理，由 [TransitionCanvas] 挂载
    /// </summary>
    public class TransitionUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Slider _progressSlider;
        [SerializeField] private TextMeshProUGUI _txtStatus;

        private const float FadeDuration = 0.5f;
        private const float MinShowTime = 1.0f; // 新增：黑屏至少展示 1 秒，防止闪屏
        private Coroutine _fadeCoroutine;
        private float _startTime;
        private void Awake()
        {
            // 游戏刚启动时，确保它是隐藏且不挡射线的
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            
            // 监听 SceneLoader 的事件
            EventBus.Subscribe<SceneLoadStartEvent>(OnSceneLoadStart);
            EventBus.Subscribe<SceneLoadProgressEvent>(OnSceneLoadProgress);
            EventBus.Subscribe<SceneLoadCompleteEvent>(OnSceneLoadComplete);
            EventBus.Subscribe<SceneLoadFailedEvent>(OnSceneLoadFailed);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SceneLoadStartEvent>(OnSceneLoadStart);
            EventBus.Unsubscribe<SceneLoadProgressEvent>(OnSceneLoadProgress);
            EventBus.Unsubscribe<SceneLoadCompleteEvent>(OnSceneLoadComplete);
            EventBus.Unsubscribe<SceneLoadFailedEvent>(OnSceneLoadFailed);
        }

        // ── 事件回调 ──

        private void OnSceneLoadStart(SceneLoadStartEvent evt)
        {
            gameObject.SetActive(true); // 唤醒遮罩

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);

            _canvasGroup.alpha = 1f; // 瞬间变黑
            _canvasGroup.blocksRaycasts = true; // 挡住玩家点击

            if (_progressSlider != null) _progressSlider.value = 0f;
            if (_txtStatus != null) _txtStatus.text = "Loading...";

            Logger.Info("TransitionUI", "开始加载，遮罩已拉起");
        }

        private void OnSceneLoadProgress(SceneLoadProgressEvent evt)
        {
            if (_progressSlider != null)
                _progressSlider.value = evt.Progress;
        }

        private void OnSceneLoadComplete(SceneLoadCompleteEvent evt)
        {
            Logger.Info("TransitionUI", "加载完毕，准备淡出");
            if (_txtStatus != null) _txtStatus.text = "Complete";

            // 启动淡出协程
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeOutRoutine());
        }

        private void OnSceneLoadFailed(SceneLoadFailedEvent evt)
        {
            if (_txtStatus != null) _txtStatus.text = $"加载失败: {evt.ErrorMessage}";
            Logger.Error("TransitionUI", "场景加载失败，停留在此界面");
            // 这里可以加个“返回”按钮，或者延迟后强行黑屏
        }

        // ── 动画表现 ──

        private IEnumerator FadeOutRoutine()
        {
            // 核心修复 2：强制等待。如果加载只花了 0.1 秒，那就额外等 0.9 秒，凑够 1 秒展示时间
            float elapsed = Time.time - _startTime;
            if (elapsed < MinShowTime)
            {
                yield return new WaitForSeconds(MinShowTime - elapsed);
            }
            // 确保新场景渲染一帧
            yield return null;
            // 开始淡出
            float timer = 0f;
            while (timer < FadeDuration)
            {
                timer += Time.deltaTime;
                _canvasGroup.alpha = 1f - (timer / FadeDuration);
                yield return null;
            }

            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false; // 恢复玩家点击
            gameObject.SetActive(false); // 隐藏自己

            Logger.Info("TransitionUI", "淡出完毕，隐藏遮罩");
        }
    }
}
