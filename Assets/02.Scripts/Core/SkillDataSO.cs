using System.Collections.Generic;
using UnityEngine;
using tools.Stats;

/// <summary>
/// 액티브 스킬 데이터 (공격 시 발동)
/// </summary>
[CreateAssetMenu(fileName = "Skill_", menuName = "Game/Skills/Active Skill", order = 2)]
public class SkillDataSO : ScriptableObject
{
    [Header("기본 정보")]
    public string skillID;
    public string skillName;
    [TextArea(2, 5)]
    public string description;
    public Sprite skillIcon;

    [Header("발동 조건")]
    public SkillTriggerType triggerType = SkillTriggerType.OnAttack;
    [Range(0f, 1f)]
    public float triggerChance = 1f; // 발동 확률
    public int cooldown = 0; // 쿨다운 (0 = 쿨다운 없음)

    [Header("타겟팅")]
    public SkillTargetType targetType = SkillTargetType.Enemy;
    public int maxTargets = 1;
    public bool canTargetSelf = false;

    [Header("효과")]
    public List<SkillEffect> effects = new List<SkillEffect>();

    [Header("비주얼")]
    public GameObject effectPrefab;
    public AudioClip soundEffect;
    public Color skillColor = Color.white;

    // 현재 쿨다운 (런타임)
    [System.NonSerialized]
    public int currentCooldown = 0;

    public bool CanUse()
    {
        return currentCooldown <= 0 && Random.value <= triggerChance;
    }

    public void StartCooldown()
    {
        currentCooldown = cooldown;
    }

    public void ReduceCooldown()
    {
        if (currentCooldown > 0)
            currentCooldown--;
    }
}

/// <summary>
/// 패시브 스킬 데이터 (상시 효과)
/// </summary>
[CreateAssetMenu(fileName = "Passive_", menuName = "Game/Skills/Passive Skill", order = 3)]
public class PassiveSkillDataSO : ScriptableObject
{
    [Header("기본 정보")]
    public string skillID;
    public string skillName;
    [TextArea(2, 5)]
    public string description;
    public Sprite skillIcon;

    [Header("발동 시점")]
    public PassiveTriggerType triggerType = PassiveTriggerType.Always;

    [Header("효과")]
    public List<PassiveEffect> effects = new List<PassiveEffect>();

    [Header("조건")]
    public List<SkillCondition> conditions = new List<SkillCondition>();
}

// ============================================
// 스킬 효과 데이터
// ============================================

[System.Serializable]
public class SkillEffect
{
    public SkillEffectType effectType;

    [Header("데미지/힐")]
    public DamageCalculationType damageCalcType = DamageCalculationType.Flat;
    public int flatValue = 10;
    [Range(0f, 5f)]
    public float percentValue = 0.5f;
    public StatType percentBasedOn = StatType.Attack;

    [Header("버프/디버프")]
    public BuffType buffType = BuffType.None;
    public int buffDuration = 2;
    public int buffStack = 1;

    [Header("스탯 변경")]
    public StatType statType = StatType.Attack;
    public EStatModifier modifierType = EStatModifier.Add;
    public float statChangeValue = 5f;
    public bool isPermanent = false;

    [Header("특수 효과")]
    public SpecialEffectType specialEffect = SpecialEffectType.None;
    public int specialValue = 0;
    public float specialFloatValue = 0f;
    
    [Header("특수 효과 - 추가")]
    public bool affectAllAllies = false; // 모든 아군에게 영향
    public bool affectSelf = false; // 자신에게 영향
    public int targetPosition = -1; // 뒤 n칸 캐릭터 (-1 = 무시)
    public ElementType grantElement = ElementType.None; // 부여할 속성
}

[System.Serializable]
public class PassiveEffect
{
    public PassiveEffectType effectType;

    [Header("스탯 증가")]
    public StatType statType = StatType.Attack;
    public EStatModifier modifierType = EStatModifier.Add;
    public float boostValue = 5f;

    [Header("조건부 효과")]
    public bool requiresCondition = false;
    public SkillCondition condition;
    
    [Header("특수 효과")]
    public SpecialEffectType specialEffect = SpecialEffectType.None;
    public float specialValue = 0f;
    public ElementType grantElement = ElementType.None;
    public int targetPosition = -1; // 뒤 n칸
    public bool affectAllAllies = false;
}

[System.Serializable]
public class SkillCondition
{
    public ConditionType conditionType;
    public ComparisonType comparison = ComparisonType.GreaterThan;
    public int value = 0;

    [Header("상태 조건")]
    public BuffType requiredBuff = BuffType.None;
    public ElementType requiredElement = ElementType.None;

    [Header("팀 조건")]
    public int minAlliesAlive = 0;
    public int maxAlliesAlive = 99;
}

// ============================================
// 열거형
// ============================================

[System.Serializable]
public class BuffData
{
    public BuffType type;
    public int duration;
    public int stack;

