using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CustomerCounterController : MonoBehaviour
{
    [Header("Expanded Results")]
    [SerializeField] private GameObject resultsPanel;
    [SerializeField] private TMP_Text resultsHeading;
    [SerializeField] private TMP_Text resultsDetails;
    [SerializeField] private TMP_Text resultsCosts;
    [SerializeField] private TMP_Text resultsContinueText;
    [SerializeField] private ScrollRect resultsDetailsScroll;
    [SerializeField] private UpgradeShopUI upgradeShop;

    [Header("Order Results")]
    [SerializeField] private Image resultIcon;
    [SerializeField] private Sprite successIcon;
    [SerializeField] private Sprite incompleteIcon;
    [SerializeField] private Sprite damagedIcon;
    [SerializeField] private Sprite lateDeliveryIcon;
    [SerializeField] private Sprite supernaturalInterferenceIcon;
    [SerializeField] private Sprite sadFace;

    [Header("Text")]
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text budgetText;
    [SerializeField] private TMP_Text receiptText;

    [Header("Panels")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject receiptPanel;
    [SerializeField] private GameObject displayItems;
    [SerializeField] private SpriteRenderer[] giftPreviews;
    [SerializeField, Min(0.1f)] private float previewSize = 1.5f;

    [Header("Buttons")]
    [SerializeField] private GameObject acceptButton;
    [SerializeField] private GameObject giveReceiptButton;
    [SerializeField] private GameObject finishShiftButton;

    [Header("Customer Introduction")]
    [SerializeField, Min(0f)] private float dialogueDelay = 0.8f;
    [SerializeField, Min(0f)] private float itemsDelay = 0.6f;
    [SerializeField, Min(0f)] private float nextButtonDelay = 0.3f;

    [Header("Expressions — Optional")]
    [SerializeField] private SpriteRenderer ghostFace;
    [SerializeField] private Sprite neutralFace;
    [SerializeField] private Sprite happyFace;
    [SerializeField] private Sprite angryFace;
    [SerializeField] private Sprite nervousFace;

    [Header("Customer Accessories")]
    [SerializeField] private GameObject scarfAccessory;
    [SerializeField] private GameObject flowerAccessory;
    [SerializeField] private GameObject glassesAccessory;
    [SerializeField] private GameObject bakerHatAccessory;
    [SerializeField] private GameObject stargazerShawlAccessory;
    [SerializeField] private GameObject locksmithCoatAccessory;
    [SerializeField] private GameObject routeKeeperCapAccessory;
    [SerializeField] private GameObject letterWriterVeilAccessory;
    [SerializeField] private GameObject clockmakerEyepieceAccessory;

    [Header("Returning Locksmith")]
    [SerializeField, TextArea(2, 5)] private string[] locksmithPages;

    private bool showingLocksmith;
    private bool locksmithFinished;

    private static string LocksmithSeenKey =>
        SaveSlots.StoryKey(
            "GraveyardShift.Story.LocksmithReturnSeen.v1");

    private OrderSession session;
    private Coroutine introduction;
    private bool showingShiftSummary;

    private void Awake()
    {
        if (resultsPanel != null)
            resultsPanel.SetActive(false);

        if (resultIcon != null)
            resultIcon.gameObject.SetActive(false);

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (displayItems != null)
            displayItems.SetActive(false);

        if (receiptPanel != null)
            receiptPanel.SetActive(false);

        if (acceptButton != null)
            acceptButton.SetActive(false);

        if (finishShiftButton != null)
            finishShiftButton.SetActive(false);
    }

    private void Start()
    {
        if (!ReferencesAssigned())
        {
            enabled = false;
            return;
        }

        session = OrderSession.GetOrCreate();
        budgetText.gameObject.SetActive(!session.ShipmentSent);

        if (ShiftController.Instance != null &&
            ShiftController.Instance.IsClosingResume)
        {
            budgetText.gameObject.SetActive(false);
            FinishShift();
            return;
        }

        // Allow direct testing of this scene.
        if (!session.HasActiveOrder)
            session.StartFirstOrder();

        RefreshAccessories();
        RefreshGiftPreviews();

        budgetText.alignment = TextAlignmentOptions.Left;
        budgetText.text = $"Budget: {session.Budget} glimmer";

        if (session.ShipmentSent)
        {
            RefreshCounter();

            TMP_Text nextButtonText =
                finishShiftButton.GetComponentInChildren<TMP_Text>(true);

            if (nextButtonText != null)
            {
                bool hasNext = ShiftController.Instance != null &&
                    ShiftController.Instance.HasNextOrder;

                nextButtonText.text = EndlessRun.IsActive
                    ? (hasNext ? "Next Customer" : "Run Summary")
                    : (hasNext ? "Next Customer" : "Finish Shift");
            }
        }
        else
        {
            SetExpression(neutralFace);
            introduction = StartCoroutine(ShowIntroduction());
        }
    }

    private void ShowExpandedResults(
        string heading,
        string details,
        string costs,
        string buttonLabel)
    {
        dialoguePanel.SetActive(false);
        finishShiftButton.SetActive(false);
        acceptButton.SetActive(false);
        receiptPanel.SetActive(false);

        budgetText.gameObject.SetActive(false);

        resultsHeading.text = heading;
        resultsDetails.text = details;
        resultsCosts.text = costs;
        resultsContinueText.text = buttonLabel;

        resultsPanel.SetActive(true);

        Canvas.ForceUpdateCanvases();

        if (resultsDetailsScroll != null)
        {
            resultsDetailsScroll.StopMovement();
            resultsDetailsScroll.verticalNormalizedPosition = 1f;
        }
    }

    private void ShowOrderResult()
    {
        bool success = session.OrderSucceeded;
        bool damaged = session.DamagedItems.Count > 0;

        OrderDefinition order = session.CurrentOrder;

        bool late = order != null &&
            order.requiresExpress && !session.UseExpress;

        bool interference = order != null &&
            order.requiresWard && !session.UseWard;

        bool hasNext = ShiftController.Instance != null &&
            ShiftController.Instance.HasNextOrder;

        string costs =
            $"Box + padding: {session.BoxPrice + session.CushioningPrice}\n" +
            $"Postage + services: {session.PostagePrice + session.ServicePrice}\n" +
            $"<b>Total: {session.TotalPrice} / {session.Budget} glimmer</b>";

        if (EndlessRun.IsActive)
        {
            costs += $"\n\nScore: {EndlessRun.Score}";

            if (success)
                costs += $" (+{EndlessRun.LastPoints})";

            costs +=
                $"\nStreak: {EndlessRun.Streak}" +
                $"\nFailures: {EndlessRun.Failures} / {EndlessRun.FailureLimit}";
        }

        string buttonLabel = EndlessRun.IsActive
            ? (hasNext ? "Next Customer" : "Run Summary")
            : (hasNext ? "Next Customer" : "Finish Shift");

        ShowExpandedResults(
            success ? "Delivery Complete" : "Delivery Failed",

            success
                ? "Thank you!\n\nEverything arrived safely."
                : session.ResultDescription,

            costs,

            buttonLabel
        );

        SetExpression(
            success ? happyFace :
            damaged ? sadFace :
            angryFace);

        if (resultIcon != null)
        {
            Sprite selectedIcon;

            if (success)
                selectedIcon = successIcon;
            else if (damaged)
                selectedIcon = damagedIcon;
            else if (interference)
                selectedIcon = supernaturalInterferenceIcon;
            else if (late)
                selectedIcon = lateDeliveryIcon;
            else
                selectedIcon = incompleteIcon;

            resultIcon.sprite = selectedIcon != null
                ? selectedIcon
                : incompleteIcon;

            resultIcon.preserveAspect = true;
            resultIcon.gameObject.SetActive(true);
        }

        // After delivery, show only damaged gifts as result artwork.
        displayItems.SetActive(damaged);

        for (int i = 0; i < giftPreviews.Length; i++)
        {
            SpriteRenderer preview = giftPreviews[i];

            if (preview == null)
                continue;

            bool hasDamagedItem = i < session.DamagedItems.Count;
            preview.gameObject.SetActive(hasDamagedItem);

            if (!hasDamagedItem)
                continue;

            ItemDefinition item = session.DamagedItems[i];

            preview.sprite = item.damagedSprite != null
                ? item.damagedSprite
                : item.intactSprite;

            if (preview.sprite == null)
                continue;

            Vector3 size = preview.sprite.bounds.size;
            float longestSide = Mathf.Max(size.x, size.y);

            if (longestSide > 0f)
            {
                preview.transform.localScale =
                    Vector3.one * (previewSize / longestSide);
            }
        }
    }

    private void RefreshAccessories()
    {
        string customer = session.CustomerName;

        if (scarfAccessory != null)
            scarfAccessory.SetActive(customer == "A Quiet Ghost");

        if (flowerAccessory != null)
            flowerAccessory.SetActive(customer == "A Sentimental Spirit");

        if (glassesAccessory != null)
            glassesAccessory.SetActive(customer == "A Forgetful Ghost");

        if (bakerHatAccessory != null)
            bakerHatAccessory.SetActive(customer == "A Flustered Baker");

        if (stargazerShawlAccessory != null)
            stargazerShawlAccessory.SetActive(customer == "A Gentle Stargazer");

        if (locksmithCoatAccessory != null)
            locksmithCoatAccessory.SetActive(customer == "A Retired Locksmith");

        if (routeKeeperCapAccessory != null)
        {
            routeKeeperCapAccessory.SetActive(
                customer == "A Former Route Keeper");
        }

        if (letterWriterVeilAccessory != null)
        {
            letterWriterVeilAccessory.SetActive(
                customer == "An Undelivered Letter Writer");
        }

        if (clockmakerEyepieceAccessory != null)
        {
            clockmakerEyepieceAccessory.SetActive(
                customer == "A Patient Clockmaker");
        }
    }

    private void RefreshGiftPreviews()
    {
        OrderDefinition order = session.CurrentOrder;

        for (int i = 0; i < giftPreviews.Length; i++)
        {
            SpriteRenderer preview = giftPreviews[i];

            if (preview == null)
                continue;

            bool hasItem = order != null &&
                order.items != null &&
                i < order.items.Length &&
                order.items[i] != null;

            preview.gameObject.SetActive(hasItem);

            if (!hasItem)
                continue;

            preview.sprite = order.items[i].intactSprite;

            if (preview.sprite == null)
                continue;

            Vector3 size = preview.sprite.bounds.size;
            float longestSide = Mathf.Max(size.x, size.y);

            if (longestSide > 0f)
            {
                preview.transform.localScale =
                    Vector3.one * (previewSize / longestSide);
            }
        }
    }

    private IEnumerator ShowIntroduction()
    {
        yield return new WaitForSeconds(dialogueDelay);

        CustomerStoryUI storyUI =
            FindFirstObjectByType<CustomerStoryUI>();

        if (storyUI != null && !EndlessRun.IsActive)
        {
            dialoguePanel.SetActive(false);
            acceptButton.SetActive(false);

            yield return storyUI.ShowForOrder(session.CurrentOrder);
        }

        dialogueText.text =
            $"{session.CustomerName}\n\n{session.Request}";

        dialoguePanel.SetActive(true);

        yield return new WaitForSeconds(itemsDelay);

        displayItems.SetActive(true);

        yield return new WaitForSeconds(nextButtonDelay);

        acceptButton.SetActive(true);
        introduction = null;
    }

    private void RefreshCounter()
    {
        bool sent = session.ShipmentSent;
        bool receiptGiven = session.ReceiptGiven;

        dialoguePanel.SetActive(true);
        displayItems.SetActive(!sent);

        acceptButton.SetActive(!sent);
        finishShiftButton.SetActive(sent && receiptGiven);
        receiptPanel.SetActive(sent && !receiptGiven);

        budgetText.gameObject.SetActive(!sent);
        budgetText.text = $"Budget: {session.Budget} glimmer";

        if (!sent)
        {
            dialogueText.text =
                $"{session.CustomerName}\n\n{session.Request}";

            SetExpression(neutralFace);
            return;
        }

        receiptText.text =
            "REST IN POST\n\n" +
            $"To: {session.LabelRecipient}\n" +
            $"{session.LabelAddress}\n" +
            $"Box: {session.BoxName}\n" +
            $"Weight: {session.TotalWeightGrams} g\n" +
            $"Service: {session.ServiceDescription}\n\n" +
            $"Box: {session.BoxPrice} glimmer\n" +
            $"Peanuts: {session.CushioningPrice} glimmer\n" +
            $"Postage: {session.PostagePrice} glimmer\n" +
            $"Service extras: {session.ServicePrice} glimmer\n" +
            $"Total: {session.TotalPrice} glimmer";

        if (!receiptGiven)
        {
            dialogueText.text =
                "Has the parcel been sent? May I have my receipt?";

            SetExpression(nervousFace);
        }
        else
        {
            ShowOrderResult();
        }
    }

    private void SetExpression(Sprite expression)
    {
        if (ghostFace != null && expression != null)
            ghostFace.sprite = expression;
    }

    public void HandOverReceipt()
    {
        if (PauseMenu.IsPaused ||
            session == null ||
            !session.GiveReceipt())
        {
            return;
        }

        if (ShiftController.Instance != null)
            ShiftController.Instance.RecordCurrentResult();

        GameSFX.Instance?.ReceiptRustle();
        GameSFX.Instance?.Result(session.OrderSucceeded);

        RefreshCounter();
    }

    private IEnumerator ShowLocksmithStory()
    {
        CustomerStoryUI storyUI =
            FindFirstObjectByType<CustomerStoryUI>();

        if (storyUI == null || !storyUI.HasPageReferences)
        {
            showingLocksmith = false;

            Debug.LogError(
                "Assign CustomerStoryUI and its paper/text references.");

            yield break;
        }

        displayItems.SetActive(false);
        receiptPanel.SetActive(false);
        acceptButton.SetActive(false);
        dialoguePanel.SetActive(false);
        finishShiftButton.SetActive(false);

        if (giveReceiptButton != null)
            giveReceiptButton.SetActive(false);

        if (resultIcon != null)
            resultIcon.gameObject.SetActive(false);

        GameObject[] accessories =
        {
            scarfAccessory,
            flowerAccessory,
            glassesAccessory,
            bakerHatAccessory,
            stargazerShawlAccessory,
            locksmithCoatAccessory,
            routeKeeperCapAccessory,
            letterWriterVeilAccessory,
            clockmakerEyepieceAccessory
        };

        foreach (GameObject accessory in accessories)
        {
            if (accessory != null)
                accessory.SetActive(false);
        }

        if (locksmithCoatAccessory != null)
            locksmithCoatAccessory.SetActive(true);

        SetExpression(nervousFace);
        budgetText.gameObject.SetActive(false);

        yield return storyUI.ShowPages(locksmithPages);

        HideLocksmith();
        FinishShift();
    }

    private void HideLocksmith()
    {
        showingLocksmith = false;
        locksmithFinished = true;

        PlayerPrefs.SetInt(LocksmithSeenKey, 1);
        PlayerPrefs.Save();

        if (locksmithCoatAccessory != null)
            locksmithCoatAccessory.SetActive(false);
    }

    public void FinishShift()
    {
        bool resumingClosing =
            ShiftController.Instance != null &&
            ShiftController.Instance.IsClosingResume;

        if (PauseMenu.IsPaused ||
            session == null ||
            (!session.ReceiptGiven && !resumingClosing))
        {
            return;
        }

        ShiftController shift = ShiftController.Instance;

        if (shift == null)
            return;

        if (EndlessRun.IsActive)
        {
            FinishEndlessRun(shift);
            return;
        }

        if (showingLocksmith)
            return;

        resultsPanel.SetActive(false);

        if (showingShiftSummary)
        {
            if (upgradeShop == null)
            {
                Debug.LogError(
                    "Assign Upgrade Shop on CustomerCounterController.");

                return;
            }

            upgradeShop.OpenShop();
            return;
        }

        if (shift.HasNextOrder)
        {
            if (!Application.CanStreamedLevelBeLoaded("CustomerCounter"))
                return;

            if (shift.StartNextOrder())
                SceneManager.LoadScene("CustomerCounter");

            return;
        }

        if (shift.IsThirdShiftSet &&
            !locksmithFinished &&
            PlayerPrefs.GetInt(LocksmithSeenKey, 0) == 0 &&
            locksmithPages != null &&
            locksmithPages.Length > 0)
        {
            showingLocksmith = true;
            StartCoroutine(ShowLocksmithStory());
            return;
        }

        showingShiftSummary = true;
        displayItems.SetActive(false);

        if (resultIcon != null)
            resultIcon.gameObject.SetActive(false);

        ShowExpandedResults(
            $"Night {shift.NightNumber} Complete",

            $"Orders: {shift.SuccessfulOrders + shift.FailedOrders}" +
            $" / {shift.OrderCount}\n" +
            $"Successful: {shift.SuccessfulOrders}\n" +
            $"Failed: {shift.FailedOrders}",

            $"Postage spending: {shift.TotalSpent}\n" +
            $"Earned: {shift.ShiftEarnings}\n" +
            $"<b>Wallet: {PlayerProgress.Wallet} glimmer</b>",

            "Upgrade Shop"
        );

        SetExpression(
            shift.FailedOrders == 0 ? happyFace : sadFace);
    }

    private void FinishEndlessRun(ShiftController shift)
    {
        if (showingShiftSummary)
        {
            if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                Debug.LogError("MainMenu is missing from the build.");
                return;
            }

            session.ClearOrder();
            EndlessRun.Leave();

            SceneManager.LoadScene("MainMenu");
            return;
        }

        if (shift.HasNextOrder)
        {
            if (!Application.CanStreamedLevelBeLoaded("CustomerCounter"))
            {
                Debug.LogError(
                    "CustomerCounter is missing from the build.");

                return;
            }

            if (shift.StartNextOrder())
                SceneManager.LoadScene("CustomerCounter");

            return;
        }

        showingShiftSummary = true;
        displayItems.SetActive(false);

        if (resultIcon != null)
            resultIcon.gameObject.SetActive(false);

        ShowExpandedResults(
            "Endless Shift Complete",

            $"Orders completed: " +
            $"{EndlessRun.Successes + EndlessRun.Failures}\n" +
            $"Successful: {EndlessRun.Successes}\n" +
            $"Failed: {EndlessRun.Failures}\n\n" +
            "Three failed deliveries ended this run.",

            $"<b>Final score: {EndlessRun.Score}</b>\n" +
            $"Best score: {EndlessRun.BestScore}",

            "Main Menu"
        );

        SetExpression(sadFace);
    }

    private void OnDestroy()
    {
        if (introduction != null)
            StopCoroutine(introduction);
    }

    private bool ReferencesAssigned()
    {
        if (dialogueText == null ||
            budgetText == null ||
            receiptText == null ||
            dialoguePanel == null ||
            receiptPanel == null ||
            displayItems == null ||
            acceptButton == null ||
            finishShiftButton == null ||
            resultsPanel == null ||
            resultsHeading == null ||
            resultsDetails == null ||
            resultsCosts == null ||
            resultsContinueText == null ||
            giftPreviews == null)
        {
            Debug.LogError(
                "CustomerCounterController: assign all required text, " +
                "panels, gift previews, and button fields.",
                this);

            return false;
        }

        return true;
    }

    [ContextMenu("Reset Locksmith Return For Testing")]
    private void ResetLocksmithReturnForTesting()
    {
        PlayerPrefs.DeleteKey(LocksmithSeenKey);
        PlayerPrefs.Save();

        Debug.Log(
            "Locksmith return reset for the next playthrough.");
    }
}