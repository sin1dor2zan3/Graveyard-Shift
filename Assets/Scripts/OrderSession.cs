using UnityEngine;
using System.Collections.Generic;

public class OrderSession : MonoBehaviour
{
    public static OrderSession Instance { get; private set; }
    public OrderDefinition CurrentOrder { get; private set; }

    public bool HasActiveOrder { get; private set; }
    public string CustomerName { get; private set; }
    public string Request { get; private set; }
    public string Recipient { get; private set; }
    public string Address { get; private set; }
    public int Budget { get; private set; }

    public string BoxName { get; private set; }
    public int BoxSize { get; private set; }
    public int BoxPrice { get; private set; }
    public int BoxWeightGrams { get; private set; }
    public bool HasSelectedBox => BoxSize == 3 || BoxSize == 4 || BoxSize == 6;
    public bool PackingApproved { get; private set; }

    public bool IsWeighed { get; private set; }
    public int TotalWeightGrams { get; private set; }
    public int PostagePrice { get; private set; }
    public bool IsSealed { get; private set; }
    public float TapeProgress { get; private set; }
    public string PrintedRecipient { get; private set; } = "";
    public string PrintedAddress { get; private set; } = "";

    public bool LabelAttached { get; private set; }
    public string LabelRecipient { get; private set; }
    public string LabelAddress { get; private set; }

    public bool ShipmentSent { get; private set; }
    public bool ReceiptGiven { get; private set; }

    public int CushioningPrice =>
    PackingApproved && HasSelectedBox
        ? PlayerProgress.GetCushioningPrice(BoxSize == 6 ? 3 : BoxSize - 2)
        : 0;

    public int EstimatedCushioningPrice =>
        HasSelectedBox
            ? PlayerProgress.GetCushioningPrice(BoxSize == 6 ? 3 : BoxSize - 2)
            : 0;

    public int EstimatedPostagePrice =>
        HasSelectedBox
            ? Mathf.CeilToInt(
                (ContentsWeightGrams + BoxWeightGrams) / 1000f) * 4
            : 0;

    public int EstimatedTotalPrice =>
        BoxPrice + EstimatedCushioningPrice +
        EstimatedPostagePrice + ServicePrice;
    public int TotalPrice =>
        BoxPrice + CushioningPrice +
        PostagePrice + ServicePrice;

    public int RemainingBudget => Budget - TotalPrice;
    public bool UseExpress { get; private set; }
    public bool UseWard { get; private set; }

    public int ServicePrice =>
        (UseExpress ? 3 : 0) + (UseWard ? 2 : 0);

    public bool DeliveryRequirementsMet =>
        CurrentOrder == null ||
        ((!CurrentOrder.requiresExpress || UseExpress) &&
         (!CurrentOrder.requiresWard || UseWard));

    public string ServiceDescription =>
        (UseExpress ? "Express" : "Standard") +
        (UseWard ? " + magical protection" : "");

    public void SelectStandard()
    {
        if (!HasActiveOrder || ShipmentSent || LabelAttached)
            return;

        UseExpress = false;
        ShiftController.Instance?.SavePackedParcel();
    }

    public void SelectExpress()
    {
        if (!HasActiveOrder || ShipmentSent || LabelAttached)
            return;

        UseExpress = true;
        ShiftController.Instance?.SavePackedParcel();
    }

    public void ToggleWard()
    {
        if (!HasActiveOrder || ShipmentSent || LabelAttached)
            return;

        UseWard = !UseWard;
        ShiftController.Instance?.SavePackedParcel();
    }

    private void ResetServices()
    {
        UseExpress = false;
        UseWard = false;
    }
    public bool CanSend =>
        HasActiveOrder &&
        HasSelectedBox &&
        PackingApproved &&
        IsWeighed &&
        IsSealed &&
        LabelAttached &&
        !ShipmentSent;

    public int PackedContentsWeight { get; private set; }
    public string PackingIssues { get; private set; } = "";

    public List<ItemDefinition> DamagedItems { get; } =
        new List<ItemDefinition>();

    public bool OrderSucceeded =>
        ShipmentSent &&
        LabelAttached &&
        LabelRecipient == Recipient &&
        LabelAddress == Address &&
     string.IsNullOrEmpty(PackingIssues) &&
        DeliveryRequirementsMet &&
        RemainingBudget >= 0;

