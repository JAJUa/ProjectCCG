using UnityEngine;

/// <summary>
/// 상점/편성 슬롯 스프라이트
/// 빈 슬롯 표시 및 Sale 스프라이트 관리
/// </summary>
public class ShopSlotSprite : MonoBehaviour
{
    public enum SlotType
    {
        Shop,      // 상점 슬롯
        Formation  // 편성 슬롯
    }
    
    [Header("Components")]
    public SpriteRenderer slotRenderer;     // 빈 슬롯 배경
    public SpriteRenderer saleRenderer;     // "Sale" 스프라이트
    public BoxCollider2D boxCollider;
    
    [Header("Settings")]
    public SlotType slotType = SlotType.Shop;
    public int slotIndex = 0;
    
    [Header("Visual")]
    public Color shopSlotColor = new Color(0.3f, 0.3f, 0.3f, 0.5f);
    public Color formationSlotColor = new Color(0.2f, 0.4f, 0.6f, 0.5f);
    public Color emptySlotColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
    
    // 상태
    private bool hasCharacter = false;
    private bool isSold = false; // 상점 슬롯에서 구매됨

    void Awake()
    {
        if (slotRenderer == null)
            slotRenderer = GetComponent<SpriteRenderer>();
        
        if (boxCollider == null)
            boxCollider = GetComponent<BoxCollider2D>();
        
        // Sale 스프라이트 숨김
        if (saleRenderer != null)
        {
            saleRenderer.gameObject.SetActive(false);
        }
        
        UpdateVisual();
    }

    // ============================================
    // 초기화
    // ============================================
    
    public void Initialize(SlotType type, int index)
    {
        slotType = type;
        slotIndex = index;
        
        UpdateVisual();
    }

    // ============================================
    // 시각 업데이트
    // ============================================
    
    private void UpdateVisual()
    {
        if (slotRenderer == null) return;
        
        // 슬롯 타입에 따라 색상 변경
        if (isSold)
        {
            // Sale 표시 중이면 슬롯은 투명하게
            slotRenderer.color = new Color(1f, 1f, 1f, 0f);
        }
        else if (hasCharacter)
        {
            // 캐릭터가 있으면 투명하게
            slotRenderer.color = new Color(1f, 1f, 1f, 0.1f);
        }
        else
        {
            // 빈 슬롯
            slotRenderer.color = slotType == SlotType.Shop ? shopSlotColor : formationSlotColor;
        }
    }

    // ============================================
    // 상태 관리
    // ============================================
    
    public void SetHasCharacter(bool has)
    {
        hasCharacter = has;
        UpdateVisual();
    }
    
    public void ShowSale()
    {
        if (slotType != SlotType.Shop) return;
        
        isSold = true;
        
        if (saleRenderer != null)
        {
            saleRenderer.gameObject.SetActive(true);
        }
        
        // Collider 비활성화 (드롭 불가)
        if (boxCollider != null)
        {
            boxCollider.enabled = false;
        }
        
        UpdateVisual();
        
        Debug.Log($"[ShopSlot] Sale 표시: 슬롯 {slotIndex}");
    }
    
    public void HideSale()
    {
        isSold = false;
        
        if (saleRenderer != null)
        {
            saleRenderer.gameObject.SetActive(false);
        }
        
        // Collider 활성화
        if (boxCollider != null)
        {
            boxCollider.enabled = true;
        }
        
        UpdateVisual();
    }

    // ============================================
    // Public Getters
    // ============================================
    
    public SlotType GetSlotType()
    {
        return slotType;
    }
    
    public int GetSlotIndex()
    {
        return slotIndex;
    }
    
    public bool HasCharacter()
    {
        return hasCharacter;
    }
    
    public bool IsSold()
    {
        return isSold;
    }
}