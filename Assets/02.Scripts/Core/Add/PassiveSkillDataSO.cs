using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 패시브 트리거 타입
/// </summary>
public enum PassiveTriggerType
{
    OnGameStart,    // 게임 시작 시
    OnBuy,          // 구매 시
    OnSell,         // 판매 시
    OnRoundStart,   // 라운드 시작 시
    OnBattleStart,  // 전투 시작 시
    OnTurnStart,    // 턴 시작 시
    OnAttack,       // 공격 시
    OnHit,          // 피격 시
    OnDeath,        // 사망 시
    OnKill,         // 처치 시
    OnAllyDeath,    // 아군 사망 시
    OnBuffApplied,  // 버프 적용 시
    OnBuffRemoved   // 버프 제거 시
}

/// <summary>
/// 패시브 조건 타입
/// </summary>
public enum PassiveConditionType
{
    None,               // 조건 없음
    HealthBelow,        // 체력이 X% 이하
    HealthAbove,        // 체력이 X% 이상
    AllyCount,          // 아군 수가 X 이상
    EnemyCount,         // 적군 수가 X 이상
    HasBuff,            // 특정 버프 보유
    HasElement          // 특정 속성 보유
}

/// <summary>
/// 패시브 조건 데이터
/// </summary>
[System.Serializable]
public class PassiveCondition
{
    public PassiveConditionType conditionType;
    
    [Header("조건 값")]
    public float threshold;         // 체력 % 등
    public int count;               // 아군/적군 수
    public BuffType requiredBuff;   // 필요 버프
    public ElementType requiredElement; // 필요 속성
}

/// <summary>
/// 패시브 스킬 데이터 ScriptableObject
/// </summary>
[CreateAssetMenu(fileName = "Passive_", menuName = "Game/Passive Skill Data", order = 3)]
public class PassiveSkillDataSO : ScriptableObject
{
    [Header("기본 정보")]
    public string passiveID;
    public string passiveName;
    
    [TextArea(2, 4)]
    public string description;
    
    [Header("트리거")]
    public PassiveTriggerType triggerType;
    
    [Header("우선순위")]
    [Tooltip("동시 발동 시 실행 순서. 높을수록 먼저 실행. 음수는 데미지 적용 전 실행")]
    public int priority = 0;
    
    [Header("발동 조건")]
    public List<PassiveCondition> conditions = new List<PassiveCondition>();
    
    [Range(0f, 1f)]
    public float activationChance = 1f; // 발동 확률
    
    [Header("타겟")]
    public SkillTargetType targetType;
    
    [Header("효과")]
    public List<SkillEffect> effects = new List<SkillEffect>();
    
    [Header("특수 효과")]
    public bool isStackable = false;    // 중첩 가능 여부
    public int maxStack = 1;            // 최대 중첩 수
    
    [Header("비주얼")]
    public GameObject effectPrefab;
    public AudioClip effectSound;
}