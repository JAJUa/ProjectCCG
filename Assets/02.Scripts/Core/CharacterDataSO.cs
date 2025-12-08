using System.Collections.Generic;
using UnityEngine;
using tools.Stats;

/// <summary>
/// 캐릭터 통계 (Stat 시스템 기반)
/// </summary>
[System.Serializable]
public class CharacterStats
{
    public Stat attack;
    public Stat health;
    public Stat speed;

    private int _baseAttack;
    private int _baseHealth;
    private int _baseSpeed;

    public int baseAttack => _baseAttack;
    public int baseHealth => _baseHealth;
    public int baseSpeed => _baseSpeed;

    public CharacterStats(int attackValue, int healthValue, int speedValue)
    {
        _baseAttack = attackValue;
        _baseHealth = healthValue;
        _baseSpeed = speedValue;

        attack = Stat.Create(attackValue);
        health = Stat.Create(healthValue);
        speed = Stat.Create(speedValue);
    }

    /// <summary>
    /// 스탯을 기본값으로 초기화
    /// </summary>
    public void ResetToBase()
    {
        attack.RemoveAllModifiers();
        health.RemoveAllModifiers();
        speed.RemoveAllModifiers();
    }

    /// <summary>
    /// 버프를 StatModifier로 적용
    /// </summary>
    public void ApplyBuffModifier(BuffData buff, int instanceID)
    {
        switch (buff.type)
        {
            case BuffType.Freeze:
                speed.AddModifier(new StatModifier(EStatModifier.Add, -2 * buff.stack, instanceID));
                break;
            case BuffType.Madness:
                attack.AddModifier(new StatModifier(EStatModifier.Multiply, 1.5f, instanceID));
                break;
        }
    }

    /// <summary>
    /// 버프 제거
    /// </summary>
    public void RemoveBuffModifier(int instanceID)
    {
        attack.RemoveAllModifiersFromInstanceID(instanceID);
        health.RemoveAllModifiersFromInstanceID(instanceID);
        speed.RemoveAllModifiersFromInstanceID(instanceID);
    }

    public CharacterStats Clone()
    {
        var clone = new CharacterStats(_baseAttack, _baseHealth, _baseSpeed);
        // 현재 체력은 별도 관리 (실제 체력 손실)
        clone.health.SetBaseValue(health.BaseValue);
        return clone;
    }
}

/// <summary>
/// 캐릭터 진화 조건
/// </summary>
[System.Serializable]
public class EvolutionRequirements
{
    public int attackThreshold;
    public int healthThreshold;
    public int speedThreshold;
    public List<string> requiredAttributes = new List<string>();
    public int requiredAttributeCount;

    public EvolutionRequirements Clone()
    {
        return new EvolutionRequirements
        {
            attackThreshold = this.attackThreshold,
            healthThreshold = this.healthThreshold,
            speedThreshold = this.speedThreshold,
            requiredAttributes = new List<string>(this.requiredAttributes),
            requiredAttributeCount = this.requiredAttributeCount
        };
    }
}

/// <summary>
/// 캐릭터 리소스 (비주얼, 사운드)
/// </summary>
[System.Serializable]
public class CharacterResources
{
    [Header("비주얼")]
    public Sprite characterSprite; // 배틀에서 사용할 단일 스프라이트
    public RuntimeAnimatorController animatorController;
    
    [Header("사운드")]
    public AudioClip attackSound;
    public AudioClip skillSound;
    public AudioClip deathSound;
}

/// <summary>
/// 캐릭터 데이터 ScriptableObject
/// Assets/Resources/Characters/ 폴더에 생성
/// </summary>
[CreateAssetMenu(fileName = "Character_", menuName = "Game/Character Data", order = 1)]
public class CharacterDataSO : ScriptableObject
{
    [Header("기본 정보")]
    public string characterID;
    public string characterName;
    public CharacterType characterType;
    public EvolutionType evolutionType;

    [Header("비주얼 & 사운드")]
    public CharacterResources resources;

    [Header("구매 비용")]
    public int buyCost = 3;

    [Header("기본 스탯")]
    public int baseAttack = 10;
    public int baseHealth = 15;
    public int baseSpeed = 8;

    [Header("진화 조건")]
    public EvolutionRequirements evolutionRequirements = new EvolutionRequirements
    {
        attackThreshold = 20,
        healthThreshold = 30,
        speedThreshold = 15,
        requiredAttributeCount = 3
    };

    [Header("스킬")]
    [TextArea(2, 4)]
    public string skillDescription;
    public List<SkillDataSO> skills = new List<SkillDataSO>();
    public List<PassiveSkillDataSO> passiveSkills = new List<PassiveSkillDataSO>();

    [Header("속성")]
    public List<ElementType> elements = new List<ElementType>();

    /// <summary>
    /// 런타임 캐릭터 인스턴스 생성
    /// </summary>
    public CharacterInstance CreateInstance()
    {
        return new CharacterInstance(this);
    }
}

/// <summary>
/// 런타임에서 사용하는 캐릭터 인스턴스
/// </summary>
[System.Serializable]
public class CharacterInstance
{
    [System.NonSerialized]
    public CharacterDataSO dataSource;

