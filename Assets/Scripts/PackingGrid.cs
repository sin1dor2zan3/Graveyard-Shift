using UnityEngine;
using System.Collections;

public class PackingGrid : MonoBehaviour
{
    private int gridSize = 5;
    private DraggableItem[,] occupiedCells =
        new DraggableItem[5, 5];

    public float CellSize => gridSize == 6 ? 5f / 6f : 1f;
    private float WorldSize => gridSize * CellSize;
    public event System.Action LayoutChanged;

    public void NotifyLayoutChanged()
    {
        LayoutChanged?.Invoke();
    }
    [SerializeField] private Sprite snapSparkle;
    public Sprite SnapSparkle => snapSparkle;

    public void PlaySnapPulse(
        Vector3 position, SpriteRenderer itemRenderer, bool isSealRing = false)
    {
        if (snapSparkle == null || !isActiveAndEnabled)
            return;

        StartCoroutine(AnimateSnapPulse(
            position, itemRenderer, new Color(1f, 0.88f, 0.62f), false, isSealRing));
    }

    public void PlayDamageBurst(Vector3 position, SpriteRenderer itemRenderer, Color tint)
    {
        if (snapSparkle == null || !isActiveAndEnabled)
            return;

        StartCoroutine(AnimateSnapPulse(position, itemRenderer, tint, true));
    }
    private IEnumerator AnimateSnapPulse(
        Vector3 position, SpriteRenderer itemRenderer, Color tint,
        bool isDamage, bool isSealRing = false)
    {
        int count = isSealRing ? 12 : 6;
        float duration = isSealRing ? 0.52f : (isDamage ? 0.48f : 0.38f);

        Vector3 extents = itemRenderer != null
            ? itemRenderer.bounds.extents
            : Vector3.one * (0.5f * CellSize);

        float radiusX = Mathf.Max(extents.x, 0.35f * CellSize);
        float radiusY = Mathf.Max(extents.y, 0.35f * CellSize);
        float spriteWidth = snapSparkle.bounds.size.x;

        var sparkles = new SpriteRenderer[count];
        var offsets = new Vector3[count];
        var sizes = new float[count];

        for (int i = 0; i < count; i++)
        {
            float angle = (i * (360f / count) + 15f) * Mathf.Deg2Rad;
            offsets[i] = new Vector3(
                Mathf.Cos(angle) * radiusX,
                Mathf.Sin(angle) * radiusY,
                0f
            );

            var sparkleObject = new GameObject("Snap Sparkle");
            sparkleObject.layer = gameObject.layer;
            sparkleObject.transform.rotation = Quaternion.Euler(0f, 0f, i * 18f);

            SpriteRenderer sparkle = sparkleObject.AddComponent<SpriteRenderer>();
            sparkle.sprite = snapSparkle;

            if (itemRenderer != null)
            {
                sparkle.sortingLayerID = itemRenderer.sortingLayerID;
                sparkle.sortingOrder = itemRenderer.sortingOrder + 1;
            }

            sparkles[i] = sparkle;
            sizes[i] = (isSealRing ? 0.13f : (i % 2 == 0 ? 0.24f : 0.16f)) * CellSize / spriteWidth; Destroy(sparkleObject, duration + 0.1f);
        }

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float spread = isSealRing ? Mathf.SmoothStep(1.10f, 1.55f, t) : (isDamage ? Mathf.Lerp(0.35f, 1.85f, Mathf.Sqrt(t)) : Mathf.SmoothStep(0.85f, 1.5f, t));
            float pop = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(t / 0.25f));
            float alpha = 1f - Mathf.InverseLerp(0.2f, 1f, t);

            for (int i = 0; i < count; i++)
            {
                Transform star = sparkles[i].transform;
                star.position = position + offsets[i] * spread;
                Vector3 shape = isDamage ? new Vector3(1.1f, 0.35f, 1f) : Vector3.one;
                star.localScale = shape * (sizes[i] * pop);
                sparkles[i].color = new Color(tint.r, tint.g, tint.b, alpha);
            }

