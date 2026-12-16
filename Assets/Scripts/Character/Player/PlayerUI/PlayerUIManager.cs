using UnityEngine;

public class PlayerUIManager : MonoBehaviour
{
    public static PlayerUIManager Instance;

    [HideInInspector] public PlayerUIHudManager playerUIHudManager;
    [HideInInspector] public PlayerUiPopUpManager playerUiPopUpManager;
 
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        playerUIHudManager = GetComponentInChildren<PlayerUIHudManager>();
        playerUiPopUpManager = GetComponentInChildren<PlayerUiPopUpManager>();
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
    }
}
