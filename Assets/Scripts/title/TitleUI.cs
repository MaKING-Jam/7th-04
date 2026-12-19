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
        if (Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogWarning($"[TitleUI] '{nextSceneName}' 씬이 아직 없거나 Build Settings에 없습니다. (시작 버튼 동작 확인 완료)");
        }
    }
}