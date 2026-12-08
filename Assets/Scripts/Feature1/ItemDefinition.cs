using UnityEngine;

[CreateAssetMenu(
    fileName = "NewItem",
    menuName = "Graveyard Shift/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [Header("Identity")]
    public string itemName;

    [Header("Artwork")]
    public Sprite intactSprite;
    public Sprite damagedSprite;

    [Header("Packing")]
    [Min(1)] public int width = 1;
    [Min(1)] public int height = 1;
    [Tooltip("Enable for a left-and-bottom-edge L footprint.")]
    public bool isLShaped;
    [Min(0)] public int weightGrams = 100;
    [Tooltip("Use top and right edges for this L-shaped item.")]
    public bool lShapeTopRight;

    [Header("Protection")]
    public bool isFragile;
    public Color damageBurstTint = Color.white;

    [Header("Pickup VFX")]
    public Color pickupMoteTint = Color.clear;
    public bool pinPickupMotesToArtwork;
    public bool playPickupGlint;

    [Header("Placement VFX")]
    public bool playPlacementRing;

    [Header("Item Audio")]
    public AudioClip placementSound;
    public AudioClip pickupSound;
    [Range(0f, 2f)] public float placementGain = 1f;

    [System.Serializable]
    public class StationSound
    {
        public AudioClip clip;
        [Min(0f)] public float firstDelay = 0.5f;
        [Tooltip("0 loops the clip. A positive value sets seconds between starts.")]
        [Min(0f)] public float repeatInterval;
        [Range(0f, 1f)] public float volume = 0.7f;
    }

    public StationSound packingRoomSound = new StationSound();
    public StationSound shippingRoomSound = new StationSound();
}