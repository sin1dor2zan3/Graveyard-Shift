using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(TextMeshProUGUI))]
public class FirstOrderTutorial : MonoBehaviour
{
    [SerializeField] private Sprite panelSprite;

    [Header("Customer Counter only")]
    [SerializeField] private GameObject acceptButton;
    [SerializeField] private GameObject receiptPanel;

    [Header("Packing Room only")]
    [SerializeField] private TMP_Text boxCostText;

    [Header("Shipping Station only")]
    [SerializeField] private TMP_Text tapeInstruction;
    [SerializeField] private GameObject computerOverlay;
    [SerializeField] private GameObject labelChoicePanel;

    private static readonly Color Ink = new Color32(75, 48, 75, 255);

    private Sprite stretchablePanelSprite;
    private TextMeshProUGUI hint;
    private Image hintPanel;
    private TextMeshProUGUI computerHint;
    private Image computerHintPanel;
    private string sceneName;
    private PackingGrid grid;
    private PackingPeanuts peanuts;
    private OrderItemSpawner spawner;
    private ParcelDelivery delivery;
    private ParcelLabelPrinter printer;

    private void Awake()
    {
        sceneName = gameObject.scene.name;
        hint = GetComponent<TextMeshProUGUI>();

        if (panelSprite != null)
        {
            Rect spriteRect = panelSprite.rect;
            float sideBorder = Mathf.Round(spriteRect.width * 0.22f);
            stretchablePanelSprite = Sprite.Create(
                panelSprite.texture, spriteRect, new Vector2(0.5f, 0.5f),
                panelSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect,
                new Vector4(sideBorder, 0f, sideBorder, 0f));
        }

        Vector2 panelSize = new Vector2(800, 136);
        Vector2 position = hint.rectTransform.anchoredPosition;

        if (sceneName == "PackingRoom")
        {
            panelSize = new Vector2(610, 140);
            position.y = -458;
        }
        else if (sceneName == "CustomerCounter")
        {
            position.y = -458;
        }

        hint.rectTransform.anchoredPosition = position;
        hintPanel = SetUpHint(hint, panelSize);
        ShowHint(hint, hintPanel, null);

        if (sceneName == "PackingRoom" && boxCostText != null && panelSprite != null)
        {
            SetUpHint(boxCostText, new Vector2(620, 76), 18f, 26f);
        }

        if (sceneName == "ShippingStation" && computerOverlay != null)
        {
            var textObject = new GameObject(
                "ComputerTutorialHint", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.layer = gameObject.layer;
            textObject.transform.SetParent(computerOverlay.transform, false);

            computerHint = textObject.GetComponent<TextMeshProUGUI>();
            computerHint.font = hint.font;
            computerHint.rectTransform.anchoredPosition = new Vector2(0, -444);
            computerHintPanel = SetUpHint(computerHint, new Vector2(980, 148));
            ShowHint(computerHint, computerHintPanel, null);
        }
    }

    private void OnDestroy()
    {
        if (stretchablePanelSprite != null)
            Destroy(stretchablePanelSprite);
    }

    private void Start()
    {
        if (sceneName == "PackingRoom")
        {
            grid = FindFirstObjectByType<PackingGrid>(FindObjectsInactive.Include);
            peanuts = grid != null ? grid.GetComponent<PackingPeanuts>() : null;
            spawner = FindFirstObjectByType<OrderItemSpawner>(FindObjectsInactive.Include);
            delivery = FindFirstObjectByType<ParcelDelivery>();
        }
        else if (sceneName == "ShippingStation")
        {
            printer = FindFirstObjectByType<ParcelLabelPrinter>();
        }
    }

    private void LateUpdate()
    {
        OrderSession session = OrderSession.Instance;
        ShiftController shift = ShiftController.Instance;
        bool tutorialActive = !EndlessRun.IsActive && !PauseMenu.IsPaused &&
            !OrderPopupController.IsOpen && shift != null && session != null &&
            shift.NightNumber == 1 && shift.CurrentOrderNumber == 1 &&
            session.HasActiveOrder && !session.ReceiptGiven;

        bool onComputer = computerHint != null && computerOverlay.activeInHierarchy;
        ShowHint(hint, hintPanel, tutorialActive && !onComputer ? GetMessage(session) : null);

        if (computerHint != null)
        {
            ShowHint(computerHint, computerHintPanel,
                tutorialActive && onComputer ? GetComputerMessage() : null);
        }
    }

    private string GetMessage(OrderSession session)
    {
        switch (sceneName)
        {
            case "CustomerCounter":
                if (session.ShipmentSent)
                {
                    return receiptPanel != null && receiptPanel.activeInHierarchy
                        ? "Drag the receipt to the customer."
                        : null;
                }

                return acceptButton != null && acceptButton.activeInHierarchy
                    ? "Read the request and check your glimmer budget. Then tap Accept Parcel."
                    : null;

            case "PackingRoom":
                return GetPackingMessage(session);

            case "ShippingStation":
                return GetShippingMessage(session);

            default:
                return null;
        }
    }

    private string GetPackingMessage(OrderSession session)
    {
        if (delivery != null && delivery.IsPreparingShipment)
            return null;

        if (!session.HasSelectedBox)
            return "Choose a box that fits the gifts and leaves glimmer for postage.";

        if (grid == null || spawner == null || spawner.SpawnedItems.Count == 0)
            return null;

        foreach (DraggableItem item in spawner.SpawnedItems)
        {
            if (item != null && !grid.IsPacked(item))
            {
                return "Drag gifts into the box. Use Rotate as needed.";
            }
        }

        foreach (DraggableItem item in spawner.SpawnedItems)
        {
            if (item != null && item.Definition != null && item.Definition.isFragile &&
                peanuts != null && !peanuts.IsProtected(item))
            {
                return "Fill the scoop in the bin. Drag it over empty cells beside fragile gifts.";
            }
        }

        return "Check the packing rules in Request, then tap Prepare Shipment.";
    }

    private string GetShippingMessage(OrderSession session)
    {
        if (session.ShipmentSent)
            return null;

        if (!session.IsWeighed)
            return "Tap Weigh Parcel to calculate postage.";

        if (!session.IsSealed)
        {
            return tapeInstruction != null
                ? tapeInstruction.text
                : "Bring the tape gun tip to the left end of the seam and drag right.";
        }

        if (session.LabelAttached)
            return "Tap Send Parcel.";

        if (printer != null && printer.IsPrinting)
            return "Wait for the label to finish printing.";

        if (!string.IsNullOrEmpty(session.PrintedRecipient))
            return "Drag the printed label onto the parcel.";

        return "Tap the monitor to choose shipping services and print a label.";
    }

    private string GetComputerMessage()
    {
        if (labelChoicePanel != null && labelChoicePanel.activeInHierarchy)
            return "Match both the recipient and street address in Request. Select that label, then tap Print Label.";

        return "Follow the request. Standard uses base postage. Express adds 3 glimmer and Magical Protection adds 2. Then tap Continue to Labels.";
    }

    private Image SetUpHint(TMP_Text text, Vector2 panelSize,
        float minimumFontSize = 20f, float maximumFontSize = 30f)
    {
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = minimumFontSize;
        text.fontSizeMax = maximumFontSize;
        text.rectTransform.sizeDelta = panelSize;

        float sidePadding = panelSize.y * 0.58f;
        float verticalPadding = panelSize.y * 0.12f;
        text.margin = new Vector4(sidePadding, verticalPadding, sidePadding, verticalPadding);
        text.color = panelSprite != null ? Ink : new Color32(255, 240, 214, 255);

        return stretchablePanelSprite != null ? AddPanelBehind(text, panelSize) : null;
    }

    private Image AddPanelBehind(TMP_Text text, Vector2 size)
    {
        var panelObject = new GameObject(
            text.gameObject.name + "Background", typeof(RectTransform), typeof(Image));

        panelObject.layer = text.gameObject.layer;
        RectTransform textRect = text.rectTransform;
        var rect = (RectTransform)panelObject.transform;
        rect.SetParent(textRect.parent, false);
        rect.SetSiblingIndex(textRect.GetSiblingIndex());
        rect.anchorMin = textRect.anchorMin;
        rect.anchorMax = textRect.anchorMax;
        rect.pivot = textRect.pivot;
        rect.anchoredPosition = textRect.anchoredPosition;
        rect.sizeDelta = size;

        Image panel = panelObject.GetComponent<Image>();
        panel.sprite = stretchablePanelSprite;
        panel.type = Image.Type.Sliced;
        // Scale each decorative end to the panel height and stretch the center.
        panel.pixelsPerUnitMultiplier = stretchablePanelSprite.rect.height /
            (size.y * panel.pixelsPerUnit);
        panel.raycastTarget = false;
        return panel;
    }

    private static void ShowHint(TMP_Text text, Image panel, string message)
    {
        bool visible = !string.IsNullOrEmpty(message);

        if (visible && text.text != message)
            text.text = message;

        text.enabled = visible;

        if (panel != null)
            panel.enabled = visible;
    }
}