    [Header("기본 정보")]
    public string id;
    public string name;
    public CharacterType type;
    public EvolutionType evolutionType;
    public int buyCost;

    
    public CharacterStats stats;
    public EvolutionRequirements evolutionRequirements;

    public string skillDescription;
    public List<SkillDataSO> skills;
    public List<PassiveSkillDataSO> passiveSkills;
    public List<ElementType> elements;
    public List<BuffData> buffs = new List<BuffData>();

    // 하위 호환성을 위한 프로퍼티
    public int baseAttack => stats.baseAttack;
    public int baseHealth => stats.baseHealth;
    public int baseSpeed => stats.baseSpeed;

    [Header("현재 스탯")]
    public int currentAttack
    {
        get => Mathf.RoundToInt(stats.attack.Value);
        set => stats.attack.SetBaseValue(value);
    }

    public int currentHealth
    {
        get => Mathf.RoundToInt(stats.health.Value);
        set => stats.health.SetBaseValue(value);
    }

    public int currentSpeed
    {
        get => Mathf.RoundToInt(stats.speed.Value);
        set => stats.speed.SetBaseValue(value);
    }

    public int attackThreshold => evolutionRequirements.attackThreshold;
    public int healthThreshold => evolutionRequirements.healthThreshold;
    public int speedThreshold => evolutionRequirements.speedThreshold;

    public bool isAlive => currentHealth > 0;
    
    public float healthPercent => stats.health.Value / stats.baseHealth;

    /// <summary>
    /// CharacterDataSO로부터 인스턴스 생성
    /// </summary>
    public CharacterInstance(CharacterDataSO source)
    {
        InitializeFromSource(source);
    }

    /// <summary>
    /// 복사 생성자
    /// </summary>
    private CharacterInstance(CharacterInstance source)
    {
        CopyFrom(source);
    }

    private void InitializeFromSource(CharacterDataSO source)
    {
        dataSource = source;
        id = source.characterID;
        name = source.characterName;
        type = source.characterType;
        evolutionType = source.evolutionType;
        buyCost = source.buyCost;

        stats = new CharacterStats(source.baseAttack, source.baseHealth, source.baseSpeed);
        evolutionRequirements = source.evolutionRequirements.Clone();

        skillDescription = source.skillDescription;
        skills = new List<SkillDataSO>(source.skills);
        passiveSkills = new List<PassiveSkillDataSO>(source.passiveSkills);
        elements = new List<ElementType>(source.elements);
        buffs = new List<BuffData>();
    }

    private void CopyFrom(CharacterInstance source)
    {
        dataSource = source.dataSource;
        id = source.id;
        name = source.name;
        type = source.type;
        evolutionType = source.evolutionType;
        buyCost = source.buyCost;

        stats = source.stats.Clone();
        evolutionRequirements = source.evolutionRequirements.Clone();

        skillDescription = source.skillDescription;
        skills = new List<SkillDataSO>(source.skills);
        passiveSkills = new List<PassiveSkillDataSO>(source.passiveSkills);
        elements = new List<ElementType>(source.elements);

        buffs = new List<BuffData>();
        foreach (var buff in source.buffs)
        {
            buffs.Add(new BuffData(buff.type, buff.duration, buff.stack));
        }
    }

    /// <summary>
    /// 버프 적용 (Stat 시스템 활용)
    /// </summary>
    public void ApplyBuff(BuffData buff)
    {
        stats.ApplyBuffModifier(buff, buff.GetHashCode());
    }

    /// <summary>
    /// 버프 제거 (Stat 시스템 활용)
    /// </summary>
    public void RemoveBuff(BuffData buff)
    {
        stats.RemoveBuffModifier(buff.GetHashCode());
    }

    /// <summary>
    /// 깊은 복사
    /// </summary>
    public CharacterInstance Clone()
    {
        return new CharacterInstance(this);
    }
}

/// <summary>
/// 원소 타입
/// </summary>
public enum ElementType
{
    None,
    Ice,        // 빙결
    Fire,       // 화염
    Lightning,  // 번개
    Soul,       // 영혼
    Time,       // 시간
    Luck        // 행운
}

/// <summary>
/// 캐릭터 타입
/// </summary>
public enum CharacterType
{
    Spirit,      // 신령
    Follower     // 신도자
}

/// <summary>
/// 진화 타입
/// TODO: 진화타입을 Enum으로 사용하는 것은 기획자 입장에서 확장성 떨어짐
/// </summary>
public enum EvolutionType
{
    None,
    Swordsman,              // 검사
    BerserkerSwordsman,     // 광전사 (공격력)
    GuardianSwordsman,      // 수호자 (체력)
    WindSwordsman,          // 질풍검사 (속도)
    Mage,                   // 마법사
    IceMage,                // 빙결술사
    FireMage,               // 화염술사
    LightningMage,          // 번개술사
    Researcher,             // 연구자
    Alchemist,              // 연금술사
    Spiritist,              // 영혼술사
    Negotiator,             // 교섭가
    Clockmaker,             // 시계상
    Gambler                 // 도박사
}