    public BuffData(BuffType type, int duration = -1, int stack = 1)
    {
        this.type = type;
        this.duration = duration;
        this.stack = stack;
    }
}

public enum BuffType
{
    None,
    Freeze,      // 빙결
    Burn,        // 화염
    Lightning,   // 번개
    Soul,        // 영혼
    Madness,     // 광기
    Stun         // 기절
}

public enum SkillTriggerType
{
    OnAttack,           // 공격 시
    OnHit,              // 피격 시
    OnKill,             // 적 처치 시
    OnTurnStart,        // 턴 시작 시
    OnTurnEnd,          // 턴 종료 시
    OnDeath,            // 사망 시
    OnAllyDeath,        // 아군 사망 시
    OnEnemyDeath,       // 적 사망 시
    OnHealthLow,        // 체력 낮을 때
    OnHealthFull,       // 체력 풀일 때
    OnAllyAttack,       // 아군 공격 시 (신규)
    GameStart           // 게임 시작 시 (신규)
}

public enum SkillTargetType
{
    Self,               // 자신
    Enemy,              // 적 1명
    AllEnemies,         // 적 전체
    Ally,               // 아군 1명
    AllAllies,          // 아군 전체
    RandomEnemy,        // 랜덤 적
    RandomAlly,         // 랜덤 아군
    LowestHPEnemy,      // 체력 가장 낮은 적
    LowestHPAlly,       // 체력 가장 낮은 아군
    HighestATKEnemy,    // 공격력 가장 높은 적
    FrontEnemy,         // 가장 앞 적
    BackEnemy,          // 가장 뒤 적
    Spirit,             // 신령 (신규)
    PositionBased       // 위치 기반 (신규)
}

public enum SkillEffectType
{
    Damage,             // 데미지
    Heal,               // 힐
    AddBuff,            // 버프 부여
    RemoveBuff,         // 버프 제거
    ChangeStat,         // 스탯 변경
    Summon,             // 소환
    Special,            // 특수 효과
    GrantElement,       // 속성 부여 (신규)
    SyncStat,           // 스탯 동기화 (신규)
    AddGold             // 골드 획득 (신규)
}

public enum PassiveTriggerType
{
    Always,             // 상시
    TurnStart,          // 턴 시작
    TurnEnd,            // 턴 종료
    OnAttacked,         // 피격 시
    OnAllyAttack,       // 아군 공격 시
    OnEnemyDeath,       // 적 사망 시
    GameStart,          // 게임 시작 시 (신규)
    OnSell,             // 판매 시 (신규)
    OnAllyReaction,     // 아군 재행동 시 (신규)
    OnSoulSummon,       // 영혼 소환 시 (신규)
    OnSoulDeath         // 영혼 사망 시 (신규)
}

public enum PassiveEffectType
{
    StatBoost,          // 스탯 증가
    DamageBoost,        // 데미지 증가
    DamageReduction,    // 데미지 감소
    SpeedBoost,         // 속도 증가
    LifeSteal,          // 흡혈
    Thorns,             // 가시
    Aura,               // 오라
    GrantElement,       // 속성 부여 (신규)
    GoldOnSell,         // 판매 시 골드 (신규)
    SpeedSync,          // 속도 동기화 (신규)
    SpeedShare,         // 속도 공유 (신규)
    ExtraAction,        // 추가 행동 (신규)
    StatSync            // 스탯 동기화 (신규)
}

public enum DamageCalculationType
{
    Flat,
    PercentAttack,
    PercentHealth,
    PercentSpeed,
    PercentTargetHealth,
    CurrentHealth,
    MissingHealth
}

public enum StatType
{
    Attack,
    Health,
    Speed,
    MaxHealth
}

public enum ComparisonType
{
    Equal,
    NotEqual,
    GreaterThan,
    LessThan,
    GreaterOrEqual,
    LessOrEqual
}

public enum ConditionType
{
    None,
    HealthPercent,
    HasBuff,
    HasElement,
    AlliesAlive,
    EnemiesAlive,
    TurnCount,
    IsSpirit,           // 신령인지 확인 (신규)
    GoldAmount          // 골드 량 (신규)
}

public enum SpecialEffectType
{
    None,
    Stun,               // 기절
    Silence,            // 침묵
    Taunt,              // 도발
    Stealth,            // 은신
    Immunity,           // 무적
    Revive,             // 부활
    Transform,          // 변신
    Clone,              // 복제
    ImmediateAction,    // 즉시 행동 (신규)
    ShuffleOrder,       // 행동 순서 섞기 (신규)
    TimeStop,           // 시간 정지 (신규)
    SpeedToggle,        // 속도 토글 (신규)
    RandomDamage,       // 랜덤 데미지 (신규)
    CopySoul,           // 영혼 복사 (신규)
    InheritStats        // 스탯 상속 (신규)
}