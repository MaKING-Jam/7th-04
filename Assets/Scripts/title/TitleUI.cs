using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleUI : MonoBehaviour
{
    public GameObject guidePopup;
    public string nextSceneName = "02_Lobby"; // Inspector에서 변경 가능

    void Start()
    {
        if (guidePopup != null) guidePopup.SetActive(false);
    }

    public void OpenGuide() => guidePopup.SetActive(true);
    public void CloseGuide() => guidePopup.SetActive(false);

    public void StartGame()
    {
        if (Application.CanStreamedLevelBeLoaded("01-2_Waiting"))
        {
            SceneManager.LoadScene("01-2_Waiting");
        }
        else
        {
            Debug.LogWarning($"01-2_Waiting '{nextSceneName}' 씬이 Build Settings에 없습니다.");
        }
    }
}