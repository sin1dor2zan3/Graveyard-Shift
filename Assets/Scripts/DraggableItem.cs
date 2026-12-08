using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public class DraggableItem : MonoBehaviour
{

    [SerializeField] private ItemDefinition definition;

    public ItemDefinition Definition => definition;
    [SerializeField] private PackingGrid packingGrid;
    [SerializeField, Min(1)] private int width = 1;
    [SerializeField, Min(1)] private int height = 1;

    [Header("Artwork")]
    [Tooltip("Assign a SpriteRenderer on a direct child named Artwork.")]
    [SerializeField] private SpriteRenderer artwork;
    [SerializeField, Range(0.1f, 1f)] private float artworkFill = 0.92f;

    [Header("Placement Preview")]
    [SerializeField]
    private Color validColor =
        new Color(0.45f, 0.9f, 0.65f, 1f);

    [SerializeField]
    private Color invalidColor =
        new Color(1f, 0.45f, 0.45f, 1f);

    [Header("Drag Outline")]
    [SerializeField] private Material outlineMaterial;
    [SerializeField, Min(0.001f)] private float outlineWidth = 0.035f;

    private MaterialPropertyBlock outlineProperties;

    private SpriteRenderer[] outlineCopies;

    private float appliedCellSize = 1f;
    private bool lockedForShipment;
    private bool cushionedPlacement;

    public int Width => width;
    public int Height => height;
    public bool CanRotate =>
    width != height ||
    (definition != null && definition.isLShaped);

    public bool OccupiesCell(int x, int y)
    {
        if (x < 0 || y < 0 || x >= width || y >= height)
            return false;

        if (definition == null || !definition.isLShaped)
            return true;

        // Map rotated coordinates back to the original footprint.
        int originalX;
        int originalY;

        switch (quarterTurns)
        {
            case 1:
                originalX = y;
                originalY = startingHeight - 1 - x;
                break;
            case 2:
                originalX = startingWidth - 1 - x;
                originalY = startingHeight - 1 - y;
                break;
            case 3:
                originalX = startingWidth - 1 - y;
                originalY = x;
                break;
            default:
                originalX = x;
                originalY = y;
                break;
        }

        if (definition.lShapeTopRight)
        {
            return originalX == startingWidth - 1 ||
                   originalY == startingHeight - 1;
        }

        return originalX == 0 || originalY == 0;
    }
    public static DraggableItem SelectedItem { get; private set; }

    private static DraggableItem heldItem;

    private Camera mainCamera;
    private BoxCollider2D itemCollider;
    private SpriteRenderer spriteRenderer;

    private bool isDragging;
    private bool usingTouch;
    private Vector3 grabOffset;
    private Vector3 positionBeforeDrag;

    private int turnsBeforeDrag;
    private int quarterTurns;
    private int originalSortingOrder;
    private int startingWidth;
    private int startingHeight;
    private Color originalColor;

    public void AssignGrid(PackingGrid grid)
    {
        packingGrid = grid;
        SetOrientation(quarterTurns);
    }
    private void Awake()
    {
        if (definition != null)
        {
            width = Mathf.Max(1, definition.width);
            height = Mathf.Max(1, definition.height);

            if (artwork != null)
                artwork.sprite = definition.intactSprite;
        }
        mainCamera = Camera.main;
        itemCollider = GetComponent<BoxCollider2D>();
        SpriteRenderer placeholder = GetComponent<SpriteRenderer>();
        bool validArtwork = artwork != null && artwork.sprite != null &&
            artwork.transform.parent == transform;

        if (!validArtwork && artwork != null)
        {
            Debug.LogWarning("Artwork needs a sprite and must be a direct child of the item.", this);
            artwork = null;
        }

        spriteRenderer = validArtwork ? artwork : placeholder;
        if (validArtwork && placeholder != null)
            placeholder.enabled = false;

        startingWidth = width;
        startingHeight = height;

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    private void OnEnable()
    {
        cushionedPlacement = false;
        SetOrientation(0);
        RestoreColor();
    }

    private void Update()
    {
        if (lockedForShipment)
            return;
        if (packingGrid != null && !Mathf.Approximately(appliedCellSize, packingGrid.CellSize))
        {
            SetOrientation(quarterTurns);
        }
        if (OrderPopupController.IsOpen)
        {
            if (isDragging)
                CancelDrag();

            return;
        }

        if (PauseMenu.IsPaused)
            return;

        if (mainCamera == null)
            return;

        if (!isDragging)
        {
            if (Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                TryBeginDrag(
                    Touchscreen.current.primaryTouch.position.ReadValue(),
                    true
                );
            }
            else if (Mouse.current != null &&
                     Mouse.current.leftButton.wasPressedThisFrame)
            {
                TryBeginDrag(Mouse.current.position.ReadValue(), false);
            }
        }

        if (!isDragging)
            return;

        Vector2 screenPosition;
        bool pressed;

        if (usingTouch)
        {
            if (Touchscreen.current == null)
            {
                CancelDrag();
                return;
            }

            var touch = Touchscreen.current.primaryTouch;
            screenPosition = touch.position.ReadValue();
            pressed = touch.press.isPressed;

            if (touch.phase.ReadValue() ==
                UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                CancelDrag();
                return;
            }
        }
        else
        {
            if (Mouse.current == null)
            {
                CancelDrag();
                return;
            }

            screenPosition = Mouse.current.position.ReadValue();
            pressed = Mouse.current.leftButton.isPressed;
        }

        if (!usingTouch &&
            Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame &&
            CanRotate)
        {
            SetOrientation(quarterTurns + 1);
            grabOffset = new Vector3(-grabOffset.y, grabOffset.x, 0f);
        }

        transform.position = ScreenToWorld(screenPosition) + grabOffset;

        if (spriteRenderer != null)
        {
            bool fits = packingGrid != null &&
                packingGrid.CanPlace(this, transform.position);

            spriteRenderer.color = originalColor;
            ShowOutline(fits ? validColor : invalidColor);
        }

        if (!pressed)
            FinishDrag();
    }

    private Vector3 ScreenToWorld(Vector2 screenPosition)
    {
        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(
            new Vector3(
                screenPosition.x,
                screenPosition.y,
                -mainCamera.transform.position.z
            )
        );

        worldPosition.z = 0f;
        return worldPosition;
    }

    private bool IsOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
            return false;

        var pointer = new PointerEventData(EventSystem.current);
        pointer.position = screenPosition;

        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, results);

        return results.Count > 0;
    }

    private void TryBeginDrag(Vector2 screenPosition, bool touchInput)
    {
        if (heldItem != null || IsOverUI(screenPosition))
            return;

        Vector3 worldPosition = ScreenToWorld(screenPosition);

        if (!itemCollider.OverlapPoint(worldPosition))
            return;

        // Ignore the empty part of an L-shaped footprint.
        if (definition != null && definition.isLShaped)
        {
            float cellSize = packingGrid != null
                ? packingGrid.CellSize
                : 1f;

            Vector3 relative =
                (worldPosition - transform.position) / cellSize;
            int cellX = Mathf.FloorToInt(relative.x + width / 2f);
            int cellY = Mathf.FloorToInt(relative.y + height / 2f);

            if (!OccupiesCell(cellX, cellY))
                return;
        }

        heldItem = this;
        SelectedItem = this;
        isDragging = true;
        usingTouch = touchInput;
        GameSFX.Instance?.ItemPickedUp(definition?.pickupSound, cushionedPlacement);

        if (definition != null && definition.pickupMoteTint.a > 0f && packingGrid != null && packingGrid.SnapSparkle != null)
        {
            StartCoroutine(PlayPickupMotes(packingGrid.SnapSparkle, definition.pickupMoteTint));
        }

        positionBeforeDrag = transform.position;
        turnsBeforeDrag = quarterTurns;
        grabOffset = transform.position - worldPosition;

        if (spriteRenderer != null)
        {
            originalSortingOrder = spriteRenderer.sortingOrder;
            spriteRenderer.sortingOrder = 10;
        }
        if (definition != null && definition.playPickupGlint &&
            spriteRenderer != null && packingGrid != null &&
            packingGrid.SnapSparkle != null)
        {
            StartCoroutine(PlayPickupGlint(packingGrid.SnapSparkle));
        }
    }

    private IEnumerator PlayPickupGlint(Sprite sprite)
    {
        const float duration = 0.26f;

        var glintObject = new GameObject("Pickup Glint");
        glintObject.layer = gameObject.layer;

        SpriteRenderer glint = glintObject.AddComponent<SpriteRenderer>();
        glint.sprite = sprite;
        glint.sortingLayerID = spriteRenderer.sortingLayerID;
        glint.sortingOrder = spriteRenderer.sortingOrder + 1;

        float scale = 0.28f * packingGrid.CellSize / sprite.bounds.size.x;
        Destroy(glintObject, duration + 0.1f);

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            Bounds bounds = spriteRenderer.bounds;
            float flash = Mathf.Sin(t * Mathf.PI);

            glintObject.transform.position = bounds.center + new Vector3(
                Mathf.Lerp(-0.65f, 0.65f, t) * bounds.extents.x,
                0.25f * bounds.extents.y,
                0f
            );

            glintObject.transform.localScale =
                Vector3.one * (scale * Mathf.Lerp(0.5f, 1f, flash));
            glint.color = new Color(1f, 0.98f, 0.9f, flash);

            yield return null;
        }

        Destroy(glintObject);
    }

    private IEnumerator PlayPickupMotes(Sprite sprite, Color tint)
    {
        const float duration = 0.5f;
        const int count = 3;

        Vector3 origin = spriteRenderer != null
            ? spriteRenderer.bounds.center + Vector3.up * (spriteRenderer.bounds.extents.y * 0.45f)
            : transform.position;

        float cellSize = packingGrid.CellSize;
        var motes = new SpriteRenderer[count];

        for (int i = 0; i < count; i++)
        {
            var mote = new GameObject("Pickup Mote");
            mote.layer = gameObject.layer;
            mote.transform.position = origin;

            SpriteRenderer renderer = mote.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;

            if (spriteRenderer != null)
            {
                renderer.sortingLayerID = spriteRenderer.sortingLayerID;
                renderer.sortingOrder = 11;
            }

            motes[i] = renderer;
            Destroy(mote, duration + 0.1f);
        }

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;

            for (int i = 0; i < count; i++)
            {
                if (definition.pinPickupMotesToArtwork && spriteRenderer != null)
                {
                    Bounds bounds = spriteRenderer.bounds;
                    float sideOnChart = i - 1f;
                    float heightOnChart = i == 1 ? 0.42f : -0.18f;
                    float twinkleTime = Mathf.Clamp01((t - i * 0.18f) / 0.58f);
                    float brightness = Mathf.Sin(twinkleTime * Mathf.PI);

                    motes[i].transform.position = bounds.center + new Vector3(
                        sideOnChart * bounds.extents.x * 0.55f,
                        heightOnChart * bounds.extents.y,
                        0f
                    );

                    float starSize = 0.19f * cellSize / sprite.bounds.size.x;
                    motes[i].transform.localScale =
                        Vector3.one * (starSize * Mathf.Lerp(0.5f, 1f, brightness));
                    motes[i].color = new Color(tint.r, tint.g, tint.b, tint.a * brightness);

                    continue;
                }
                float side = i - 1f;
                float curl = Mathf.Sin(t * Mathf.PI) * 0.09f;
                motes[i].transform.position = origin + new Vector3(
                    side * (0.12f + t * 0.10f) + curl,
                    t * (0.32f + i * 0.07f),
                    0f
                ) * cellSize;

                float size = (0.10f + i * 0.025f) * cellSize / sprite.bounds.size.x;
                motes[i].transform.localScale = Vector3.one * size;
                motes[i].color = new Color(tint.r, tint.g, tint.b, tint.a * (1f - t));
            }

            yield return null;
        }

        foreach (SpriteRenderer mote in motes)
            Destroy(mote.gameObject);
    }
    public PlayerProgress.PackingGiftCheckpoint CapturePackingPlacement()
    {

        return new PlayerProgress.PackingGiftCheckpoint
        {
            position = isDragging ? positionBeforeDrag : transform.position,
            quarterTurns = isDragging ? turnsBeforeDrag : quarterTurns,
            isPacked = packingGrid.IsPacked(this),
            cushionedPlacement = cushionedPlacement
        };
    }

    public bool RestorePackingPlacement(PlayerProgress.PackingGiftCheckpoint saved)
    {
        if (saved == null || saved.quarterTurns < 0 || saved.quarterTurns > 3)
            return false;

        SetOrientation(saved.quarterTurns);
        transform.position = saved.position;

        if (!saved.isPacked)
            return true;

        if (!packingGrid.TryPlace(this, saved.position, out Vector3 snapped))
            return false;

        transform.position = snapped;
        cushionedPlacement = saved.cushionedPlacement;
        return true;
    }

    public void RotateSelected()
    {
        if (lockedForShipment)
            return;

        if (OrderPopupController.IsOpen)
            return;

        if (PauseMenu.IsPaused || !isActiveAndEnabled || heldItem != null || !CanRotate)
            return;

        int oldTurns = quarterTurns;

        bool wasPacked = packingGrid != null &&
            packingGrid.IsPacked(this);

        SetOrientation(quarterTurns + 1);

        if (!wasPacked)
        {
            packingGrid?.NotifyLayoutChanged();
            return;
        }

        if (packingGrid.TryPlace(
            this,
            transform.position,
            out Vector3 snappedPosition))
        {
            transform.position = snappedPosition;
            packingGrid.NotifyLayoutChanged();
        }
        else
        {
            SetOrientation(oldTurns);
        }
    }

    private void SetOrientation(int turns)
    {
        float cellSize = packingGrid != null ? packingGrid.CellSize : 1f;

        appliedCellSize = cellSize;
        quarterTurns = (turns % 4 + 4) % 4;
        bool sideways = quarterTurns % 2 == 1;
        width = sideways ? startingHeight : startingWidth;
        height = sideways ? startingWidth : startingHeight;

        transform.localRotation = Quaternion.identity;
        itemCollider.offset = Vector2.zero;

        if (artwork == null)
        {
            transform.localScale = new Vector3(
                width * cellSize,
                height * cellSize,
                1f
            );

            itemCollider.size = Vector2.one;
            return;
        }

        // Artwork and collider already receive the cell-size adjustment.
        transform.localScale = Vector3.one;

        itemCollider.size = new Vector2(
            width * cellSize,
            height * cellSize
        );

        Bounds bounds = artwork.sprite.bounds;
        if (bounds.size.x <= 0f || bounds.size.y <= 0f)
            return;

        float fit = Mathf.Min(
            startingWidth / bounds.size.x,
            startingHeight / bounds.size.y
        ) * artworkFill * cellSize;
        Quaternion rotation = Quaternion.Euler(0f, 0f, quarterTurns * 90f);
        artwork.transform.localRotation = rotation;
        artwork.transform.localScale = new Vector3(fit, fit, 1f);
        Vector3 center = bounds.center;
        center.z = 0f;
        artwork.transform.localPosition = -(rotation * (center * fit));
    }

    private void FinishDrag()
    {
        bool landingOnCushion = packingGrid != null && packingGrid.HasCushioningUnderDrop(this, transform.position);
        if (packingGrid != null &&
            packingGrid.TryPlace(
                this,
                transform.position,
                out Vector3 snappedPosition))
        {
            transform.position = snappedPosition;
            packingGrid.PlaySnapPulse(snappedPosition, spriteRenderer, definition != null && definition.playPlacementRing);
            cushionedPlacement = landingOnCushion ||
                (cushionedPlacement &&
                 (snappedPosition - positionBeforeDrag).sqrMagnitude < 0.0001f);

            if (definition != null)
            {
                GameSFX.Instance?.ItemPlaced(
                    definition.placementSound, definition.placementGain, cushionedPlacement);
            }
        }
        else
        {
            RestorePreviousPlacement();
        }

        EndDrag();
        packingGrid?.NotifyLayoutChanged();
    }

    private void RestorePreviousPlacement()
    {
        SetOrientation(turnsBeforeDrag);
        transform.position = positionBeforeDrag;
    }

    public void LockForShipment()
    {
        if (isDragging)
            CancelDrag();

        lockedForShipment = true;
        RestoreColor();
    }

    public void ShowDamagedArtwork()
    {
        if (definition == null || definition.damagedSprite == null)
            return;

        if (spriteRenderer != null)
            spriteRenderer.sprite = definition.damagedSprite;

        SetOrientation(quarterTurns);
        RestoreColor();
        packingGrid?.PlayDamageBurst(transform.position, spriteRenderer, definition.damageBurstTint);
        GameSFX.Instance?.ItemBreak();
    }

    private void ShowOutline(Color color)
    {
        if (spriteRenderer == null || outlineMaterial == null)
            return;

        if (outlineProperties == null)
            outlineProperties = new MaterialPropertyBlock();

        outlineProperties.SetColor("_Color", color);


        if (outlineCopies == null)
        {
            outlineCopies = new SpriteRenderer[8];

            for (int i = 0; i < outlineCopies.Length; i++)
            {
                GameObject copy = new GameObject("DragOutline");
                copy.transform.SetParent(spriteRenderer.transform, false);

                SpriteRenderer renderer =
                    copy.AddComponent<SpriteRenderer>();

                renderer.sharedMaterial = outlineMaterial;
                outlineCopies[i] = renderer;
            }
        }

        for (int i = 0; i < outlineCopies.Length; i++)
        {
            SpriteRenderer copy = outlineCopies[i];

            float angle = i * Mathf.PI / 4f;

            Vector3 worldOffset = new Vector3(
                Mathf.Cos(angle),
                Mathf.Sin(angle),
                0f
            ) * outlineWidth;

            // Convert the offset so outline thickness stays consistent
            // when the artwork is scaled or rotated.
            copy.transform.localPosition =
                spriteRenderer.transform.InverseTransformVector(worldOffset);

            copy.sprite = spriteRenderer.sprite;
            copy.flipX = spriteRenderer.flipX;
            copy.flipY = spriteRenderer.flipY;
            copy.color = Color.white;
            copy.SetPropertyBlock(outlineProperties);
            copy.sortingLayerID = spriteRenderer.sortingLayerID;
            copy.sortingOrder = spriteRenderer.sortingOrder - 1;
            copy.maskInteraction = spriteRenderer.maskInteraction;
            copy.enabled = true;
        }
    }

    private void HideOutline()
    {
        if (outlineCopies == null)
            return;

        foreach (SpriteRenderer copy in outlineCopies)
        {
            if (copy != null)
                copy.enabled = false;
        }
    }
    private void RestoreColor()
    {
        HideOutline();

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    private void EndDrag()
    {
        isDragging = false;

        if (heldItem == this)
            heldItem = null;

        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = originalSortingOrder;

        RestoreColor();
    }

    private void CancelDrag()
    {
        RestorePreviousPlacement();
        EndDrag();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && isDragging)
            CancelDrag();
    }

    private void OnDisable()
    {
        if (isDragging)
            CancelDrag();

        if (SelectedItem == this)
            SelectedItem = null;

        RestoreColor();

        if (packingGrid != null)
            packingGrid.RemoveItem(this);
    }
}