    public string ResultDescription
    {
        get
        {
            string result = PackingIssues;

            if (CurrentOrder != null)
            {
                if (CurrentOrder.requiresExpress && !UseExpress)
                {
                    result +=
                        "Parcel arrived too late. Express delivery was required.\n";
                }

                if (CurrentOrder.requiresWard && !UseWard)
                {
                    result +=
                        "Supernatural interference disrupted the delivery. " +
                        "Magical protection was required.\n";
                }
            }

            if (LabelAttached && LabelRecipient != Recipient)
                result += "Incorrect recipient name on shipping label.\n";

            if (LabelAttached && LabelAddress != Address)
                result += "Incorrect delivery address on shipping label.\n";

            if (RemainingBudget < 0)
                result += $"Over budget by {-RemainingBudget} glimmer.\n";

            return string.IsNullOrEmpty(result)
                ? "All gifts delivered safely and within budget."
                : result.Trim();
        }
    }

    public int[] PackedItemIndices { get; private set; } = System.Array.Empty<int>();

    public void RecordPacking(
    int packedWeight,
    string issues,
    List<ItemDefinition> damagedItems,
    int[] packedItemIndices)
    {
        PackedContentsWeight = packedWeight;
        PackingIssues = issues;
        DamagedItems.Clear();
        DamagedItems.AddRange(damagedItems);
        PackedItemIndices = packedItemIndices ?? System.Array.Empty<int>();
        ApprovePacking();
    }
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public static OrderSession GetOrCreate()
    {
        if (Instance == null)
        {
            GameObject sessionObject = new GameObject("OrderSession");
            sessionObject.AddComponent<OrderSession>();
        }

        return Instance;
    }
    public int ContentsWeightGrams
    {
        get
        {
            if (CurrentOrder == null || CurrentOrder.items == null)
                return 0;

            int total = 0;

            foreach (ItemDefinition item in CurrentOrder.items)
            {
                if (item != null)
                    total += item.weightGrams;
            }

            return total;
        }
    }
    public bool StartOrder(OrderDefinition order)
    {
        if (order == null ||
            order.items == null ||
            order.items.Length == 0)
        {
            Debug.LogError("Order needs an assigned definition and items.");
            return false;
        }

        foreach (ItemDefinition item in order.items)
        {
            if (item == null)
            {
                Debug.LogError("An order contains an empty item slot.");
                return false;
            }
        }

        ClearBoxSelection();

        CurrentOrder = order;
        HasActiveOrder = true;

        CustomerName = order.customerName;
        Request = order.request;
        Recipient = order.recipient;
        Address = order.address;
        Budget = order.budget;
        PackedContentsWeight = 0;
        PackingIssues = "";
        DamagedItems.Clear();

        return true;
    }
    public void StartFirstOrder()
    {
        HasActiveOrder = true;
        CustomerName = "A Quiet Ghost";
        Recipient = "An Old Friend";
        Address = "13 Moonbeam Lane";
        Budget = 12;
        Request =
            "Please pack Theodore Graham, his ghost charm, and the keepsake letter. " +
            "Keep the charm beside Theodore. " +
            "Neither likes traveling alone.";

        ClearBoxSelection();
    }

    public void ClearBoxSelection()
    {
        ResetServices();
        BoxName = "";
        BoxSize = 0;
        BoxPrice = 0;
        BoxWeightGrams = 0;
        ClearPackingApproval();
    }

    public void SelectBox(int size)
    {
        switch (size)
        {
            case 3:
                BoxName = "Small";
                BoxSize = 3;
                BoxPrice = 3;
                BoxWeightGrams = 100;
                break;
            case 4:
                BoxName = "Medium";
                BoxSize = 4;
                BoxPrice = 5;
                BoxWeightGrams = 200;
                break;
            case 6:
                BoxName = "Large";
                BoxSize = 6;
                BoxPrice = 7;
                BoxWeightGrams = 300;
                break;
            default:
                Debug.LogError("Unsupported box size: " + size);
                return;
        }
        BoxPrice = PlayerProgress.GetBoxPrice(BoxPrice);
        ClearPackingApproval();
    }

