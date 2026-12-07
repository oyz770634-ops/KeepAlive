using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Controllers;
using UnityEngine;
using UnityEngine.UI;

public class DeathChoiceUI : UIBase
{
    [SerializeField] private Button _spectateButton;
    [SerializeField] private Button _quitButton;

    public override void OnInit()
    {
        _spectateButton.onClick.AddListener(() =>
        {
            UIManager.Instance.CloseUI("UI_DeathChoicePanel");
            NetworkController.Instance?.EnterSpectator();
        });

        _quitButton.onClick.AddListener(() =>
        {
            UIManager.Instance.CloseUI("UI_DeathChoicePanel");
            NetworkController.Instance?.QuitToMenu();
        });
    }
    public override void OnShow() => gameObject.SetActive(true);
    public override void OnHide() => gameObject.SetActive(false);
    public override void OnDestroyUI() { }


}