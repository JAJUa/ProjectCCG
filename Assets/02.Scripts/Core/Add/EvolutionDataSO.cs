using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ============================================
// 진화 조건 타입
// ============================================

public enum EvolutionConditionType
{
    StatThreshold,      // 특정 스탯이 일정 수치 이상
    AttributeCount,     // 특정 속성 캐릭터 n명 이상
    GoldAmount,         // 골드 n개 이상
    RefreshCount,       // 상점 새로고침 n번 이상
    SoulCreated,        // 영혼 캐릭터 n명 생성
    FormationFull,      // 편성이 6명 완료
    Always              // 조건 없음 (즉시 진화 가능)
}

// ============================================
// 진화 조건 클래스
// ============================================

[Serializable]
public class EvolutionCondition
{
    [Header("조건 타입")]
    public EvolutionConditionType conditionType;
    
    [Header("StatThreshold용")]
    public StatType statType;           // Attack, Health, Speed
    public int statThreshold;           // 요구 스탯 수치
    
    [Header("AttributeCount용")]
    public ElementType requiredElement; // 요구 속성
    public int requiredCount;           // 요구 개수
    
    [Header("GoldAmount용")]
    public int goldAmount;              // 요구 골드
    
    [Header("RefreshCount용")]
    public int refreshCount;            // 요구 새로고침 횟수
    
    [Header("SoulCreated용")]
    public int soulCount;               // 요구 영혼 생성 수
    
    /// <summary>
    /// 조건 체크 (PlayerDeckData로 변경)
    /// </summary>
    public bool CheckCondition(CharacterInstance character, PlayerDeckData deck)
    {
        switch (conditionType)
        {
            case EvolutionConditionType.StatThreshold:
                return CheckStatThreshold(character);
                
            case EvolutionConditionType.AttributeCount:
                return CheckAttributeCount(deck);
                
            case EvolutionConditionType.GoldAmount:
                return deck.gold >= goldAmount;
                
            case EvolutionConditionType.RefreshCount:
                return deck.totalRefreshCount >= refreshCount;
                
            case EvolutionConditionType.SoulCreated:
                return deck.totalSoulCreated >= soulCount;
                
            case EvolutionConditionType.FormationFull:
                return deck.GetFormationCount() >= 6;
                
            case EvolutionConditionType.Always:
                return true;
                
            default:
                return false;
        }
    }
    
    private bool CheckStatThreshold(CharacterInstance character)
    {
        switch (statType)
        {
            case StatType.Attack:
                return character.currentAttack >= statThreshold;
            case StatType.Health:
                return character.currentHealth >= statThreshold;
            case StatType.Speed:
                return character.currentSpeed >= statThreshold;
            default:
                return false;
        }
    }
    
    private bool CheckAttributeCount(PlayerDeckData deck)
    {
        int count = 0;
        
        // Dictionary<int, CharacterInstance> 순회
        foreach (var kvp in deck.currentFormation)
        {
            if (kvp.Value.elements.Contains(requiredElement))
            {
                count++;
            }
        }
        
        return count >= requiredCount;
    }
}

// ============================================
// 진화 데이터 ScriptableObject
// ============================================

[CreateAssetMenu(fileName = "Evolution_", menuName = "AutoBattler/Evolution Data")]
public class EvolutionDataSO : ScriptableObject
{
    [Header("진화 정보")]
    public EvolutionType fromType;      // 진화 전
    public EvolutionType toType;        // 진화 후
    
    [Header("진화 조건 (AND 조건)")]
    public List<EvolutionCondition> conditions = new List<EvolutionCondition>();
    
    [Header("진화 시 스탯 보너스")]
    public int bonusAttack = 0;
    public int bonusHealth = 0;
    public int bonusSpeed = 0;
    
    [Header("설명")]
    [TextArea(3, 5)]
    public string description;
    
    /// <summary>
    /// 진화 가능 여부 체크 (PlayerDeckData로 변경)
    /// </summary>
    public bool CanEvolve(CharacterInstance character, PlayerDeckData deck)
    {
        // 캐릭터 타입이 맞는지 확인
        if (character.evolutionType != fromType)
            return false;
        
        // 모든 조건 체크 (AND 조건)
        foreach (var condition in conditions)
        {
            if (!condition.CheckCondition(character, deck))
                return false;
        }
        
        return true;
    }
    
    /// <summary>
    /// 진화 실행
    /// </summary>
    public void ApplyEvolution(CharacterInstance character)
    {
        // 진화 타입 변경
        character.evolutionType = toType;
        
        // 스탯 보너스 적용
        character.currentAttack += bonusAttack;
        character.currentHealth += bonusHealth;
        character.currentSpeed += bonusSpeed;
        
        Debug.Log($"<color=yellow>[진화 완료]</color> {fromType} → {toType} " +
                  $"(ATK +{bonusAttack}, HP +{bonusHealth}, SPD +{bonusSpeed})");
    }
}

// ============================================
// 진화 매니저 (MonoBehaviour)
// ============================================

public class EvolutionManager : MonoBehaviour
{
    public static EvolutionManager Instance { get; private set; }
    
    private List<EvolutionDataSO> allEvolutions = new List<EvolutionDataSO>();
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            LoadAllEvolutions();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// Resources/Evolutions/ 폴더에서 모든 진화 데이터 로드
    /// </summary>
    private void LoadAllEvolutions()
    {
        allEvolutions = Resources.LoadAll<EvolutionDataSO>("Evolutions").ToList();
        Debug.Log($"[EvolutionManager] {allEvolutions.Count}개 진화 데이터 로드 완료");
    }
    
    /// <summary>
    /// 캐릭터의 가능한 진화 목록 반환 (PlayerDeckData로 변경)
    /// </summary>
    public List<EvolutionDataSO> GetAvailableEvolutions(CharacterInstance character, PlayerDeckData deck)
    {
        List<EvolutionDataSO> available = new List<EvolutionDataSO>();
        
        foreach (var evolution in allEvolutions)
        {
            if (evolution.CanEvolve(character, deck))
            {
                available.Add(evolution);
            }
        }
        
        return available;
    }
    
    /// <summary>
    /// 캐릭터 자동 진화 체크 및 실행 (PlayerDeckData로 변경)
    /// </summary>
    public bool TryEvolveCharacter(CharacterInstance character, PlayerDeckData deck)
    {
        var availableEvolutions = GetAvailableEvolutions(character, deck);
        
        if (availableEvolutions.Count > 0)
        {
            // 첫 번째 가능한 진화 실행
            var evolution = availableEvolutions[0];
            evolution.ApplyEvolution(character);
            
            Debug.Log($"<color=cyan>[자동 진화]</color> {character.name} → {evolution.toType}");
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 특정 진화 실행
    /// </summary>
    public void EvolveCharacter(CharacterInstance character, EvolutionDataSO evolution)
    {
        evolution.ApplyEvolution(character);
    }
}