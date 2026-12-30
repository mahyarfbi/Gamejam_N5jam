using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public GameObject gamePanel;
    public GameObject pitzaNotCookedPanel;
    public GameObject unpackingPanel;

    void Awake()
    {
    }
  
}