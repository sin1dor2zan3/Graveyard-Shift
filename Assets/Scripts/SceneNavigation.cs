using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigation : MonoBehaviour
{
    public void BeginShift()
    {
        if (!Application.CanStreamedLevelBeLoaded("CustomerCounter"))
        {
            Debug.LogError("CustomerCounter is missing from the build.");
            return;
        }

        if (ShiftController.Instance == null)
        {
            Debug.LogError("Add ShiftManager to the MainMenu scene.");
            return;
        }

        if (!ShiftController.Instance.ResumeOrBeginShift())
            return;

        OrderSession session = OrderSession.Instance;
        string nextScene = "CustomerCounter";

        if (session != null && !session.ShipmentSent && session.PackingApproved)
        {
            nextScene = "ShippingStation";
        }
        else if (session != null && !session.ShipmentSent && session.HasActiveOrder &&
                 PlayerProgress.GetCheckpoint()?.packingDraft?.HasValidBox == true)
        {
            nextScene = "PackingRoom";
        }

        SceneManager.LoadScene(nextScene);
    }

    public void BeginEndless()
    {
        if (PauseMenu.IsPaused)
            return;

        if (!Application.CanStreamedLevelBeLoaded("CustomerCounter"))
        {
            Debug.LogError("CustomerCounter is missing from the build.");
            return;
        }

        ShiftController shift = ShiftController.Instance;

        if (shift == null)
        {
            Debug.LogError("Add ShiftManager to the MainMenu scene.");
            return;
        }

        if (!shift.BeginEndlessRun())
            return;

        GameSFX.Instance?.Click();
        SceneManager.LoadScene("CustomerCounter");
    }
    public void AcceptParcel()
    {
        OrderSession session = OrderSession.GetOrCreate();

        if (!session.HasActiveOrder)
            session.StartFirstOrder();

        SceneManager.LoadScene("PackingRoom");
    }

    public void ReturnToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            Debug.LogError("MainMenu is missing from the build.");
            return;
        }

        OrderSession.GetOrCreate().ClearOrder();
        EndlessRun.Leave();

        SceneManager.LoadScene("MainMenu");
    }
}