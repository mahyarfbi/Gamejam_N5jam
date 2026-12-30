using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public GameObject gamePanel;
    public GameObject pitzaNotCookedPanel;
    public GameObject unpackingPanel;

    void Awake()
    {
     PlayerPicks player = FindAnyObjectByType<PlayerPicks>();
        if(player != null)
        {

            player.pitzaNotCookedPanel = pitzaNotCookedPanel;
            player.unpackingPanel = unpackingPanel;
            player.gamePanel = gamePanel;
        }
      
    }
    private void Start()
    {
        PlayerPicks player = FindAnyObjectByType<PlayerPicks>();
        if (player != null)
        {

            player.pitzaNotCookedPanel = pitzaNotCookedPanel;
            player.unpackingPanel = unpackingPanel;
            player.gamePanel = gamePanel;
        }
    }

}