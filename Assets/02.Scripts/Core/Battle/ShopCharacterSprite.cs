using UnityEngine;
using Systems.Managers;

/// <summary>
/// 상점/편성 캐릭터 스프라이트
/// </summary>
public class ShopCharacterSprite : MonoBehaviour, IPoolable
{
    [Header("Components")]
    public SpriteRenderer spriteRenderer;
    public BoxCollider2D boxCollider;
    public Animator animator;
    
    // 상태
    public enum CharacterState
    {
        InShop,       // 상점에 있음
        InFormation,  // 편성에 있음
        Sold,         // 판매됨 (상점에서 구매 후)
        Dragging      // 드래그 중
    }
    
    // 데이터
    private CharacterInstance characterData;
    private CharacterState currentState = CharacterState.InShop;
    private int slotIndex = -1; // 현재 슬롯 인덱스
    
    // 드래그
    private bool isDragging = false;
    private Vector3 originalPosition;
    private int originalSlotIndex;
    private CharacterState originalState;
    private Vector3 dragOffset;
    private Camera mainCamera;
    
    // 참조
    private ShopCharacterUI characterUI;
    private ShopVisualManager visualManager;
    private string poolTag;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        
        if (boxCollider == null)
            boxCollider = GetComponent<BoxCollider2D>();
            
        if (animator == null)
            animator = GetComponent<Animator>();
        
