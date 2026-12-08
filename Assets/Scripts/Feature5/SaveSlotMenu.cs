using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveSlotMenu : MonoBehaviour
{
    [SerializeField] private GameObject slotPanel;
    [SerializeField] private SceneNavigation navigation;

    [Header("Slot Card Text")]
    [SerializeField] private TMP_Text slotOneText;
    [SerializeField] private TMP_Text slotTwoText;
    [SerializeField] private TMP_Text slotThreeText;

    private bool loading;

    [Header("Delete Save")]
    [SerializeField] private Button deleteSaveButton;
    [SerializeField] private TMP_Text saveTitle;
    [SerializeField] private GameObject deleteConfirmPanel;
    [SerializeField] private TMP_Text deleteConfirmText;

    private bool choosingSlotToDelete;
    private int pendingDeleteSlot;

    public void Open()
    {
        loading = false;
        Refresh();
        ExitDeleteMode();

        if (slotPanel != null)
        {
            slotPanel.SetActive(true);
            slotPanel.transform.SetAsLastSibling();
        }
    }

    public void Close()
    {
        if (loading || pendingDeleteSlot != 0)
            return;

        if (choosingSlotToDelete)
        {
            ExitDeleteMode();
            return;
        }

        if (slotPanel != null)
            slotPanel.SetActive(false);
    }

    public void Refresh()
    {
        RefreshSlot(1, slotOneText);
        RefreshSlot(2, slotTwoText);
        RefreshSlot(3, slotThreeText);
    }

    private void RefreshSlot(int slot, TMP_Text label)
    {
        if (label == null)
            return;

        PlayerProgress.SlotSummary summary =
            PlayerProgress.GetSlotSummary(slot);

        label.richText = true;
        label.alignment = TextAlignmentOptions.Top;
        label.raycastTarget = false;

        string details = summary.exists
            ? $"Night {summary.night}\n" +
              $"Delivered: {summary.successfulOrders}\n" +
              $"Failed: {summary.failedOrders}\n" +
              $"Glimmer: {summary.wallet}"
            : "Empty\n—\n—\n—";

        string action = summary.exists ? "Continue" : "New Game";

        label.text =
            $"<b>Slot {slot}</b>\n\n" +
            $"{details}\n\n" +
            $"<b>{action}</b>";
    }

    public void ChooseSlot(int slot)
    {
        if (loading || pendingDeleteSlot != 0)
            return;

        if (choosingSlotToDelete)
        {
            if (!PlayerProgress.GetSlotSummary(slot).exists)
                return;

            pendingDeleteSlot = slot;
            deleteConfirmText.text = $"Are you sure you want to delete Save Slot {slot}?";
            deleteConfirmPanel.transform.SetAsLastSibling();
            deleteConfirmPanel.SetActive(true);
            return;
        }

        if (navigation == null || !SaveSlots.SelectSlot(slot))
            return;

        loading = true;
        navigation.BeginShift();
        loading = false;
    }

    public void BeginDeleteMode()
    {
        if (loading || choosingSlotToDelete ||
            deleteConfirmPanel == null || deleteConfirmText == null ||
            !HasAnySave())
        {
            return;
        }

        choosingSlotToDelete = true;

        if (saveTitle != null)
            saveTitle.text = "Select a Save to Delete";

        if (deleteSaveButton != null)
            deleteSaveButton.interactable = false;
    }

    public void CancelDeleteConfirmation()
    {
        pendingDeleteSlot = 0;

        if (deleteConfirmPanel != null)
            deleteConfirmPanel.SetActive(false);
    }

    public void ConfirmDelete()
    {
        if (pendingDeleteSlot == 0)
            return;

        if (!PlayerProgress.DeleteSlot(pendingDeleteSlot))
            Debug.LogWarning($"Could not delete Save Slot {pendingDeleteSlot}.");

        Refresh();
        ExitDeleteMode();
    }

    private void ExitDeleteMode()
    {
        choosingSlotToDelete = false;
        CancelDeleteConfirmation();

        if (saveTitle != null)
            saveTitle.text = "Choose a Save";

        if (deleteSaveButton != null)
            deleteSaveButton.interactable = HasAnySave();
    }

    private bool HasAnySave()
    {
        for (int slot = 1; slot <= SaveSlots.SlotCount; slot++)
        {
            if (PlayerProgress.GetSlotSummary(slot).exists)
                return true;
        }

        return false;
    }

    [ContextMenu("Clear All Test Saves")]
    private void ClearAllTestSaves()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Stop Play Mode before clearing test saves.");
            return;
        }

        PlayerProgress.ResetAllTestProgress();
        Refresh();
    }
}
