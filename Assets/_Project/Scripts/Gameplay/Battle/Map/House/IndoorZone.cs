using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace KeepAlive.Gameplay.Battle.World
{
    /// <summary>
    /// 室内区域：玩家进入时房子外观渐变半透明 + 相机拉近，离开恢复。
    /// 挂在室内触发区（BoxCollider2D Is Trigger）上，如 House_01/Floor。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class IndoorZone : MonoBehaviour
    {
        [Header("房子外观")]
        [SerializeField] private Renderer _buildingRenderer;   // 房子外部渲染器（tilset_62 的 SpriteRenderer）
        [SerializeField] private float _indoorAlpha = 0.35f;   // 室内时的透明度
        [SerializeField] private float _fadeTime = 0.2f;       // 淡入淡出时间

        [Header("相机")]
        [SerializeField] private CameraFollowSystem _cameraFollow;   // 可空，自动找 Camera.main
        [SerializeField] private bool _zoomCamera = true;

        private float _baseAlpha = 1f;
        private int _playerInside;
        private Coroutine _fadeRoutine;

        private void Awake()
        {
            if (_buildingRenderer == null)
                _buildingRenderer = GetComponentInParent<Renderer>();

            if (_buildingRenderer != null)
                _baseAlpha = GetAlpha(_buildingRenderer);

            if (_cameraFollow == null && Camera.main != null)
                _cameraFollow = Camera.main.GetComponent<CameraFollowSystem>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;

            _playerInside++;
            if (_playerInside != 1) return;

            SetAlphaTarget(_indoorAlpha);
            if (_zoomCamera && _cameraFollow != null) _cameraFollow.SetIndoor(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;

            _playerInside = Mathf.Max(0, _playerInside - 1);
            if (_playerInside != 0) return;

            SetAlphaTarget(_baseAlpha);
            if (_zoomCamera && _cameraFollow != null) _cameraFollow.SetIndoor(false);
        }

        private static bool IsPlayer(Collider2D other)
        {
            return other.GetComponent<KeepAlive.Gameplay.Battle.Entities.Player.PlayerStatus>() != null;
        }

        /// <summary>切换房子透明度目标。上游：OnTriggerEnter/Exit；下游：FadeAlpha</summary>
        private void SetAlphaTarget(float target)
        {
            if (_buildingRenderer == null) return;

            if (!isActiveAndEnabled)
            {
                SetAlpha(_buildingRenderer, target);
                return;
            }

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeAlpha(target));
        }

        private IEnumerator FadeAlpha(float target)
        {
            float start = GetAlpha(_buildingRenderer);
            float elapsed = 0f;

            while (elapsed < _fadeTime)
            {
                elapsed += Time.deltaTime;
                SetAlpha(_buildingRenderer, Mathf.Lerp(start, target, elapsed / _fadeTime));
                yield return null;
            }
            SetAlpha(_buildingRenderer, target);
        }

        private static float GetAlpha(Renderer r)
        {
            if (r is SpriteRenderer sr) return sr.color.a;

            // TilemapRenderer 的颜色在 Tilemap 组件上
            var tm = r.GetComponent<Tilemap>();
            if (tm != null) return tm.color.a;

            return 1f;
        }

        private static void SetAlpha(Renderer r, float a)
        {
            if (r is SpriteRenderer sr)
            {
                var c = sr.color;
                c.a = a;
                sr.color = c;
                return;
            }

            var tm = r.GetComponent<Tilemap>();
            if (tm != null)
            {
                var c = tm.color;
                c.a = a;
                tm.color = c;
            }
        }
    }
}