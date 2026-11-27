using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Block : MonoBehaviour
{
    public List<BlockData> blockData = new List<BlockData>();
    private bool isRotating = false;
    private Collider blockCollider;

    void Start()
    {

          Debug.Log($"[Block.Start] '{name}' blockData.Count={blockData.Count}, " +
              $"parts: " + string.Join(", ", blockData.ConvertAll(b => b == null ? "NULL_ENTRY" : (b.part == null ? "NULL_PART" : b.part.name))));
        blockCollider = GetComponent<Collider>();

        // Diagnostic: verify blockData is populated
        if (blockData == null || blockData.Count == 0)
        {
            Debug.LogError($"[Block.Start] blockData is EMPTY on '{name}'! " +
                           "Prefab was not set up with parts in the Inspector.");
        }
        else
        {
            for (int i = 0; i < blockData.Count; i++)
            {
                if (blockData[i] == null)
                    Debug.LogError($"[Block.Start] blockData[{i}] is null on '{name}'");
                else if (blockData[i].part == null)
                    Debug.LogError($"[Block.Start] blockData[{i}].part is null on '{name}'");
            }
        }

        GridManager.Instance.RegisterBlock(this);

        // Apply colors AFTER Start so the prefab's serialized colors are used
        ApplyColorsToParts("Start");
    }

    /// <summary>
    /// Applies the material corresponding to each part's color onto its MeshRenderer.
    /// Must be called after blockData colors are changed externally so visuals match data.
    /// </summary>
public void ApplyColorsToParts(string caller = "")
{
    if (blockData == null || blockData.Count == 0)
    {
        Debug.LogError($"[Block.ApplyColorsToParts:{caller}] blockData is empty on '{name}'");
        return;
    }

    // Fallback: if any part is null or points outside this block's hierarchy,
    // try to find it by child name
    for (int i = 0; i < blockData.Count; i++)
    {
        var item = blockData[i];
        if (item == null)
        {
            Debug.LogError($"[Block.ApplyColorsToParts:{caller}] blockData[{i}] is null on '{name}'");
            continue;
        }

        // If part is null OR not a child of this Block, try to find by name
        if (item.part == null || !item.part.transform.IsChildOf(transform))
        {
            string expectedName = (i + 1).ToString(); // parts are named "1", "2", "3", "4"
            Transform child = transform.Find(expectedName);
            if (child != null)
            {
                item.part = child.gameObject;
                Debug.Log($"[Block.ApplyColorsToParts:{caller}] Re-linked part[{i}] to child '{expectedName}' on '{name}'");
            }
            else
            {
                Debug.LogError($"[Block.ApplyColorsToParts:{caller}] Could not find child '{expectedName}' on '{name}'");
                continue;
            }
        }

        var mr = item.part.GetComponent<MeshRenderer>() ?? item.part.GetComponentInChildren<MeshRenderer>();
        if (mr == null)
        {
            Debug.LogError($"[Block.ApplyColorsToParts:{caller}] No MeshRenderer on '{item.part.name}' (child of '{name}')");
            continue;
        }

        var mat = GameScript.Instance.AssignMaterial(item.color);
        if (mat == null)
        {
            Debug.LogError($"[Block.ApplyColorsToParts:{caller}] AssignMaterial null for color {item.color}");
            continue;
        }

        mr.material = mat;
        Debug.Log($"[Block.ApplyColorsToParts:{caller}] Applied '{mat.name}' to part[{i}] '{item.part.name}' (color={item.color}) on '{name}'");
    }
}

    public void SetColliderActive(bool active)
    {
        if (blockCollider != null)
            blockCollider.enabled = active;
    }

    void Update()
    {
        GridManager.Instance.UpdateColorGrid(this);
    }

    private void OnMouseDown()
    {
        if (!isRotating)
        {
            LogNeighbourGrids();
            StartCoroutine(RotateBlock());
        }
    }

    private IEnumerator RotateBlock()
    {
        isRotating = true;

        float elapsed = 0f;
        Quaternion startRot = transform.rotation;
        Quaternion endRot = Quaternion.Euler(0, transform.eulerAngles.y + 90, 0);

        while (elapsed < 0.2f)
        {
            transform.rotation = Quaternion.Slerp(startRot, endRot, elapsed / 0.2f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.rotation = endRot;
        isRotating = false;

        GridManager.Instance.CheckForMatches();
    }

    public Vector2Int[] GetOccupiedGridPositions()
    {
        List<Vector2Int> occupiedPositions = new List<Vector2Int>();
        float cellSize = GridManager.Instance.cellSize;

        for (int i = 0; i < blockData.Count; i++)
        {
            var part = blockData[i].part;
            if (part == null) continue;

            Vector3 worldPos = part.transform.position;

            int x = Mathf.FloorToInt(worldPos.x / cellSize);
            int z = Mathf.FloorToInt(worldPos.z / cellSize);

            occupiedPositions.Add(new Vector2Int(x, z));
        }
        return occupiedPositions.ToArray();
    }

    public void LogNeighbourGrids()
    {
        Vector2Int[] occupied = GetOccupiedGridPositions();
        Dictionary<Vector2Int, ColorType> grid = GridManager.Instance.GetColorGrid();

        foreach (var pos in occupied)
        {
            Debug.Log($"🟩 Block part: {pos}");

            Vector2Int[] directions = new Vector2Int[]
            {
                Vector2Int.up,
                Vector2Int.down,
                Vector2Int.left,
                Vector2Int.right
            };

            foreach (var dir in directions)
            {
                Vector2Int neighborPos = pos + dir;
                if (grid.TryGetValue(neighborPos, out ColorType color))
                {
                    Debug.Log($" {name} 🔸 Neighbor exists → Pos: {neighborPos}, Color: {color}");
                }
                else
                {
                    Debug.Log($"{name} Neighbor empty → Pos: {neighborPos}");
                }
            }
        }
    }
}

[Serializable]
public class BlockData
{
    public ColorType color;
    public GameObject part;

    public BlockData(ColorType color, GameObject part)
    {
        this.color = color;
        this.part = part;
    }
}

public enum ColorType
{
    Red,
    Green,
    Blue,
    Yellow,
    Purple,
    Orange
}