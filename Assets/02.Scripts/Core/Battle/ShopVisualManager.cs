using System.Collections.Generic;
using UnityEngine;
using Systems.Managers;

/// <summary>
/// 상점 비주얼 시스템 전체 관리
/// </summary>
public class ShopVisualManager : MonoBehaviour
{
    public static ShopVisualManager Instance { get; private set; }

    public ShopPositionManager positionManager;
    public ShopSystem shopSystem;
    
    [Header("Pool Tags")]
    public string shopCharacterSpriteTag = "ShopCharacterSprite";
    public string shopCharacterUITag = "ShopCharacterUI";
    public string formationCharacterSpriteTag = "FormationCharacterSprite";
    public string formationCharacterUITag = "FormationCharacterUI";
    
    [Header("Containers (PoolingManager에서 관리)")]
    public Transform shopContainer;
    public Transform formationContainer;
    public Transform uiContainer;
    
    // 슬롯 (Pooling 안 함 - 고정)
    [Header("Slot Prefabs")]
    public GameObject slotSpritePrefab;
    public GameObject sellZonePrefab;
    
    private BackendGameManager gameManager;
    
    // 슬롯
    private List<ShopSlotSprite> shopSlots = new List<ShopSlotSprite>();
    private List<ShopSlotSprite> formationSlots = new List<ShopSlotSprite>();
    
    // 캐릭터 추적 (슬롯 인덱스 기반)
    private Dictionary<int, ShopCharacterSprite> shopCharacters = new Dictionary<int, ShopCharacterSprite>();
    private Dictionary<int, ShopCharacterSprite> formationCharacters = new Dictionary<int, ShopCharacterSprite>();
    
    // 판매 영역
    private SellZoneSprite sellZone;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        gameManager = BackendGameManager.Instance;
        
        // 슬롯 생성
        CreateSlots();
        