        mainCamera = Camera.main;
    }

    public void OnObjectSpawn()
    {
        isDragging = false;
        spriteRenderer.sortingOrder = 0;
        spriteRenderer.color = Color.white;
        
        if (boxCollider != null)
            boxCollider.enabled = true;
            
        if (animator != null) animator.enabled = false;
    }

    // ============================================
    // 초기화
    // ============================================
    
    public void Initialize(CharacterInstance data, CharacterState state, int slot, ShopVisualManager manager, string tag)
    {
        characterData = data;
        currentState = state;
        slotIndex = slot;
        visualManager = manager;
        poolTag = tag;
        
        // 1. 기본 스프라이트 설정
        if (characterData.dataSource != null && characterData.dataSource.resources.characterSprite != null)
        {
            spriteRenderer.sprite = characterData.dataSource.resources.characterSprite;
        }
        
        // 2. 애니메이터 설정
        if (characterData.dataSource != null && characterData.dataSource.resources.animatorController != null)
        {
            animator.runtimeAnimatorController = characterData.dataSource.resources.animatorController;
            animator.enabled = true;
        }
        else
        {
            animator.enabled = false;
        }
        
        // Collider 크기 자동 조정 (애니메이션 첫 프레임 기준 혹은 기본 스프라이트 기준)
        if (boxCollider != null && spriteRenderer.sprite != null)
        {
            boxCollider.size = spriteRenderer.sprite.bounds.size;
        }
        
        Debug.Log($"[ShopChar] {characterData.name} 초기화 (State: {state}, Slot: {slot})");
    }
    
    public void SetUI(ShopCharacterUI ui)
    {
        characterUI = ui;
    }

    // ============================================
    // 드래그 앤 드롭 (OnMouse 방식 - 최적화)
    // ============================================
    
    void OnMouseDown()
    {
        if (currentState == CharacterState.Sold) return;
        
        // 드래그 시작
        isDragging = true;
        originalPosition = transform.position;
        originalSlotIndex = slotIndex;
        originalState = currentState;
        
        // 마우스와 캐릭터 위치의 오프셋 계산
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f;
        dragOffset = transform.position - mouseWorldPos;
        
        // UI 숨김
        if (characterUI != null)
        {
            characterUI.Hide();
        }
        
        // 판매 영역 표시 (편성 캐릭터를 드래그할 때만)
        if (currentState == CharacterState.InFormation && visualManager != null)
        {
            visualManager.ShowSellZone();
        }
        
        // 상태 변경
        currentState = CharacterState.Dragging;
        
        // 렌더링 순서를 최상단으로
        spriteRenderer.sortingOrder = 100;
        
        // 드래그 애니메이션 (선택사항: 드래그 시 대롱대롱 매달리는 모션 등)
        if (animator.enabled)
        {
             // 만약 "Drag"라는 Bool 파라미터나 Trigger가 있다면 사용
             // animator.SetBool("IsDragging", true);
        }
        
        Debug.Log($"[ShopChar] 드래그 시작: {characterData.name} (Slot: {slotIndex})");
    }
    
    void OnMouseDrag()
    {
        if (!isDragging) return;
        
        // 마우스 위치로 이동
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f;
        transform.position = mouseWorldPos + dragOffset;
    }
    
    void OnMouseUp()
    {
        if (!isDragging) return;
        
        isDragging = false;
        
        // 렌더링 순서 복원
        spriteRenderer.sortingOrder = 0;
        
        // 드롭 위치 확인
        ProcessDrop();
        
        // UI 표시
        if (characterUI != null)
        {
            characterUI.Show();
        }
        
        // 판매 영역 숨김
        if (visualManager != null)
        {
            visualManager.HideSellZone();
        }
    }

    // ============================================
    // 드롭 처리
    // ============================================
    
    private void ProcessDrop()
    {
        Vector3 dropPosition = transform.position;
        
        // 1. 판매 영역 체크 (편성 캐릭터만)
        if (originalState == CharacterState.InFormation)
        {
            Collider2D[] allHits = Physics2D.OverlapPointAll(dropPosition);
            
            foreach (var hit in allHits)
            {
                SellZoneSprite sellZone = hit.GetComponent<SellZoneSprite>();
                if (sellZone != null && sellZone.IsVisible())
                {
                    Debug.Log($"[ShopChar] 판매 영역에 드롭! (Slot: {originalSlotIndex})");
                    if (visualManager != null)
                    {
                        visualManager.SellCharacter(this);
                    }
                    return;
                }
            }
        }
        
        // 2. 슬롯 체크
        Collider2D[] hits = Physics2D.OverlapPointAll(dropPosition);
        ShopSlotSprite targetSlot = null;
        
        foreach (var hit in hits)
        {
            ShopSlotSprite slot = hit.GetComponent<ShopSlotSprite>();
            if (slot != null)
            {
                targetSlot = slot;
                break;
            }
        }
        
        if (targetSlot != null)
        {
            Debug.Log($"[ShopChar] 슬롯에 드롭: {targetSlot.GetSlotType()} {targetSlot.GetSlotIndex()}");
            
            // 상점 -> 편성 (구매)
            if (originalState == CharacterState.InShop && targetSlot.GetSlotType() == ShopSlotSprite.SlotType.Formation)
            {
                if (visualManager != null)
                {
                    visualManager.TryPurchaseCharacter(this, targetSlot);
                }
                return;
            }
            
            // 편성 -> 편성 (위치 교환)
            if (originalState == CharacterState.InFormation && targetSlot.GetSlotType() == ShopSlotSprite.SlotType.Formation)
            {
                if (visualManager != null)
                {
                    visualManager.SwapFormationCharacters(originalSlotIndex, targetSlot.GetSlotIndex());
                }
                return;
            }
        }
        
        // 3. 유효하지 않은 드롭
        Debug.Log($"[ShopChar] 유효하지 않은 드롭 - 원위치 복귀");
        ReturnToOriginalPosition();
    }
    
    private void ReturnToOriginalPosition()
    {
        transform.position = originalPosition;
        currentState = originalState;
        slotIndex = originalSlotIndex;
        
        // UI 위치 업데이트
        if (characterUI != null)
        {
            characterUI.Show();
            characterUI.UpdatePosition();
        }
    }

    // ============================================
    // 상태 변경
    // ============================================
    
    public void SetState(CharacterState newState)
    {
        currentState = newState;
        
        // Sold 상태면 비활성화
        if (newState == CharacterState.Sold)
        {
            boxCollider.enabled = false;
            spriteRenderer.color = new Color(1f, 1f, 1f, 0.3f);
        }
    }
    
    public void SetSlotIndex(int index)
    {
        slotIndex = index;
    }
    
    public void MoveTo(Vector3 position)
    {
        transform.position = position;
        
        // UI 위치 업데이트
        if (characterUI != null)
        {
            characterUI.UpdatePosition();
        }
    }

    public void ReturnToPool()
    {
        if (characterUI != null)
        {
            characterUI.ReturnToPool();
            characterUI = null;
        }
        
        if (!string.IsNullOrEmpty(poolTag))
        {
            PoolingManager.Instance.ReturnToPool(poolTag, gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public CharacterInstance GetCharacterData() => characterData;
    public CharacterState GetState() => currentState;
    public int GetSlotIndex() => slotIndex;
    public Vector3 GetPosition() => transform.position;
}