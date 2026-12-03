using TMPro;
using UnityEngine;

public class EndlessModeMenu : MonoBehaviour
{
    [SerializeField] private GameObject instructionsPanel;
    [SerializeField] private SceneNavigation navigation;
    [SerializeField] private TMP_Text bestScoreText;

    private bool loading;

    private void Awake()
    {
        if (instructionsPanel != null)
            instructionsPanel.SetActive(false);
    }

    public void Open()
    {
        if (PauseMenu.IsPaused || loading)
            return;

        if (instructionsPanel == null)
        {
            Debug.LogError("Assign the endless instructions panel.", this);
            return;
        }

        if (bestScoreText != null)
            bestScoreText.text = $"Best score: {EndlessRun.BestScore}";

        instructionsPanel.SetActive(true);
        instructionsPanel.transform.SetAsLastSibling();

        GameSFX.Instance?.Click();
    }

    public void Close()
    {
        if (loading)
            return;

        if (instructionsPanel != null)
            instructionsPanel.SetActive(false);

        GameSFX.Instance?.Click();
    }

    public void StartRun()
    {
        if (PauseMenu.IsPaused || loading)
            return;

        if (navigation == null)
        {
            Debug.LogError("Assign SceneNavigation.", this);
            return;
        }

        loading = true;
        navigation.BeginEndless();

        // Keep the panel usable if starting the run fails.
        loading = false;
    }
}