            yield return null;
        }

        foreach (SpriteRenderer sparkle in sparkles)
            Destroy(sparkle.gameObject);
    }

    public void SetBoxSize(int newSize)
    {
        gridSize = Mathf.Clamp(newSize, 3, 6);
        occupiedCells = new DraggableItem[gridSize, gridSize];

        transform.localScale = new Vector3(WorldSize, WorldSize, 1f);
        RebuildGridLines();
    }
    public DraggableItem GetItemAt(Vector2Int cell)
    {
        if (cell.x < 0 || cell.x >= gridSize ||
            cell.y < 0 || cell.y >= gridSize)
        {
            return null;
        }

        return occupiedCells[cell.x, cell.y];
    }

    private void RebuildGridLines()
    {
        Transform oldLines = transform.Find("GridLines");

        if (oldLines != null)
        {
            oldLines.gameObject.SetActive(false);
            Destroy(oldLines.gameObject);
        }

        GameObject lines = new GameObject("GridLines");
        lines.transform.SetParent(transform, false);
        lines.SetActive(showGridLines);

        SpriteRenderer boxRenderer = GetComponent<SpriteRenderer>();

        if (boxRenderer == null || boxRenderer.sprite == null)
            return;

        for (int i = 1; i < gridSize; i++)
        {
            float position = -0.5f + (float)i / gridSize;
            float thickness = 0.03f / gridSize;

            CreateLine(
                lines.transform,
                boxRenderer,
                new Vector3(position, 0f, 0f),
                new Vector3(thickness, 1f, 1f)
            );

            CreateLine(
                lines.transform,
                boxRenderer,
                new Vector3(0f, position, 0f),
                new Vector3(1f, thickness, 1f)
            );
        }
    }

    private void CreateLine(
        Transform parent,
        SpriteRenderer boxRenderer,
        Vector3 position,
        Vector3 scale)
    {
        GameObject line = new GameObject("GridLine");
        line.transform.SetParent(parent, false);
        line.transform.localPosition = position;
        line.transform.localScale = scale;

        SpriteRenderer renderer = line.AddComponent<SpriteRenderer>();
        renderer.sprite = boxRenderer.sprite;
        renderer.color = new Color(0.42f, 0.29f, 0.17f, 1f);
        renderer.sortingLayerID = boxRenderer.sortingLayerID;
        renderer.sortingLayerID = boxArtwork != null
            ? boxArtwork.sortingLayerID
            : boxRenderer.sortingLayerID;

        renderer.sortingOrder = boxArtwork != null
            ? boxArtwork.sortingOrder + 1
            : boxRenderer.sortingOrder + 1;
    }

    private Vector2Int GetOrigin(DraggableItem item, Vector3 position)
    {
        float left = transform.position.x - WorldSize / 2f;
        float bottom = transform.position.y - WorldSize / 2f;

        return new Vector2Int(
            Mathf.RoundToInt(
                (position.x - left) / CellSize - item.Width / 2f),
            Mathf.RoundToInt(
                (position.y - bottom) / CellSize - item.Height / 2f)
        );
    }

    public bool CanPlace(DraggableItem item, Vector3 position)
    {
        if (!isActiveAndEnabled || item == null)
            return false;

        Vector2Int origin = GetOrigin(item, position);

        if (origin.x < 0 || origin.y < 0 ||
            origin.x + item.Width > gridSize ||
            origin.y + item.Height > gridSize)
        {
            return false;
        }

        for (int x = origin.x; x < origin.x + item.Width; x++)
        {
            for (int y = origin.y; y < origin.y + item.Height; y++)
            {
                if (!item.OccupiesCell(x - origin.x, y - origin.y))
                    continue;
                DraggableItem occupant = occupiedCells[x, y];

                if (occupant != null && occupant != item)
                    return false;
            }
        }

        return true;
    }
    public bool HasCushioningUnderDrop(DraggableItem item, Vector3 position)
    {
        if (!CanPlace(item, position))
            return false;

        PackingPeanuts peanuts = GetComponent<PackingPeanuts>();
        if (peanuts == null)
            return false;

        Vector2Int origin = GetOrigin(item, position);

        for (int x = 0; x < item.Width; x++)
        {
            for (int y = 0; y < item.Height; y++)
            {
                if (item.OccupiesCell(x, y) &&
                    peanuts.HasCushioning(origin + new Vector2Int(x, y)))
                {
                    return true;
                }
            }
        }

        return false;
    }
    public bool TryPlace(
        DraggableItem item,
        Vector3 dropPosition,
        out Vector3 snappedPosition)
    {
        snappedPosition = dropPosition;

        if (!CanPlace(item, dropPosition))
            return false;

        Vector2Int origin = GetOrigin(item, dropPosition);
        RemoveItem(item);

        for (int x = origin.x; x < origin.x + item.Width; x++)
        {
            for (int y = origin.y; y < origin.y + item.Height; y++)
            {
                if (item.OccupiesCell(x - origin.x, y - origin.y))
                    occupiedCells[x, y] = item;
            }
        }

        float left = transform.position.x - WorldSize / 2f;
        float bottom = transform.position.y - WorldSize / 2f;

        snappedPosition = new Vector3(
            left + (origin.x + item.Width / 2f) * CellSize,
            bottom + (origin.y + item.Height / 2f) * CellSize,
            0f
        );

        return true;
    }

    public void RemoveItem(DraggableItem item)
    {
        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                if (occupiedCells[x, y] == item)
                    occupiedCells[x, y] = null;
            }
        }
    }

    public bool IsPacked(DraggableItem item)
    {
        if (!isActiveAndEnabled || item == null)
            return false;

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                if (occupiedCells[x, y] == item)
                    return true;
            }
        }

        return false;
    }

    public bool AreNeighbors(
        DraggableItem first,
        DraggableItem second)
    {
        if (first == null || second == null || first == second)
            return false;

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                if (occupiedCells[x, y] != first)
                    continue;

                if (CellContains(x - 1, y, second) ||
                    CellContains(x + 1, y, second) ||
                    CellContains(x, y - 1, second) ||
                    CellContains(x, y + 1, second))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool CellContains(int x, int y, DraggableItem item)
    {
        if (x < 0 || x >= gridSize || y < 0 || y >= gridSize)
            return false;

        return occupiedCells[x, y] == item;
    }

    public int GridSize => gridSize;

    public bool TryGetEmptyCell(
    Vector3 worldPosition,
    out Vector2Int cell)
    {
        float left = transform.position.x - WorldSize / 2f;
        float bottom = transform.position.y - WorldSize / 2f;

        cell = new Vector2Int(
            Mathf.FloorToInt((worldPosition.x - left) / CellSize),
            Mathf.FloorToInt((worldPosition.y - bottom) / CellSize)
        );

        if (!isActiveAndEnabled ||
            cell.x < 0 || cell.x >= gridSize ||
            cell.y < 0 || cell.y >= gridSize)
        {
            return false;
        }

        return occupiedCells[cell.x, cell.y] == null;
    }

    public Vector3 GetCellCenter(Vector2Int cell)
    {
        return new Vector3(
            transform.position.x - WorldSize / 2f
                + (cell.x + 0.5f) * CellSize,
            transform.position.y - WorldSize / 2f
                + (cell.y + 0.5f) * CellSize,
            0f
        );
    }

    public bool IsCellOccupied(Vector2Int cell)
    {
        if (cell.x < 0 || cell.x >= gridSize ||
            cell.y < 0 || cell.y >= gridSize)
        {
            return true;
        }

        return occupiedCells[cell.x, cell.y] != null;
    }
    [SerializeField] private SpriteRenderer boxArtwork;

    private bool showGridLines;

    private void Awake()
    {
        showGridLines = PlayerPrefs.GetInt("ShowPackingGrid", 0) == 1;
    }

    public void SetGridLines(bool visible)
    {
        showGridLines = visible;

        PlayerPrefs.SetInt("ShowPackingGrid", visible ? 1 : 0);
        PlayerPrefs.Save();

        Transform lines = transform.Find("GridLines");

        if (lines != null)
            lines.gameObject.SetActive(visible);
    }

    public void ToggleGridLines()
    {
        SetGridLines(!showGridLines);
    }
}