using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;      // for Image
using TMPro;               // for TextMeshProUGUI (if you need it)

public class CollectedUIScript : MonoBehaviour
{
    public TargetScript targetScript;

    [Header("Visual References (auto-resolved if left empty)")]
    [Tooltip("UI Image on the prefab — used if the prefab is under a Canvas.")]
    public Image uiImage;

    [Tooltip("SpriteRenderer on the prefab — used if the prefab is a world-space 2D sprite.")]
    public SpriteRenderer spriteRenderer;

    Vector3 startPos, targetPos, midPos;
    float counter;
    float delayTimer = 0.3f;
    bool completed;

    void Awake()
    {
        // Auto-resolve references so you don't have to drag them in the Inspector
        if (uiImage == null)
            uiImage = GetComponent<Image>() ?? GetComponentInChildren<Image>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>
    /// Applies the collected block's color to the UI element.
    /// Works for both UI Image (Canvas) and SpriteRenderer (2D world sprite).
    /// </summary>
    public void SetColor(Color color)
    {
        if (uiImage != null)
            uiImage.color = color;

        if (spriteRenderer != null)
            spriteRenderer.color = color;
    }

    void Start()
    {
        startPos = transform.position;

        if (targetScript != null)
        {
            targetPos = targetScript.transform.position;
            midPos = Vector3.Lerp(startPos, targetPos, 0.5f) + Vector3.right * Screen.width * 0.1f;
        }
        else
        {
            targetPos = startPos;
            midPos = startPos;
        }

        counter = 0f;
    }

    void Update()
    {
        if (delayTimer > 0)
        {
            delayTimer -= Time.deltaTime;
            return;
        }

        counter += Time.deltaTime;

        // Quadratic Bezier: B(t) = (1-t)^2 * P0 + 2(1-t)t * P1 + t^2 * P2
        float t = Mathf.Clamp01(counter);
        float oneMinusT = 1f - t;
        transform.position =
            (oneMinusT * oneMinusT) * startPos +
            (2f * oneMinusT * t) * midPos +
            (t * t) * targetPos;

        if (counter >= 1f && !completed)
        {
            completed = true;
            if (targetScript != null)
                targetScript.Collect();

            Destroy(gameObject);
        }
    }
}