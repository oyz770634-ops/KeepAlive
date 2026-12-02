using Unity.VisualScripting;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

public class Main : MonoBehaviour
{
    private void Start()
    {
        Logger.Error("Main", $"Application.persistentDataPath: {Application.persistentDataPath}");
    }
}
