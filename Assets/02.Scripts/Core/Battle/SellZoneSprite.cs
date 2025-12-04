using UnityEngine;

/// <summary>
/// 판매 영역 스프라이트 (월드 좌표)
/// 편성 캐릭터를 드래그 중일 때만 표시
/// </summary>
public class SellZoneSprite : MonoBehaviour
{
    [Header("Components")]
    public SpriteRenderer spriteRenderer;
    public BoxCollider2D boxCollider;
    
    [Header("Visual")]
    public Color normalColor = new Color(1f, 0.3f, 0.3f, 0.5f);
    public Color highlightColor = new Color(1f, 0.2f, 0.2f, 0.8f);
    
    [Header("Animation (선택사항)")]
    public bool enablePulseAnimation = true;
    public float pulseSpeed = 2f;
    public float pulseIntensity = 0.2f;
    
    // 상태
    private bool isVisible = false;
    private float pulseTime = 0f;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        
        if (boxCollider == null)
            boxCollider = GetComponent<BoxCollider2D>();
        
        // 초기에는 숨김
        Hide();
    }

    void Update()
    {
        if (!isVisible || !enablePulseAnimation) return;
        
        // 펄스 애니메이션 (깜빡이는 효과)
        pulseTime += Time.deltaTime * pulseSpeed;
        float alpha = normalColor.a + Mathf.Sin(pulseTime) * pulseIntensity;
        
        Color c = spriteRenderer.color;
        c.a = Mathf.Clamp01(alpha);
        spriteRenderer.color = c;
    }

    // ============================================
    // 표시/숨김
    // ============================================
    
    public void Show()
    {
        isVisible = true;
        gameObject.SetActive(true);
        
        if (spriteRenderer != null)
        {
            spriteRenderer.color = normalColor;
        }
        
        if (boxCollider != null)
        {
            boxCollider.enabled = true;
        }
        
        pulseTime = 0f;
        
        Debug.Log("[SellZone] 표시");
    }
    
    public void Hide()
    {
        isVisible = false;
        gameObject.SetActive(false);
        
        if (boxCollider != null)
        {
            boxCollider.enabled = false;
        }
        
        Debug.Log("[SellZone] 숨김");
    }

    // ============================================
    // 하이라이트 (마우스 오버 시, 선택사항)
    // ============================================
    
    void OnMouseEnter()
    {
        if (!isVisible) return;
        
        if (spriteRenderer != null)
        {
            spriteRenderer.color = highlightColor;
        }
    }
    
    void OnMouseExit()
    {
        if (!isVisible) return;
        
        if (spriteRenderer != null)
        {
            spriteRenderer.color = normalColor;
        }
    }

    // ============================================
    // Public Getters
    // ============================================
    
    public bool IsVisible()
    {
        return isVisible;
    }
}