using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TargetScript : MonoBehaviour
{
    public int targetColor;
    public int targetCount;
    public int currentCount = 0;
    public TextMeshProUGUI countText;

    void Start()
    {
        // Validate the target color against the materials array so we never index out of range.
        // Note: -1 is reserved as the "rainbow / any color" wildcard target.
        if (GameScript.Instance != null &&
            GameScript.Instance.materials != null &&
            targetColor >= GameScript.Instance.materials.Length)
        {
            targetColor = GameScript.Instance.materials.Length - 1;
        }

        UpdateCountText();
    }

    public void Collect()
    {
        if (IsCompleted())
            return; // Already finished — ignore extra collect calls

        currentCount++;
        if (currentCount >= targetCount)
        {
            Debug.Log("Target collected!");
        }
        UpdateCountText();
    }

    public void Setup(int colorIndex, int count)
    {
        // colorIndex == -1 means "rainbow / any color" wildcard target
        targetColor = colorIndex;
        targetCount = count;
        currentCount = 0;
        UpdateCountText();
    }

    void UpdateCountText()
    {
        if (countText == null)
            return;

        int remaining = Mathf.Max(0, targetCount - currentCount);
        countText.text = remaining.ToString();
    }

    public bool IsCompleted()
    {
        return currentCount >= targetCount;
    }
}