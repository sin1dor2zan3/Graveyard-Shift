using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class ParcelDelivery : MonoBehaviour
{
    [SerializeField] private PackingGrid packingGrid;
    [SerializeField] private OrderItemSpawner itemSpawner;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Button shipButton;
    [SerializeField] private float feedbackDuration = 4f;

    [Header("Damage Reveal")]
    [SerializeField] private GameObject packingInputBlocker;
    [SerializeField] private float beforeDamageDelay = 0.35f;
    [SerializeField] private float damagedArtworkHold = 1.2f;

    public bool IsPreparingShipment => preparingShipment;
    private bool preparingShipment;
    private Coroutine clearFeedbackRoutine;
    private bool packingDraftDirty;

    private IEnumerator Start()
    {
        if (!ReferencesAssigned() || EndlessRun.IsActive)
            yield break;

        // Wait for BoxSelection and OrderItemSpawner to finish Start.
        yield return null;

        PlayerProgress.PackingDraftCheckpoint draft =
            PlayerProgress.GetCheckpoint()?.packingDraft;

        if (draft != null && draft.HasValidBox &&
            draft.gifts != null && draft.gifts.Length == itemSpawner.SpawnedItems.Count &&
            draft.cushioningCells != null)
        {
            RestorePackingDraft(draft);
        }

        packingGrid.LayoutChanged += MarkPackingDraftDirty;
    }

    private void OnDestroy()
    {
        if (packingGrid != null)
            packingGrid.LayoutChanged -= MarkPackingDraftDirty;
    }

    private void MarkPackingDraftDirty()
    {
        packingDraftDirty = true;
    }

    private void LateUpdate()
    {
        SavePackingDraftIfDirty();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            SavePackingDraftIfDirty();
    }

    public void SavePackingDraftIfDirty()
    {
        if (!packingDraftDirty || preparingShipment || EndlessRun.IsActive)
            return;

        packingDraftDirty = false;

        OrderSession session = OrderSession.Instance;
        PackingPeanuts peanuts = packingGrid.GetComponent<PackingPeanuts>();

        if (session == null || !session.HasSelectedBox || peanuts == null)
            return;

        var gifts = new PlayerProgress.PackingGiftCheckpoint[itemSpawner.SpawnedItems.Count];

        for (int i = 0; i < gifts.Length; i++)
            gifts[i] = itemSpawner.SpawnedItems[i].CapturePackingPlacement();

        var cushioning = new List<Vector2Int>();

        for (int x = 0; x < packingGrid.GridSize; x++)
        {
            for (int y = 0; y < packingGrid.GridSize; y++)
            {
                var cell = new Vector2Int(x, y);

                if (peanuts.HasCushioning(cell))
                    cushioning.Add(cell);
            }
        }

        ShiftController.Instance?.SavePackingDraft(new PlayerProgress.PackingDraftCheckpoint
        {
            boxSize = session.BoxSize,
            gifts = gifts,
            cushioningCells = cushioning.ToArray()
        });
    }

    private void RestorePackingDraft(PlayerProgress.PackingDraftCheckpoint draft)
    {
        BoxSelection boxSelection = GetComponent<BoxSelection>();
        PackingPeanuts peanuts = packingGrid.GetComponent<PackingPeanuts>();

        if (boxSelection == null || peanuts == null)
            return;

        boxSelection.RestoreBox(draft.boxSize);

        if (OrderSession.Instance?.BoxSize != draft.boxSize)
            return;

        for (int i = 0; i < draft.gifts.Length; i++)
        {
            if (!itemSpawner.SpawnedItems[i].RestorePackingPlacement(draft.gifts[i]))
            {
                ResetParcel();
                return;
            }
        }

        foreach (Vector2Int cell in draft.cushioningCells)
        {
            if (!peanuts.RestoreCushioningCell(cell))
            {
                ResetParcel();
                return;
            }
        }
    }

    private void Awake()
    {
        if (!ReferencesAssigned())
            return;

        feedbackText.text = "";
        shipButton.interactable = false;

        if (packingInputBlocker != null)
            packingInputBlocker.SetActive(false);
    }

    public void SetBoxAvailable(bool available)
    {
        if (shipButton != null)
            shipButton.interactable = available && !preparingShipment;
    }

    public void ShipParcel()
    {
        if (PauseMenu.IsPaused || OrderPopupController.IsOpen ||
            preparingShipment || !ReferencesAssigned())
            return;

        OrderSession session = OrderSession.Instance;

        if (session == null || session.CurrentOrder == null)
        {
            ShowFeedback("Start a shift from the main menu.");
            return;
        }

        if (!session.HasSelectedBox || !packingGrid.isActiveAndEnabled)
        {
            ShowFeedback("Choose a box first.");
            return;
        }

        OrderDefinition order = session.CurrentOrder;

        if (itemSpawner.SpawnedItems.Count != order.items.Length)
        {
            ShowFeedback("The order's gifts have not loaded correctly.");
            return;
        }

        PackingPeanuts peanuts =
            packingGrid.GetComponent<PackingPeanuts>();

        if (peanuts == null)
        {
            ShowFeedback("The packing peanut tool is missing.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded("ShippingStation"))
        {
            ShowFeedback("ShippingStation is missing from the build.");
            return;
        }

        int packedWeight = 0;
        string issues = "";
        var damaged = new List<ItemDefinition>();
        var packedItemIndices = new List<int>();

        for (int i = 0; i < itemSpawner.SpawnedItems.Count; i++)
        {
            DraggableItem item = itemSpawner.SpawnedItems[i];

            if (item == null || item.Definition == null)
            {
                ShowFeedback("A gift reference is missing.");
                return;
            }

            ItemDefinition definition = item.Definition;

            if (!packingGrid.IsPacked(item))
            {
                issues += $"Missing: {definition.itemName}.\n";
                continue;
            }

            packedItemIndices.Add(i);
            packedWeight += definition.weightGrams;

            if (definition.isFragile && !peanuts.IsProtected(item))
            {
                damaged.Add(definition);
                issues += $"Damaged: {definition.itemName} — missing protection.\n";
            }
        }

        if (order.mustTouchFirst != null &&
            order.mustTouchSecond != null)
        {
            DraggableItem first = itemSpawner.SpawnedItems.Find(
                item => item.Definition == order.mustTouchFirst);

            DraggableItem second = itemSpawner.SpawnedItems.Find(
                item => item.Definition == order.mustTouchSecond);

            if (!packingGrid.AreNeighbors(first, second))
            {
                issues +=
                    $"{order.mustTouchFirst.itemName} was not beside " +
                    $"{order.mustTouchSecond.itemName}.\n";
            }
        }
        if (order.separationRules != null)
        {
            foreach (OrderDefinition.SeparationRule rule in order.separationRules)
            {
                if (rule == null || rule.first == null || rule.second == null)
                    continue;

                DraggableItem first = itemSpawner.SpawnedItems.Find(
                    item => item != null && item.Definition == rule.first);

                DraggableItem second = itemSpawner.SpawnedItems.Find(
                    item => item != null && item.Definition == rule.second);

                // Missing items are already recorded above.
                if (!packingGrid.IsPacked(first) || !packingGrid.IsPacked(second))
                    continue;

                if (packingGrid.AreNeighbors(first, second))
                {
                    issues +=
                        $"{rule.first.itemName} was beside " +
                        $"{rule.second.itemName}; they must stay apart.\n";
                }
            }
        }
        preparingShipment = true;
        shipButton.interactable = false;
        StopFeedbackTimer();

        foreach (DraggableItem item in itemSpawner.SpawnedItems)
            item.LockForShipment();

        session.RecordPacking(packedWeight, issues, damaged, packedItemIndices.ToArray());
        ShiftController.Instance?.SavePackedParcel();

        if (damaged.Count > 0)
        {
            if (packingInputBlocker != null)
                packingInputBlocker.SetActive(true);

            StartCoroutine(RevealDamageAndShip(damaged));
        }
        else
        {
            EnterShippingStation();
        }
    }

    private IEnumerator RevealDamageAndShip(
        List<ItemDefinition> damaged)
    {
        feedbackText.text = "Some fragile gifts are unprotected…";

        yield return WaitForReveal(beforeDamageDelay);

        foreach (DraggableItem item in itemSpawner.SpawnedItems)
        {
            if (item != null &&
                damaged.Contains(item.Definition) &&
                packingGrid.IsPacked(item))
            {
                item.ShowDamagedArtwork();
            }
        }

        feedbackText.text = "Unprotected gifts were damaged.";

        yield return WaitForReveal(damagedArtworkHold);

        EnterShippingStation();
    }
    private void EnterShippingStation()
    {
        int boxSize = OrderSession.Instance?.BoxSize ?? 0;
        SceneManager.LoadScene("ShippingStation");
        GameSFX.Instance?.BoxSetDown(boxSize);
    }
    private IEnumerator WaitForReveal(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration || PauseMenu.IsPaused)
        {
            yield return null;

            if (!PauseMenu.IsPaused)
                elapsed += Time.unscaledDeltaTime;
        }
    }
    public void ResetParcel()
    {
        if (PauseMenu.IsPaused || OrderPopupController.IsOpen ||
            preparingShipment || !ReferencesAssigned())
            return;

        PackingPeanuts peanuts = packingGrid.GetComponent<PackingPeanuts>();

        if (peanuts != null)
            peanuts.ClearPeanuts();

        PeanutScoop scoop = FindFirstObjectByType<PeanutScoop>();

        if (scoop != null)
            scoop.Empty();
        StopFeedbackTimer();
        feedbackText.text = "";
        itemSpawner.ResetItems();

        OrderSession session = OrderSession.Instance;
        if (session != null)
            session.ClearPackingApproval();

        SetBoxAvailable(session != null && session.HasSelectedBox &&
            packingGrid.isActiveAndEnabled);

        packingGrid.NotifyLayoutChanged();
    }

    private bool ReferencesAssigned()
    {
        if (packingGrid == null || itemSpawner == null ||
            feedbackText == null || shipButton == null)
        {
            Debug.LogError(
                "ParcelDelivery: assign grid, spawner, feedback, and button.",
                this);
            return false;
        }

        return true;
    }

    private void ShowFeedback(string message)
    {
        StopFeedbackTimer();
        feedbackText.text = message;
        clearFeedbackRoutine = StartCoroutine(ClearFeedbackAfterDelay());
    }

    private void StopFeedbackTimer()
    {
        if (clearFeedbackRoutine == null)
            return;
        StopCoroutine(clearFeedbackRoutine);
        clearFeedbackRoutine = null;
    }

    private IEnumerator ClearFeedbackAfterDelay()
    {
        yield return new WaitForSeconds(feedbackDuration);
        feedbackText.text = "";
        clearFeedbackRoutine = null;
    }
}