    public void ApprovePacking()
    {
        if (HasActiveOrder && HasSelectedBox && !ShipmentSent)
            PackingApproved = true;
    }

    public void ClearPackingApproval()
    {
        PackingApproved = false;
        PackedItemIndices = System.Array.Empty<int>();
        IsWeighed = false;
        TotalWeightGrams = 0;
        PostagePrice = 0;
        IsSealed = false;
        TapeProgress = 0f;
        PrintedRecipient = "";
        PrintedAddress = "";
        LabelAttached = false;
        LabelRecipient = "";
        LabelAddress = "";

        ShipmentSent = false;
        ReceiptGiven = false;
    }
    public void SaveTapeProgress(float progress)
    {
        if (!PackingApproved || !IsWeighed || IsSealed || ShipmentSent ||
            progress <= TapeProgress)
        {
            return;
        }

        TapeProgress = Mathf.Clamp01(progress);
        ShiftController.Instance?.SavePackedParcel();
    }

    public void RecordPrintedLabel(string recipient, string address)
    {
        PrintedRecipient = recipient;
        PrintedAddress = address;
        ShiftController.Instance?.SavePackedParcel();
    }

    public void RestoreShippingProgress(PlayerProgress.PackedParcelCheckpoint parcel)
    {
        UseExpress = parcel.useExpress;
        UseWard = parcel.useWard;

        if (!parcel.isWeighed)
            return;

        IsWeighed = true;
        TotalWeightGrams = PackedContentsWeight + BoxWeightGrams;
        PostagePrice = Mathf.CeilToInt(TotalWeightGrams / 1000f) * 4;

        IsSealed = parcel.isSealed;
        TapeProgress = IsSealed ? 1f : Mathf.Clamp01(parcel.tapeProgress);

        if (!IsSealed)
            return;

        PrintedRecipient = parcel.printedRecipient ?? "";
        PrintedAddress = parcel.printedAddress ?? "";

        if (!parcel.labelAttached ||
            string.IsNullOrWhiteSpace(parcel.labelRecipient) ||
            string.IsNullOrWhiteSpace(parcel.labelAddress))
        {
            return;
        }

        LabelAttached = true;
        LabelRecipient = parcel.labelRecipient;
        LabelAddress = parcel.labelAddress;
        ShipmentSent = parcel.shipmentSent;
    }

    public bool WeighParcel()
    {
        if (!HasActiveOrder || !PackingApproved || ShipmentSent)
            return false;

        TotalWeightGrams = PackedContentsWeight + BoxWeightGrams;
        PostagePrice = Mathf.CeilToInt(TotalWeightGrams / 1000f) * 4;

        IsWeighed = true;
        ShiftController.Instance?.SavePackedParcel();
        return true;
    }

    public bool SealParcel()
    {
        if (!HasActiveOrder || !PackingApproved ||
            !IsWeighed || ShipmentSent)
        {
            return false;
        }

        IsSealed = true;
        TapeProgress = 1f;
        ShiftController.Instance?.SavePackedParcel();
        return true;
    }

    public bool AttachLabel(string recipient, string address)
    {
        if (!HasActiveOrder || !PackingApproved ||
            !IsWeighed || !IsSealed ||
            LabelAttached || ShipmentSent)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(address))
        {
            return false;
        }

        LabelRecipient = recipient;
        LabelAddress = address;
        LabelAttached = true;
        ShiftController.Instance?.SavePackedParcel();
        return true;
    }

    public bool TrySendParcel()
    {
        if (!CanSend)
            return false;

        ShipmentSent = true;
        ShiftController.Instance?.SavePackedParcel();
        return true;
    }

    public bool GiveReceipt()
    {
        if (!HasActiveOrder || !ShipmentSent || ReceiptGiven)
            return false;

        ReceiptGiven = true;
        return true;
    }

    public void ClearOrder()
    {
        ResetServices();
        HasActiveOrder = false;
        CustomerName = "";
        Request = "";
        Recipient = "";
        Address = "";
        Budget = 0;

        BoxName = "";
        BoxSize = 0;
        BoxPrice = 0;
        BoxWeightGrams = 0;

        ClearPackingApproval();
        CurrentOrder = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}