        // 판매 영역 생성
        CreateSellZone();
    }

    // ============================================
    // 슬롯 생성 (Pooling 안 함)
    // ============================================
    
    private void CreateSlots()
    {
        // 상점 슬롯 4개
        for (int i = 0; i < 4; i++)
        {
            Vector3 pos = positionManager.GetShopSlotPosition(i);
            GameObject slotObj = Instantiate(slotSpritePrefab, pos, Quaternion.identity, shopContainer);
            
            ShopSlotSprite slot = slotObj.GetComponent<ShopSlotSprite>();
            if (slot != null)
            {
                slot.Initialize(ShopSlotSprite.SlotType.Shop, i);
                shopSlots.Add(slot);
            }
        }
        
        // 편성 슬롯 6개
        for (int i = 0; i < 6; i++)
        {
            Vector3 pos = positionManager.GetFormationSlotPosition(i);
            GameObject slotObj = Instantiate(slotSpritePrefab, pos, Quaternion.identity, formationContainer);
            
            ShopSlotSprite slot = slotObj.GetComponent<ShopSlotSprite>();
            if (slot != null)
            {
                slot.Initialize(ShopSlotSprite.SlotType.Formation, i);
                formationSlots.Add(slot);
            }
        }
        
        Debug.Log($"[ShopVisual] 슬롯 생성 완료");
    }
    
    private void CreateSellZone()
    {
        if (sellZonePrefab == null) return;
        
        Vector3 pos = positionManager.GetSellZonePosition();
        GameObject zoneObj = Instantiate(sellZonePrefab, pos, Quaternion.identity, shopContainer);
        
        sellZone = zoneObj.GetComponent<SellZoneSprite>();
        if (sellZone != null)
        {
            sellZone.Hide();
        }
        
        Debug.Log("[ShopVisual] 판매 영역 생성 완료");
    }

    // ============================================
    // 상점 새로고침
    // ============================================
    
    public void RefreshShop()
    {
        if (shopSystem == null)
        {
            Debug.LogError("[ShopVisual] ShopSystem을 찾을 수 없습니다!");
            return;
        }
        
        // ShopSystem을 통해 새로고침 <- 이거 왜 있어;;
        //shopSystem.RefreshShop();
        
        // 기존 상점 캐릭터 전부 풀에 반환
        ClearShopCharacters();
        
        // 새로운 캐릭터 생성
        ShopData shop = shopSystem.GetCurrentShop();
        if (shop != null && shop.availableCharacters != null)
        {
            for (int i = 0; i < shop.availableCharacters.Count && i < 4; i++)
            {
                CreateShopCharacter(shop.availableCharacters[i], i);
            }
        }
        
        // 편성 업데이트
        UpdateFormation();
        
        Debug.Log($"[ShopVisual] 상점 새로고침 완료: {shopCharacters.Count}개 캐릭터");
    }
    
    private void ClearShopCharacters()
    {
        foreach (var kvp in shopCharacters)
        {
            if (kvp.Value != null)
            {
                kvp.Value.ReturnToPool();
            }
        }
        shopCharacters.Clear();
        
        // 슬롯 Sale 표시 제거
        foreach (var slot in shopSlots)
        {
            slot.HideSale();
            slot.SetHasCharacter(false);
        }
    }
    
    private void CreateShopCharacter(CharacterInstance data, int slotIndex)
    {
        Vector3 pos = positionManager.GetShopSlotPosition(slotIndex);
        
        // 스프라이트 풀에서 가져오기
        GameObject charObj = PoolingManager.Instance.SpawnFromPool(shopCharacterSpriteTag, pos, Quaternion.identity);
        if (charObj == null)
        {
            Debug.LogError($"[ShopVisual] 풀에서 캐릭터를 가져올 수 없습니다: {shopCharacterSpriteTag}");
            return;
        }
        
        ShopCharacterSprite charSprite = charObj.GetComponent<ShopCharacterSprite>();
        if (charSprite != null)
        {
            charSprite.Initialize(data, ShopCharacterSprite.CharacterState.InShop, slotIndex, this, shopCharacterSpriteTag);
            
            // UI 풀에서 가져오기
            GameObject uiObj = PoolingManager.Instance.SpawnFromPool(shopCharacterUITag, Vector3.zero, Quaternion.identity);
            if (uiObj != null)
            {
                ShopCharacterUI charUI = uiObj.GetComponent<ShopCharacterUI>();
                if (charUI != null)
                {
                    charUI.Initialize(data, charSprite, shopCharacterUITag);
                    charSprite.SetUI(charUI);
                }
            }
            
            shopCharacters[slotIndex] = charSprite;
            
            if (slotIndex < shopSlots.Count)
            {
                shopSlots[slotIndex].SetHasCharacter(true);
            }
        }
    }

    // ============================================
    // 편성 업데이트 (✅ Dictionary 버전!)
    // ============================================
    
    public void UpdateFormation()
    {
        if (gameManager == null || gameManager.currentPlayerDeck == null) return;
        
        // 기존 편성 캐릭터 전부 풀에 반환
        foreach (var kvp in formationCharacters)
        {
            if (kvp.Value != null)
            {
                kvp.Value.ReturnToPool();
            }
        }
        formationCharacters.Clear();
        
        // Dictionary에서 캐릭터 가져오기
        var formation = gameManager.currentPlayerDeck.currentFormation;
        
        // 모든 슬롯(0~5)을 순회하면서 캐릭터가 있으면 생성
        for (int i = 0; i < 6; i++)
        {
            if (formation.ContainsKey(i)) // 해당 슬롯에 캐릭터가 있는지 확인
            {
                CreateFormationCharacter(formation[i], i); // 정확한 인덱스에 생성!
            }
        }
        
        // 슬롯 상태 업데이트
        for (int i = 0; i < formationSlots.Count; i++)
        {
            formationSlots[i].SetHasCharacter(formation.ContainsKey(i));
        }
        
        Debug.Log($"[ShopVisual] 편성 업데이트: {formationCharacters.Count}명");
    }
    
    private void CreateFormationCharacter(CharacterInstance data, int slotIndex)
    {
        Vector3 pos = positionManager.GetFormationSlotPosition(slotIndex);
        
        // 스프라이트 풀에서 가져오기
        GameObject charObj = PoolingManager.Instance.SpawnFromPool(formationCharacterSpriteTag, pos, Quaternion.identity);
        if (charObj == null)
        {
            Debug.LogError($"[ShopVisual] 풀에서 캐릭터를 가져올 수 없습니다: {formationCharacterSpriteTag}");
            return;
        }
        
        ShopCharacterSprite charSprite = charObj.GetComponent<ShopCharacterSprite>();
        if (charSprite != null)
        {
            charSprite.Initialize(data, ShopCharacterSprite.CharacterState.InFormation, slotIndex, this, formationCharacterSpriteTag);
            
            // UI 풀에서 가져오기
            GameObject uiObj = PoolingManager.Instance.SpawnFromPool(formationCharacterUITag, Vector3.zero, Quaternion.identity);
            if (uiObj != null)
            {
                ShopCharacterUI charUI = uiObj.GetComponent<ShopCharacterUI>();
                if (charUI != null)
                {
                    charUI.Initialize(data, charSprite, formationCharacterUITag);
                    charSprite.SetUI(charUI);
                }
            }
            
            formationCharacters[slotIndex] = charSprite;
        }
    }

    // ============================================
    // 구매 처리
    // ============================================
    
    public void TryPurchaseCharacter(ShopCharacterSprite character, ShopSlotSprite targetSlot)
    {
        if (shopSystem == null) return;
        
        int shopSlotIndex = character.GetSlotIndex();
        int formationSlotIndex = targetSlot.GetSlotIndex();
        
        // 이미 캐릭터가 있으면 실패
        if (targetSlot.HasCharacter())
        {
            Debug.Log("[ShopVisual] 편성 슬롯에 이미 캐릭터가 있습니다.");
            character.MoveTo(positionManager.GetShopSlotPosition(shopSlotIndex));
            return;
        }
        
        // CharacterInstance 직접 전달 (인덱스 문제 해결)
        CharacterInstance characterData = character.GetCharacterData();
        bool success = shopSystem.BuyCharacter(characterData, formationSlotIndex);
        
        if (success)
        {
            // 구매 성공
            Debug.Log($"[ShopVisual] 구매 성공: {characterData.name}");
            
            // 상점 슬롯에 Sale 표시
            if (shopSlotIndex < shopSlots.Count)
            {
                shopSlots[shopSlotIndex].ShowSale();
            }
            
            shopCharacters.Remove(shopSlotIndex);
            character.ReturnToPool();
            
            // 편성 업데이트
            UpdateFormation();
        }
        else
        {
            // 구매 실패 (골드 부족 등) - 원위치
            Debug.Log("[ShopVisual] 구매 실패 - 원위치 복귀");
            character.MoveTo(positionManager.GetShopSlotPosition(shopSlotIndex));
        }
    }

    // ============================================
    // 위치 교환 (✅ Dictionary 버전 - 정확한 슬롯!)
    // ============================================
    
    public void SwapFormationCharacters(int sourceIndex, int targetIndex)
    {
        if (gameManager == null || gameManager.currentPlayerDeck == null) return;
        
        var formation = gameManager.currentPlayerDeck.currentFormation;
        
        // 유효성 검사
        if (!formation.ContainsKey(sourceIndex))
        {
            Debug.LogWarning($"[ShopVisual] 소스 슬롯이 비어있음: {sourceIndex}");
            UpdateFormation();
            return;
        }
        
        // 같은 인덱스면 무시
        if (sourceIndex == targetIndex)
        {
            UpdateFormation();
            return;
        }
        
        // ✅ Dictionary 버전: 정확한 슬롯 교환!
        CharacterInstance sourceChar = formation[sourceIndex];
        
        if (formation.ContainsKey(targetIndex))
        {
            // 타겟 슬롯에 캐릭터가 있으면 → 교환
            CharacterInstance targetChar = formation[targetIndex];
            formation[sourceIndex] = targetChar;
            formation[targetIndex] = sourceChar;
            
            Debug.Log($"[ShopVisual] 위치 교환 완료: {sourceIndex} ↔ {targetIndex}");
        }
        else
        {
            // 타겟 슬롯이 비어있으면 → 이동
            formation.Remove(sourceIndex);
            formation[targetIndex] = sourceChar;
            
            Debug.Log($"[ShopVisual] 위치 이동 완료: {sourceIndex} → {targetIndex}");
        }
        
        // 편성 업데이트 (재생성)
        UpdateFormation();
    }

    // ============================================
    // 판매 처리
    // ============================================
    
    public void SellCharacter(ShopCharacterSprite character)
    {
        if (shopSystem == null) return;
        
        CharacterInstance data = character.GetCharacterData();
        int slotIndex = character.GetSlotIndex();
        
        Debug.Log($"[ShopVisual] 판매 시도: {data.name} (Slot: {slotIndex})");
        
        bool success = shopSystem.SellCharacter(data);
        
        if (success)
        {
            Debug.Log($"[ShopVisual] 판매 완료: {data.name}");
            
            formationCharacters.Remove(slotIndex);
            character.ReturnToPool();
            
            UpdateFormation();
        }
        else
        {
            Debug.Log("[ShopVisual] 판매 실패 - 원위치 복귀");
            character.MoveTo(positionManager.GetFormationSlotPosition(slotIndex));
        }
    }

    // ============================================
    // 판매 영역 표시/숨김
    // ============================================
    
    public void ShowSellZone()
    {
        if (sellZone != null)
        {
            sellZone.Show();
        }
    }
    
    public void HideSellZone()
    {
        if (sellZone != null)
        {
            sellZone.Hide();
        }
    }

    // ============================================
    // Public API
    // ============================================
    
    public void Initialize()
    {
        RefreshShop();
    }
}