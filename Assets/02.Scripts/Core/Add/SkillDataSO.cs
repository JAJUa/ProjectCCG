using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스킬 타입
/// </summary>
public enum SkillType
{
    Active,     // 능동 스킬 (턴 시작 시 발동)
    OnAttack,   // 공격 시 발동
    OnHit,      // 피격 시 발동
    OnDeath     // 사망 시 발동
}

/// <summary>
/// 스킬 타겟 타입
/// </summary>
public enum SkillTargetType
{
    Self,           // 자신
    SingleEnemy,    // 적 단일
    AllEnemies,     // 적 전체
    SingleAlly,     // 아군 단일
    AllAllies,      // 아군 전체
    Random,         // 랜덤
    BehindAllies,   // 뒤 n칸 아군
    FrontEnemy      // 앞에 있는 적 (첫 번째 생존자)
}

/// <summary>
/// 스킬 효과 타입
/// </summary>
public enum SkillEffectType
{
    Damage,         // 데미지
    Heal,           // 회복
    Buff,           // 버프
    Debuff,         // 디버프
    ChangeStat,     // 스탯 변경
    SyncStat,       // 스탯 동기화
    CloneAsGhost,   // 영혼으로 복사
    ResetGauge,     // 게이지 리셋
    ShuffleSpeed    // 속도 섞기
}

/// <summary>
/// 스킬 효과 데이터
/// </summary>
[System.Serializable]
public class SkillEffect
{
    public SkillEffectType effectType;
    
    [Header("수치 (baseValue: 고정값, scalingValue: n변수)")]
    public int baseValue;       // 고정값 (예: "속도 2 감소"의 2)
    public int scalingValue;    // n 변수 (진화 단계에 따라: 1성=1, 2성=2)
    public float multiplier;    // 배율 (예: "n×2"의 2)
    
    [Header("데미지/힐")]
    public int damageAmount;
    public int healAmount;
    
    [Header("버프/디버프")]
    public BuffType buffType;
    public int buffDuration;
    public int buffStack;
    
    [Header("스탯 변경")]
    public StatType statType;
    public int statAmount;
    
    [Header("특수 효과")]
    public int targetCount;     // 영향받을 대상 수
    public bool affectsSelf;    // 자신에게도 적용
}

/// <summary>
/// 스탯 타입
/// </summary>
public enum StatType
{
    Attack,
    Health,
    Speed
}

/// <summary>
/// 버프 타입
/// </summary>
public enum BuffType
{
    None,
    Freeze,         // 빙결 (속도 감소)
    Burn,           // 화상 (지속 데미지)
    Stun,           // 기절 (행동 불가)
    Poison,         // 독 (지속 데미지)
    Shield,         // 보호막
    Madness,        // 광기 (공격력 증가)
    Regeneration,   // 재생 (지속 회복)
    Lightning,      // 번개 (3중첩 시 기절)
    Soul,           // 영혼 (하루살이 - 공격받으면 즉사)
    SpeedToggle     // 속도 토글 (시승용 - 2배/0.5배 반복)
}

/// <summary>
/// 버프 데이터
/// </summary>
[System.Serializable]
public class BuffData
{
    public BuffType type;
    public int duration;  // 남은 턴 수
    public int stack;     // 중첩 수
    
    public BuffData(BuffType buffType, int dur, int stk)
    {
        type = buffType;
        duration = dur;
        stack = stk;
    }
}

/// <summary>
/// 스킬 데이터 ScriptableObject
/// </summary>
[CreateAssetMenu(fileName = "Skill_", menuName = "Game/Skill Data", order = 2)]
public class SkillDataSO : ScriptableObject
{
    [Header("기본 정보")]
    public string skillID;
    public string skillName;
    
    [TextArea(2, 4)]
    public string description;
    
    [Header("스킬 타입")]
    public SkillType skillType;
    public SkillTargetType targetType;
    
    [Header("우선순위")]
    [Tooltip("힐(-50~-10), 버프(-10~-5), 공격(0), 디버프(5~20), 추가공격(30~50)")]
    public int priority = 0;
    
    [Header("발동 조건")]
    [Range(0f, 1f)]
    public float activationChance = 1f; // 발동 확률
    
    [Header("스킬 효과")]
    public List<SkillEffect> effects = new List<SkillEffect>();
    
    [Header("비주얼")]
    public GameObject skillEffectPrefab;
    public AudioClip skillSound;
}