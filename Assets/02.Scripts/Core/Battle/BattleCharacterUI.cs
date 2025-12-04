using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Systems.Managers;

/// <summary>
/// 배틀 캐릭터 UI (Pooling 사용)
/// </summary>
public class BattleCharacterUI : MonoBehaviour, IPoolable
{
    [Header("UI References")]
    public Text hpText;
    public Text spdText;
    public Transform buffIconContainer;
    public GameObject buffIconPrefab;
    
    [Header("Settings")]
    public Vector3 uiOffset = new Vector3(0, 1.5f, 0); // 캐릭터 위 오프셋
    public int maxBuffIcons = 3; // 최대 버프 아이콘 수
    
    // 캐릭터 참조
    private CharacterInstance characterData;
    private BattleCharacterSprite characterSprite;
    
    // UI 위치
    private RectTransform rectTransform;
    private Canvas parentCanvas;
    private Camera mainCamera;
    
    // 버프 아이콘
    private List<GameObject> buffIcons = new List<GameObject>();
    private string poolTag;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
        mainCamera = Camera.main;
    }

    // ============================================
    // 초기화
    // ============================================

    public void OnObjectSpawn()
    {
        gameObject.SetActive(true);
        ClearBuffIcons();
    }

    public void Initialize(CharacterInstance data, BattleCharacterSprite sprite, string tag)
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
        // 캐릭터 스프라이트를 따라다님
        if (characterSprite != null && mainCamera != null)
        {
            UpdatePosition();
        }
    }
    
    private void UpdatePosition()
    {
        // 월드 좌표를 스크린 좌표로 변환
        Vector3 worldPos = characterSprite.transform.position + uiOffset;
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
        
        UpdateStats();
        UpdateBuffIcons();
    }
    
    private void UpdateStats()
    {
        // HP 표시
        if (hpText != null)
        {
            hpText.text = $"HP:{characterData.currentHealth}";
            
            // 체력에 따라 색상 변경 (선택사항)
            float healthPercent = characterData.healthPercent;
            if (healthPercent <= 0.3f)
            {
                hpText.color = Color.red;
            }
            else if (healthPercent <= 0.6f)
            {
                hpText.color = Color.yellow;
            }
            else
            {
                hpText.color = Color.white;
            }
        }
        
        // SPD 표시
        if (spdText != null)
        {
            spdText.text = $"SPD:{characterData.currentSpeed}";
        }
    }
    
    private void UpdateBuffIcons()
    {
        if (buffIconContainer == null || buffIconPrefab == null) return;
        
        ClearBuffIcons();
        
        // 버프 아이콘 생성 (최대 3개)
        int iconCount = Mathf.Min(characterData.buffs.Count, maxBuffIcons);
        for (int i = 0; i < iconCount; i++)
        {
            BuffData buff = characterData.buffs[i];
            GameObject iconObj = Instantiate(buffIconPrefab, buffIconContainer);
            
            // 아이콘 색상 설정
            Image iconImage = iconObj.GetComponent<Image>();
            if (iconImage != null)
            {
                iconImage.color = GetBuffColor(buff.type);
            }
            
            // 스택 표시
            Text stackText = iconObj.GetComponentInChildren<Text>();
            if (stackText != null && buff.stack > 1)
            {
                stackText.text = buff.stack.ToString();
            }
            
            buffIcons.Add(iconObj);
        }
    }
    
    private void ClearBuffIcons()
    {
        foreach (var icon in buffIcons)
        {
            Destroy(icon);
        }
        buffIcons.Clear();
    }
    
    private Color GetBuffColor(BuffType type)
    {
        switch (type)
        {
            case BuffType.Freeze: return new Color(0.5f, 0.8f, 1f);
            case BuffType.Burn: return new Color(1f, 0.4f, 0.2f);
            case BuffType.Lightning: return new Color(1f, 1f, 0.3f);
            case BuffType.Soul: return new Color(0.7f, 0.5f, 0.9f);
            case BuffType.Madness: return new Color(1f, 0.2f, 0.2f);
            case BuffType.Stun: return new Color(0.5f, 0.5f, 0.5f);
            default: return Color.white;
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }
    
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void ReturnToPool()
    {
        ClearBuffIcons();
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

    public CharacterInstance GetCharacterData() => characterData;
}