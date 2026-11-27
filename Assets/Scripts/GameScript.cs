using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameScript : MonoBehaviour
{
    public float moveSpeed = 5f;
    public static GameScript Instance;
    public Material[] materials;
    public GameObject blockPrefab;

    public List<Target> targets;
    public List<TargetScript> targetScripts;
    public List<ColorType> levelColors;
    public GameObject matchParticlePrefab;

    public void SpawnMatchParticle(Vector3 pos)
    {
        if (matchParticlePrefab != null)
        {
            GameObject particle = Instantiate(matchParticlePrefab, pos + Vector3.up * 0.5f, Quaternion.identity);
            Destroy(particle, 2f);
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        SetupTargets();
    }

    public void SetupTargets()
    {
        // Clear any previous assignments so repeated SetupTargets calls don't duplicate
        targetScripts.Clear();
        foreach (var item in CanvasManager.Instance.targetScripts)
        {
            item.gameObject.SetActive(false);
        }

        int setupCount = Mathf.Min(targets.Count, CanvasManager.Instance.targetScripts.Count);

        for (int i = 0; i < setupCount; i++)
        {
            CanvasManager.Instance.targetScripts[i].gameObject.SetActive(true);
            CanvasManager.Instance.targetScripts[i].Setup(targets[i].color, targets[i].count);
            targetScripts.Add(CanvasManager.Instance.targetScripts[i]);
        }
    }

    public Material AssignMaterial(ColorType color)
    {
        return materials[(int)color];
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Break();
        }
    }

    public void Collected(Material mat, Vector3 pos)
    {
        int colorIdx = System.Array.IndexOf(materials, mat);
        Debug.Log($"Collected: {mat.name} at {pos} + Color Index: {colorIdx}");

        TargetScript targetScript = targetScripts.Find(x => x.targetColor == colorIdx);

        if (targetScript && targetScript.IsCompleted())
        {
            return;
        }

        // Wildcard target (color == -1 means "any color accepted")
        if (targets.Count == 1 && targets[0].color == -1 && !targetScripts[0].IsCompleted())
        {
            targetScript = targetScripts[0];
        }

        if (targetScript != null)
        {
            CollectedUIScript collectedUI = Instantiate(
                CanvasManager.Instance.collectedUIPrefab,
                GetComponent<Camera>().WorldToScreenPoint(pos),
                Quaternion.identity,
                CanvasManager.Instance.gamePanel.transform);

            collectedUI.targetScript = targetScript;

            // Apply color to the spawned 2D sprite / UI image
            Color tint = Color.white;
            if (mat != null)
            {
                if (mat.HasProperty("_BaseColor"))
                    tint = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    tint = mat.GetColor("_Color");
            }
            collectedUI.SetColor(tint);
        }
    }

    [System.Serializable]
    public class Target
    {
        public int color;
        public int count;
    }
}