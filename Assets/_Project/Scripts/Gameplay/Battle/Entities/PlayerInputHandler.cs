using UnityEngine;
using KeepAlive.Gameplay.Battle.Core.Input;

namespace KeepAlive.Gameplay.Battle.Entities
{
    /// <summary>
    /// 玩家输入分发器：挂载在玩家预制体上，根据网络或本地，注入不同的 IInputProvider
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        private IInputProvider _inputProvider;

        private void Awake()
        {
            // 默认先给个本地的（如果是网络玩家，后续会覆盖）
            _inputProvider = new LocalInputProvider();

            // 分发给各个组件
            GetComponent<PlayerController>()?.SetupInput(_inputProvider);
            GetComponent<PlayerCombat>()?.SetupInput(_inputProvider);
            GetComponent<PlayerInteraction>()?.SetupInput(_inputProvider);
        }

        // 如果是联机，外部在生成这个玩家时，可以调用这个方法换成 NetworkInputProvider
        public void SetProvider(IInputProvider newProvider)
        {
            _inputProvider = newProvider;
            GetComponent<PlayerController>()?.SetupInput(_inputProvider);
            GetComponent<PlayerCombat>()?.SetupInput(_inputProvider);
            GetComponent<PlayerInteraction>()?.SetupInput(_inputProvider);
        }
    }
}