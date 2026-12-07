using KeepAlive.Gameplay.Battle.Core.Input;
using KeepAlive.Gameplay.NetGame.Client;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 玩家输入分发器：创建 IInputProvider 并注入给各组件，对外只提供输入闸门。
    /// 不负责任何 UI 流程。
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        private IInputProvider _inputProvider;
        private IInputProvider _localProvider;
        private IInputProvider _nullProvider;

        private void Awake()
        {
            _localProvider = new LocalInputProvider();
            _nullProvider = new NullInputProvider();
            _inputProvider = _localProvider;

            Dispatch(_inputProvider);
        }

        public void SetProvider(IInputProvider newProvider)
        {
            _inputProvider = newProvider;
            Dispatch(_inputProvider);
        }

        public void SetBlocked(bool blocked)
        {
            SetProvider(blocked ? _nullProvider : _localProvider);
        }

        private void Dispatch(IInputProvider provider)
        {
            GetComponent<PlayerController>()?.SetupInput(provider);
            GetComponent<PlayerCombat>()?.SetupInput(provider);
            GetComponent<PlayerInteraction>()?.SetupInput(provider);
            GetComponent<LocalPlayerNet>()?.SetupInput(provider);
        }
    }
}