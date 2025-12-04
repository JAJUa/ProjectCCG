using UnityEngine;

/// <summary>
/// 상점 및 편성 슬롯 위치 관리
/// BattlePositionManager 스타일로 월드 좌표 관리
/// </summary>
public class ShopPositionManager : MonoBehaviour
{
    [Header("Shop Slots (상점 4칸)")]
    public Vector3 shopAnchor = new Vector3(0f, 2f, 0f); // 상점 시작 위치
    public float shopSlotSpacing = 2f; // 슬롯 간격
    public int shopSlotCount = 4;
    
    [Header("Formation Slots (편성 6칸)")]
    public Vector3 formationAnchor = new Vector3(0f, -1f, 0f); // 편성 시작 위치 (상점 아래)
    public float formationSlotSpacing = 2f;
    public int formationSlotCount = 6;
    
    [Header("Sell Zone (판매 영역)")]
    public Vector3 sellZonePosition = new Vector3(-10f, 0f, 0f); // 화면 좌측
    public Vector2 sellZoneSize = new Vector2(2f, 4f);
    
    [Header("Character Sprite Settings")]
    public float characterYOffset = 0f; // 캐릭터가 슬롯 위에 표시될 오프셋

    // ============================================
    // 위치 계산
    // ============================================
    
    /// <summary>
    /// 상점 슬롯 위치 가져오기
    /// </summary>
    public Vector3 GetShopSlotPosition(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= shopSlotCount)
        {
            Debug.LogWarning($"[ShopPosition] 잘못된 상점 슬롯 인덱스: {slotIndex}");
            return shopAnchor;
        }
        
        // 중앙 정렬을 위한 오프셋 계산
        float totalWidth = (shopSlotCount - 1) * shopSlotSpacing;
        float startX = shopAnchor.x - (totalWidth / 2f);
        
        return new Vector3(
            startX + (slotIndex * shopSlotSpacing),
            shopAnchor.y + characterYOffset,
            0f
        );
    }
    
    /// <summary>
    /// 편성 슬롯 위치 가져오기
    /// </summary>
    public Vector3 GetFormationSlotPosition(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= formationSlotCount)
        {
            Debug.LogWarning($"[ShopPosition] 잘못된 편성 슬롯 인덱스: {slotIndex}");
            return formationAnchor;
        }
        
        // 중앙 정렬
        float totalWidth = (formationSlotCount - 1) * formationSlotSpacing;
        float startX = formationAnchor.x - (totalWidth / 2f);
        
        return new Vector3(
            startX + (slotIndex * formationSlotSpacing),
            formationAnchor.y + characterYOffset,
            0f
        );
    }
    
    /// <summary>
    /// 판매 영역 위치 가져오기
    /// </summary>
    public Vector3 GetSellZonePosition()
    {
        return sellZonePosition;
    }
    
    /// <summary>
    /// 판매 영역 크기 가져오기
    /// </summary>
    public Vector2 GetSellZoneSize()
    {
        return sellZoneSize;
    }

    // ============================================
    // 디버그 시각화
    // ============================================
    
    void OnDrawGizmos()
    {
        // 상점 슬롯
        Gizmos.color = Color.yellow;
        for (int i = 0; i < shopSlotCount; i++)
        {
            Vector3 pos = GetShopSlotPosition(i);
            Gizmos.DrawWireCube(pos, Vector3.one * 0.8f);
            
            #if UNITY_EDITOR
            UnityEditor.Handles.Label(pos + Vector3.up * 0.7f, $"Shop {i}");
            #endif
        }
        
        // 편성 슬롯
        Gizmos.color = Color.cyan;
        for (int i = 0; i < formationSlotCount; i++)
        {
            Vector3 pos = GetFormationSlotPosition(i);
            Gizmos.DrawWireCube(pos, Vector3.one * 0.8f);
            
            #if UNITY_EDITOR
            UnityEditor.Handles.Label(pos + Vector3.up * 0.7f, $"Form {i}");
            #endif
        }
        
        // 판매 영역
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(sellZonePosition, new Vector3(sellZoneSize.x, sellZoneSize.y, 0.1f));
        
        #if UNITY_EDITOR
        UnityEditor.Handles.Label(sellZonePosition + Vector3.up * (sellZoneSize.y / 2f + 0.5f), "SELL ZONE");
        #endif
    }
}