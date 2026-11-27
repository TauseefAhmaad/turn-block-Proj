using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance;
    public int width = 5;
    public int height = 5;
    public float cellSize = 1f;

    private Dictionary<Vector2Int, ColorType> colorGrid = new Dictionary<Vector2Int, ColorType>();
    public List<Block> allBlocks = new List<Block>();

    public bool isMatchProcessing = false;
    private bool isMoving = false;
    private bool isSpawning = false;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void RegisterBlock(Block block)
    {
        if (!allBlocks.Contains(block))
            allBlocks.Add(block);
        UpdateColorGridFromAll();
    }

    void Update()
    {
        if (!isMatchProcessing && !isMoving && !isSpawning)
        {
            StartCoroutine(SpawnIfEmptyBlockExists());
        }

        if (!isMatchProcessing)
            ApplyGravityToEmptyBlocks();
    }

    private IEnumerator SpawnIfEmptyBlockExists()
    {
        isSpawning = true;

        yield return new WaitForSeconds(0.1f); // small delay

        bool spawned = DebugTopTwoRowsSlidingBlocks();

        if (!spawned)
        {
            isSpawning = false;
            yield break;
        }

        yield return new WaitForSeconds(0.1f); // wait for spawn/animation to settle

        isSpawning = false;
    }

    public void UpdateColorGridFromAll()
    {
        colorGrid.Clear();
        foreach (var block in allBlocks)
        {
            if (block == null) continue;

            var positions = block.GetOccupiedGridPositions();
            for (int i = 0; i < positions.Length && i < block.blockData.Count; i++)
            {
                colorGrid[positions[i]] = block.blockData[i].color;
            }
        }
    }

    public void UpdateColorGrid(Block block)
    {
        if (block == null) return;

        foreach (var pos in block.GetOccupiedGridPositions())
        {
            if (colorGrid.ContainsKey(pos))
                colorGrid.Remove(pos);
        }

        var positions = block.GetOccupiedGridPositions();
        for (int i = 0; i < positions.Length && i < block.blockData.Count; i++)
        {
            colorGrid[positions[i]] = block.blockData[i].color;
        }
    }

    public void CheckForMatches()
    {
        // --- 1) Remove blocks that are already a single color ---
        List<Block> singleColorBlocks = new List<Block>();
        foreach (var block in allBlocks)
        {
            if (block != null && IsSingleColor(block))
                singleColorBlocks.Add(block);
        }

        foreach (var block in singleColorBlocks)
        {
            if (block == null || block.blockData.Count == 0) continue;

            Material matchMaterial = block.blockData[0].part.GetComponent<MeshRenderer>().material;

            Vector2Int collectPos = block.GetOccupiedGridPositions()[0];
            GameScript.Instance.Collected(matchMaterial, new Vector3(collectPos.x * cellSize, 0, collectPos.y * cellSize));
            GameScript.Instance.SpawnMatchParticle(new Vector3(collectPos.x * cellSize, 0, collectPos.y * cellSize));

            // Remove each part from the grid using its own position (FIX: previously always used index [0])
            var positions = block.GetOccupiedGridPositions();
            for (int i = 0; i < positions.Length && i < block.blockData.Count; i++)
            {
                if (colorGrid.ContainsKey(positions[i]))
                    colorGrid.Remove(positions[i]);

                if (block.blockData[i].part != null)
                    Destroy(block.blockData[i].part);
            }

            allBlocks.Remove(block);
            Destroy(block.gameObject);
        }

        // --- 2) 2x2 same-color match detection ---
        for (int x = 0; x < width - 1; x++)
        {
            for (int y = 0; y < height - 1; y++)
            {
                Vector2Int a = new Vector2Int(x, y);
                Vector2Int b = new Vector2Int(x + 1, y);
                Vector2Int c = new Vector2Int(x, y + 1);
                Vector2Int d = new Vector2Int(x + 1, y + 1);

                if (colorGrid.ContainsKey(a) && colorGrid.ContainsKey(b) &&
                    colorGrid.ContainsKey(c) && colorGrid.ContainsKey(d))
                {
                    ColorType ca = colorGrid[a];
                    ColorType cb = colorGrid[b];
                    ColorType cc = colorGrid[c];
                    ColorType cd = colorGrid[d];

                    if (!(ca == cb && cb == cc && cc == cd))
                        continue;

                    List<Vector2Int> matchPositions = new List<Vector2Int> { a, b, c, d };
                    HashSet<Block> involvedBlocks = new HashSet<Block>();

                    foreach (var block in allBlocks)
                    {
                        if (block == null) continue;

                        var occupiedPositions = block.GetOccupiedGridPositions();
                        foreach (var pos in occupiedPositions)
                        {
                            if (matchPositions.Contains(pos))
                            {
                                involvedBlocks.Add(block);
                                break;
                            }
                        }
                    }

                    if (involvedBlocks.Count != 2)
                        continue; // must be exactly 2 blocks

                    Debug.Log($"✅ MATCH FOUND between 2 blocks at {a}, {b}, {c}, {d}");

                    Material matchMaterial = null;
                    foreach (var block in involvedBlocks)
                    {
                        var positions = block.GetOccupiedGridPositions();
                        for (int i = 0; i < positions.Length && i < block.blockData.Count; i++)
                        {
                            if (matchPositions.Contains(positions[i]))
                            {
                                matchMaterial = block.blockData[i].part.GetComponent<MeshRenderer>().sharedMaterial;
                                break;
                            }
                        }
                        if (matchMaterial != null)
                            break;
                    }

                    GameScript.Instance.Collected(matchMaterial, new Vector3((a.x * cellSize) + 1, 0, (a.y * cellSize) + 1));
                    GameScript.Instance.SpawnMatchParticle(new Vector3((a.x * cellSize) + 1, 0, (a.y * cellSize) + 1));

                    foreach (var block in involvedBlocks)
                    {
                        for (int i = block.blockData.Count - 1; i >= 0; i--)
                        {
                            Vector2Int pos = block.GetOccupiedGridPositions()[i];
                            if (matchPositions.Contains(pos))
                            {
                                if (colorGrid.ContainsKey(pos))
                                    colorGrid.Remove(pos);

                                GameObject part = block.blockData[i].part;
                                block.blockData.RemoveAt(i);
                                if (part != null)
                                    Destroy(part);
                            }
                        }
                    }

                    UpdateColorGridFromAll();

                    Block[] blocks = new Block[2];
                    involvedBlocks.CopyTo(blocks);
                    isMatchProcessing = true;
                    StartCoroutine(MoveAndTransfer(blocks[0], blocks[1], 0.2f));
                }
            }
        }

        if (!isMatchProcessing)
            ApplyGravityToEmptyBlocks();
    }

    private IEnumerator MoveAndTransfer(Block blockA, Block blockB, float duration)
    {
        yield return new WaitForSeconds(0.3f);

        if (blockA == null || blockB == null) yield break;

        blockA.SetColliderActive(false);
        blockB.SetColliderActive(false);

        Vector3 startPos = blockB.transform.position;
        Vector3 targetPos = blockA.transform.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (blockB == null) yield break;
            blockB.transform.position = Vector3.Lerp(startPos, targetPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (blockB == null) yield break;

        blockB.transform.position = targetPos;

        List<BlockData> partsToMove = new List<BlockData>(blockB.blockData);
        foreach (var partData in partsToMove)
        {
            partData.part.transform.SetParent(blockA.transform);
            blockA.blockData.Add(partData);
        }

        blockB.blockData.Clear();
        allBlocks.Remove(blockB);
        Destroy(blockB.gameObject);

        blockA.SetColliderActive(true);

        UpdateColorGridFromAll();

        isMatchProcessing = false;

        ApplyGravityToEmptyBlocks();

        if (IsSingleColor(blockA))
        {
            CheckForMatches();
        }
    }

    private bool IsSingleColor(Block block)
    {
        if (block == null || block.blockData.Count == 0)
            return false;

        ColorType firstColor = block.blockData[0].color;
        foreach (var data in block.blockData)
        {
            if (data.color != firstColor)
                return false;
        }
        return true;
    }

        public bool DebugTopTwoRowsSlidingBlocks()
    {
        for (int rowY1 = 0; rowY1 < height - 1; rowY1 += 2)
        {
            int rowY2 = rowY1 + 1;

            for (int x = 0; x < width - 1; x += 2)
            {
                Vector2Int a = new Vector2Int(x, rowY2);
                Vector2Int b = new Vector2Int(x + 1, rowY2);
                Vector2Int c = new Vector2Int(x, rowY1);
                Vector2Int d = new Vector2Int(x + 1, rowY1);

                bool hasA = colorGrid.ContainsKey(a);
                bool hasB = colorGrid.ContainsKey(b);
                bool hasC = colorGrid.ContainsKey(c);
                bool hasD = colorGrid.ContainsKey(d);

                string state = (hasA && hasB && hasC && hasD) ? "Full" :
                               (!hasA && !hasB && !hasC && !hasD) ? "Empty" : "Mixed";

                if (state == "Empty")
                {
                    Vector3 spawnTarget = new Vector3(x + 1f, 0, rowY1 + 1f) * cellSize;
                    float spawnHeight = (height + 2);
                    Vector3 spawnStart = new Vector3(x + 1f, 0, spawnHeight) * cellSize;

                    GameObject newBlockObj = Instantiate(
                        GameScript.Instance.blockPrefab,
                        spawnStart,
                        Quaternion.Euler(0, 90 * Random.Range(0, 4), 0));

                    Block newBlock = newBlockObj.GetComponent<Block>();

                    if (newBlock == null)
                    {
                        Debug.LogError("[Spawn] Prefab does not contain a Block component!");
                        Destroy(newBlockObj);
                        continue;
                    }

                    // CRITICAL: verify the prefab actually has blockData populated.
                    // If the prefab's blockData is built in Awake/Start (not serialized),
                    // it will be EMPTY right now and setting colors will throw IndexOutOfRange.
                    if (newBlock.blockData == null || newBlock.blockData.Count == 0)
                    {
                        Debug.LogError("[Spawn] newBlock.blockData is EMPTY at spawn time! " +
                                       "This means blockData is being populated in Awake/Start " +
                                       "AFTER Instantiate, but you're trying to set colors before that. " +
                                       "Fix: either (a) populate blockData in Awake (runs during Instantiate) " +
                                       "or (b) don't set colors until the block's Start has run.");
                        Destroy(newBlockObj);
                        continue;
                    }

                    // Pick two distinct colors
                    var color1 = GameScript.Instance.levelColors[Random.Range(0, GameScript.Instance.levelColors.Count)];
                    var color2 = GameScript.Instance.levelColors[Random.Range(0, GameScript.Instance.levelColors.Count)];
                    while (color1 == color2)
                    {
                        color2 = GameScript.Instance.levelColors[Random.Range(0, GameScript.Instance.levelColors.Count)];
                    }

                    Debug.Log($"[Spawn] New block at {spawnStart}, colors: {color1} / {color2}. " +
                              $"blockData.Count = {newBlock.blockData.Count}");

                    // Assign colors based on how many parts exist
                    if (newBlock.blockData.Count >= 4)
                    {
                        newBlock.blockData[0].color = color1;
                        newBlock.blockData[1].color = color1;
                        newBlock.blockData[2].color = color2;
                        newBlock.blockData[3].color = color2;
                    }
                    else
                    {
                        for (int i = 0; i < newBlock.blockData.Count; i++)
                            newBlock.blockData[i].color = (i < 2) ? color1 : color2;
                    }

                    // FIX: re-apply materials so the visual matches blockData
                    newBlock.ApplyColorsToParts("Spawn");

                    RegisterBlock(newBlock);
                    StartCoroutine(MoveBlockToPosition(newBlockObj.transform, spawnTarget, 0.1f));
                    return true;
                }
            }
        }

        return false;
    }

    private IEnumerator MoveBlockToPosition(Transform blockTransform, Vector3 targetPos, float duration)
    {
        Vector3 startPos = blockTransform.position;
        float elapsed = 0f;

        while (blockTransform != null && Vector3.Distance(blockTransform.position, targetPos) > 0.001f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            blockTransform.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        if (blockTransform == null) yield break;

        blockTransform.position = targetPos;
        Debug.Log("Block final position set to: " + targetPos);
        UpdateColorGridFromAll();
        CheckForMatches();
    }

    public Dictionary<Vector2Int, ColorType> GetColorGrid()
    {
        return new Dictionary<Vector2Int, ColorType>(colorGrid);
    }

    // --- Sliding logic ---

    public List<(Vector2Int[], string)> GetBlockStates()
    {
        List<(Vector2Int[], string)> result = new List<(Vector2Int[], string)>();

        for (int x = 0; x < width - 1; x += 2)
        {
            for (int y = 0; y < height - 1; y += 2)
            {
                Vector2Int a = new Vector2Int(x, y);
                Vector2Int b = new Vector2Int(x, y + 1);
                Vector2Int c = new Vector2Int(x + 1, y + 1);
                Vector2Int d = new Vector2Int(x + 1, y);

                bool hasA = colorGrid.ContainsKey(a);
                bool hasB = colorGrid.ContainsKey(b);
                bool hasC = colorGrid.ContainsKey(c);
                bool hasD = colorGrid.ContainsKey(d);

                string state = (hasA && hasB && hasC && hasD) ? "Full" :
                               (!hasA && !hasB && !hasC && !hasD) ? "Empty" : "Mixed";

                result.Add((new Vector2Int[] { a, b, c, d }, state));
            }
        }
        return result;
    }

    public void ApplyGravityToEmptyBlocks()
    {
        var states = GetBlockStates();

        // First: vertical sliding
        foreach (var block in states)
        {
            if (block.Item2 == "Empty")
            {
                Vector2Int[] coords = block.Item1;
                int minY = coords[0].y;
                int x1 = coords[0].x;
                int x2 = coords[2].x;

                for (int y = minY + 2; y < height; y += 2)
                {
                    Vector2Int checkA = new Vector2Int(x1, y);
                    Vector2Int checkB = new Vector2Int(x1, y + 1);
                    Vector2Int checkC = new Vector2Int(x2, y + 1);
                    Vector2Int checkD = new Vector2Int(x2, y);

                    if (colorGrid.ContainsKey(checkA) || colorGrid.ContainsKey(checkB) ||
                        colorGrid.ContainsKey(checkC) || colorGrid.ContainsKey(checkD))
                    {
                        StartCoroutine(MoveBlockDownSmooth(
                            new Vector2Int[] { checkA, checkB, checkC, checkD },
                            cellSize * 2, 0.1f));
                    }
                }
            }
        }

        // Then: horizontal sliding on the bottom row only
        foreach (var block in states)
        {
            if (block.Item2 == "Empty")
            {
                Vector2Int[] coords = block.Item1;
                int minY = coords[0].y;
                int minX = coords[0].x;

                if (minY == 0)
                {
                    Vector2Int rightA = new Vector2Int(minX + 2, 0);
                    Vector2Int rightB = new Vector2Int(minX + 2, 1);
                    Vector2Int rightC = new Vector2Int(minX + 3, 1);
                    Vector2Int rightD = new Vector2Int(minX + 3, 0);

                    if (colorGrid.ContainsKey(rightA) || colorGrid.ContainsKey(rightB) ||
                        colorGrid.ContainsKey(rightC) || colorGrid.ContainsKey(rightD))
                    {
                        StartCoroutine(MoveBlockSidewaysSmooth(
                            new Vector2Int[] { rightA, rightB, rightC, rightD },
                            -cellSize * 2, 0.1f));
                    }
                }
            }
        }

        UpdateColorGridFromAll();
    }

    private IEnumerator MoveBlockDownSmooth(Vector2Int[] positions, float moveDistance, float duration)
    {
        if (isMoving || isMatchProcessing) yield break;

        isMoving = true;

        List<Block> blocksToMove = new List<Block>();

        foreach (var block in allBlocks)
        {
            if (block == null) continue;

            var occupied = block.GetOccupiedGridPositions();
            bool matches = false;
            foreach (var pos in occupied)
            {
                if (System.Array.Exists(positions, p => p == pos))
                {
                    matches = true;
                    break;
                }
            }
            if (matches)
                blocksToMove.Add(block);
        }

        float elapsed = 0f;
        Vector3 moveVector = new Vector3(0, 0, -moveDistance);

        Dictionary<Block, Vector3> startPositions = new Dictionary<Block, Vector3>();
        foreach (var b in blocksToMove)
        {
            startPositions[b] = b.transform.position;
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            foreach (var b in blocksToMove)
            {
                if (b == null) continue;
                b.transform.position = Vector3.Lerp(startPositions[b], startPositions[b] + moveVector, t);
            }

            yield return null;
        }

        foreach (var b in blocksToMove)
        {
            if (b == null) continue;
            b.transform.position = startPositions[b] + moveVector;
        }

        UpdateColorGridFromAll();
        isMoving = false;

        CheckForMatches();
    }

    private IEnumerator MoveBlockSidewaysSmooth(Vector2Int[] positions, float moveDistance, float duration)
    {
        if (isMoving || isMatchProcessing) yield break;

        isMoving = true;

        List<Block> blocksToMove = new List<Block>();

        foreach (var block in allBlocks)
        {
            if (block == null) continue;

            var occupied = block.GetOccupiedGridPositions();
            bool matches = false;
            foreach (var pos in occupied)
            {
                if (System.Array.Exists(positions, p => p == pos))
                {
                    matches = true;
                    break;
                }
            }
            if (matches)
                blocksToMove.Add(block);
        }

        float elapsed = 0f;
        Vector3 moveVector = new Vector3(moveDistance, 0, 0);

        Dictionary<Block, Vector3> startPositions = new Dictionary<Block, Vector3>();
        foreach (var b in blocksToMove)
        {
            startPositions[b] = b.transform.position;
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            foreach (var b in blocksToMove)
            {
                if (b == null) continue;
                b.transform.position = Vector3.Lerp(startPositions[b], startPositions[b] + moveVector, t);
            }

            yield return null;
        }

        foreach (var b in blocksToMove)
        {
            if (b == null) continue;
            b.transform.position = startPositions[b] + moveVector;
        }

        UpdateColorGridFromAll();
        isMoving = false;

        CheckForMatches(); // new match check after sliding
    }
}