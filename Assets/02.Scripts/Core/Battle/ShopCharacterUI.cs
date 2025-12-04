using UnityEngine;
using UnityEngine.UI;
using Systems.Managers;

/// <summary>
/// 상점/편성 캐릭터 UI 오버레이 (Pooling 사용)
/// </summary>
public class ShopCharacterUI : MonoBehaviour, IPoolable
{
    [Header("UI References")]
    public Text priceText;     // 가격 (상점 캐릭터만)
    public Text hpText;        // HP
    public Text spdText;       // SPD
    public Text nameText;      // 이름 (선택사항)
    
    [Header("Settings")]
    public Vector3 uiOffset = new Vector3(0, 1f, 0); // 캐릭터 위 오프셋
    public bool showInShop = true;      // 상점에서 표시
    public bool showInFormation = true; // 편성에서 표시
    
    // 캐릭터 참조
    private CharacterInstance characterData;
    private ShopCharacterSprite characterSprite;
    
    // UI 위치
    private RectTransform rectTransform;
    private Canvas parentCanvas;
    private Camera mainCamera;
    
    // 표시 상태
    private bool isVisible = true;
    private string poolTag;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
        mainCamera = Camera.main;
    }

    // ============================================
    // IPoolable 구현
    // ============================================
    
    public void OnObjectSpawn()
    {
        // 풀에서 꺼낼 때 초기화
        isVisible = true;
        gameObject.SetActive(true);
    }

    // ============================================
    // 초기화
    // ============================================
    
    public void Initialize(CharacterInstance data, ShopCharacterSprite sprite, string tag)
    {
        characterData = data;
        characterSprite = sprite;
        poolTag = tag;
        
        UpdateUI();
    }

    // ============================================
    // 업데이트
    // ============================================
    
    void LateUpdate()
    {
        // 캐릭터 스프라이트를 따라다님 (BattleCharacterUI 스타일)
        if (isVisible && characterSprite != null && mainCamera != null)
        {
            UpdatePosition();
        }
    }
    
    public void UpdatePosition()
    {
        if (characterSprite == null || mainCamera == null) return;
        
        // 월드 좌표를 스크린 좌표로 변환
        Vector3 worldPos = characterSprite.GetPosition() + uiOffset;
        Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(mainCamera, worldPos);
        
        // 스크린 좌표를 캔버스 로컬 좌표로 변환
        Vector2 localPoint;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform,
            screenPos,
            parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCamera,
            out localPoint))
        {
            rectTransform.anchoredPosition = localPoint;
        }
    }
    
    public void UpdateUI()
    {
        if (characterData == null) return;
        
        var state = characterSprite != null ? characterSprite.GetState() : ShopCharacterSprite.CharacterState.InShop;
        
        // 가격 (상점에만 표시)
        if (priceText != null)
        {
            if (state == ShopCharacterSprite.CharacterState.InShop)
            {
                priceText.gameObject.SetActive(true);
                priceText.text = $"{characterData.buyCost}G";
                priceText.color = Color.yellow;
            }
            else
            {
                priceText.gameObject.SetActive(false);
            }
        }
        
        // HP
        if (hpText != null)
        {
            hpText.text = $"HP:{characterData.currentHealth}";
        }
        
        // SPD
        if (spdText != null)
        {
            spdText.text = $"SPD:{characterData.currentSpeed}";
        }
        
        // 이름
        if (nameText != null)
        {
            nameText.text = characterData.name;
        }
        
        // 표시 여부 결정
        bool shouldShow = (state == ShopCharacterSprite.CharacterState.InShop && showInShop) ||
                         (state == ShopCharacterSprite.CharacterState.InFormation && showInFormation);
        
        gameObject.SetActive(shouldShow && isVisible);
    }

    // ============================================
    // 표시/숨김
    // ============================================
    
    public void Show()
    {
        isVisible = true;
        UpdateUI();
    }
    
    public void Hide()
    {
        isVisible = false;
        gameObject.SetActive(false);
    }

    // ============================================
    // 풀 반환
    // ============================================
    
    public void ReturnToPool()
    {
        characterSprite = null;
        characterData = null;
        
        if (!string.IsNullOrEmpty(poolTag))
        {
            PoolingManager.Instance.ReturnToPool(poolTag, gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ============================================
    // Public Getters
    // ============================================
    
    public CharacterInstance GetCharacterData() => characterData;
}