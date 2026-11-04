using UnityEngine;

public class MainMenuButtons : MonoBehaviour
{
    [SerializeField] private GameObject playerSetupScreen;

    void Awake()
    {
        if (playerSetupScreen != null)
            playerSetupScreen.SetActive(false);
    }

    public void OpenLocalLobby()
    {
        if (playerSetupScreen != null)
            playerSetupScreen.SetActive(true);
    }
    public void CloseLocalLobby()
    {
        if (playerSetupScreen != null)
            playerSetupScreen.SetActive(false);
    }
    public void OpenOnlineLobby()
    {
        //playerSetupScreen.SetActive(true);
    }
    public void CloseOnlineLobby()
    {
        //playerSetupScreen.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
