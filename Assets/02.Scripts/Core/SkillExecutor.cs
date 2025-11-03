using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using tools.Stats;

/// <summary>
/// 스킬 실행 엔진
/// </summary>
public class SkillExecutor : MonoBehaviour
{
    public static SkillExecutor Instance { get; private set; }

    [Header("디버그")]
    public bool showDetailedLogs = true;

    // 특수 상태 추적
    private Dictionary<CharacterInstance, bool> speedToggleState = new Dictionary<CharacterInstance, bool>();
    private bool isProcessingAllyAttack = false; // 재귀 방지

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

    // ============================================
    // 액티브 스킬 실행
    // ============================================

    public void TryTriggerSkills(CharacterInstance caster, SkillTriggerType triggerType,
                                  List<CharacterInstance> allies, List<CharacterInstance> enemies,
                                  CharacterInstance specificTarget = null)
    {
        if (caster.skills == null || caster.skills.Count == 0) return;

        foreach (var skillData in caster.skills)
        {
            if (skillData.triggerType == triggerType && skillData.CanUse())
            {
                ExecuteSkill(skillData, caster, allies, enemies, specificTarget);
                skillData.StartCooldown();
            }
        }

        // OnAttack 트리거일 때 아군들의 OnAllyAttack 스킬도 발동
        if (triggerType == SkillTriggerType.OnAttack && !isProcessingAllyAttack)
        {
            isProcessingAllyAttack = true;
            foreach (var ally in allies)
            {
                if (ally != caster && ally.isAlive)
                {
                    TryTriggerSkills(ally, SkillTriggerType.OnAllyAttack, allies, enemies, specificTarget);
                }
            }
            isProcessingAllyAttack = false;
        }
    }

    private void ExecuteSkill(SkillDataSO skill, CharacterInstance caster,
                              List<CharacterInstance> allies, List<CharacterInstance> enemies,
                              CharacterInstance specificTarget = null)
    {
        if (showDetailedLogs)
        {
            Debug.Log($"<color=orange>✨ [스킬 발동]</color> {caster.name}의 <b>{skill.skillName}</b>");
            Debug.Log($"   효과: {skill.description}");
        }

        List<CharacterInstance> targets = SelectTargets(skill, caster, allies, enemies, specificTarget);

        if (targets.Count == 0)
        {
            if (showDetailedLogs)
                Debug.Log($"   타겟 없음 - 스킬 취소");
            return;
        }

        foreach (var target in targets)
        {
            ApplySkillEffects(skill, caster, target, allies, enemies);
        }

        if (skill.soundEffect != null)
        {
            //SoundManager.Instance?.PlaySFX(skill.soundEffect);
        }
    }

    private List<CharacterInstance> SelectTargets(SkillDataSO skill, CharacterInstance caster,
                                                   List<CharacterInstance> allies, List<CharacterInstance> enemies,
                                                   CharacterInstance specificTarget)
    {
        List<CharacterInstance> targets = new List<CharacterInstance>();
        List<CharacterInstance> candidates = null;

        switch (skill.targetType)
        {
            case SkillTargetType.Self:
                targets.Add(caster);
                break;

            case SkillTargetType.Spirit:
                // 신령 찾기
                var spirit = allies.FirstOrDefault(a => a.type == CharacterType.Spirit && a.isAlive);
                if (spirit != null)
                    targets.Add(spirit);
                break;

            case SkillTargetType.Enemy:
            case SkillTargetType.FrontEnemy:
                candidates = enemies.Where(e => e.isAlive).ToList();
                if (candidates.Count > 0)
                    targets.Add(candidates[0]);
                break;

            case SkillTargetType.AllEnemies:
                targets.AddRange(enemies.Where(e => e.isAlive));
                break;

            case SkillTargetType.Ally:
                candidates = allies.Where(a => a.isAlive && (skill.canTargetSelf || a != caster)).ToList();
                if (candidates.Count > 0)
                    targets.Add(candidates[Random.Range(0, candidates.Count)]);
                break;

            case SkillTargetType.AllAllies:
                targets.AddRange(allies.Where(a => a.isAlive));
                break;

            case SkillTargetType.RandomEnemy:
                candidates = enemies.Where(e => e.isAlive).ToList();
                for (int i = 0; i < Mathf.Min(skill.maxTargets, candidates.Count); i++)
                {
                    var target = candidates[Random.Range(0, candidates.Count)];
                    targets.Add(target);
                    candidates.Remove(target);
                }
                break;

            case SkillTargetType.LowestHPEnemy:
                candidates = enemies.Where(e => e.isAlive).OrderBy(e => e.currentHealth).ToList();
                targets.AddRange(candidates.Take(skill.maxTargets));
                break;

            case SkillTargetType.LowestHPAlly:
                candidates = allies.Where(a => a.isAlive).OrderBy(a => a.currentHealth).ToList();
                targets.AddRange(candidates.Take(skill.maxTargets));
                break;

            case SkillTargetType.HighestATKEnemy:
                candidates = enemies.Where(e => e.isAlive).OrderByDescending(e => e.currentAttack).ToList();
                targets.AddRange(candidates.Take(skill.maxTargets));
                break;

            case SkillTargetType.BackEnemy:
                candidates = enemies.Where(e => e.isAlive).ToList();
                if (candidates.Count > 0)
                    targets.Add(candidates[candidates.Count - 1]);
                break;
        }

        return targets;
    }

    private void ApplySkillEffects(SkillDataSO skill, CharacterInstance caster, CharacterInstance target,
                                    List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        foreach (var effect in skill.effects)
        {
            switch (effect.effectType)
            {
                case SkillEffectType.Damage:
                    ApplyDamage(effect, caster, target);
                    break;

                case SkillEffectType.Heal:
                    ApplyHeal(effect, caster, target);
                    break;

                case SkillEffectType.AddBuff:
                    ApplyBuff(effect, target);
                    break;

                case SkillEffectType.RemoveBuff:
                    RemoveBuff(effect, target);
                    break;

                case SkillEffectType.ChangeStat:
                    ChangeStat(effect, target);
                    break;

                case SkillEffectType.Summon:
                    SummonUnit(effect, caster, allies);
                    break;

                case SkillEffectType.GrantElement:
                    GrantElement(effect, target, allies, caster);
                    break;

                case SkillEffectType.SyncStat:
                    SyncStat(effect, caster, target, allies);
                    break;

                case SkillEffectType.AddGold:
                    AddGold(effect);
                    break;

                case SkillEffectType.Special:
                    ApplySpecialEffect(effect, caster, target, allies, enemies);
                    break;
            }
        }
    }

    // ============================================
    // 효과별 구현
    // ============================================

    private void ApplyDamage(SkillEffect effect, CharacterInstance caster, CharacterInstance target)
    {
        int damage = CalculateDamage(effect, caster, target);
        int prevHP = target.currentHealth;
        target.currentHealth -= damage;
        target.currentHealth = Mathf.Max(0, target.currentHealth);

        if (showDetailedLogs)
        {
            Debug.Log($"   → {target.name}에게 <color=red>{damage} 데미지</color>! " +
                     $"(HP: {prevHP} → {target.currentHealth})");
        }
    }

    private void ApplyHeal(SkillEffect effect, CharacterInstance caster, CharacterInstance target)
    {
        int heal = CalculateDamage(effect, caster, target);
        int prevHP = target.currentHealth;
        target.currentHealth += heal;
        target.currentHealth = Mathf.Min(target.baseHealth, target.currentHealth);

        if (showDetailedLogs)
        {
            Debug.Log($"   → {target.name}을(를) <color=green>{heal} 회복</color>! " +
                     $"(HP: {prevHP} → {target.currentHealth})");
        }
    }

    private void ApplyBuff(SkillEffect effect, CharacterInstance target)
    {
        var existingBuff = target.buffs.Find(b => b.type == effect.buffType);

        if (existingBuff != null)
        {
            existingBuff.stack += effect.buffStack;
            if (effect.buffDuration > 0)
                existingBuff.duration = Mathf.Max(existingBuff.duration, effect.buffDuration);
        }
        else
        {
            var newBuff = new BuffData(effect.buffType, effect.buffDuration, effect.buffStack);
            target.buffs.Add(newBuff);
            target.ApplyBuff(newBuff);
        }

        if (showDetailedLogs)
        {
            Debug.Log($"   → {target.name}에게 <color=yellow>{effect.buffType}</color> 부여! " +
                     $"(스택:{effect.buffStack}, 지속:{effect.buffDuration}턴)");
        }
    }

    private void RemoveBuff(SkillEffect effect, CharacterInstance target)
    {
        var buffsToRemove = target.buffs.FindAll(b => b.type == effect.buffType);
        
        foreach (var buff in buffsToRemove)
        {
            target.RemoveBuff(buff);
        }
        
        target.buffs.RemoveAll(b => b.type == effect.buffType);

        if (showDetailedLogs)
        {
            Debug.Log($"   → {target.name}의 <color=gray>{effect.buffType}</color> 제거!");
        }
    }

    private void ChangeStat(SkillEffect effect, CharacterInstance target)
    {
        float prevValue = 0;
        float newValue = 0;

        switch (effect.statType)
        {
            case StatType.Attack:
                prevValue = target.stats.attack.Value;
                if (effect.isPermanent)
                {
                    float newBaseValue = target.stats.attack.BaseValue;
                    
                    if (effect.modifierType == EStatModifier.Add)
                    {
                        newBaseValue += effect.statChangeValue;
                    }
                    else if (effect.modifierType == EStatModifier.Multiply)
                    {
                        newBaseValue *= effect.statChangeValue;
                    }
                    
                    target.stats.attack.SetBaseValue(newBaseValue);
                }
                else
                {
                    target.stats.attack.AddModifier(
                        new StatModifier(effect.modifierType, effect.statChangeValue, effect.GetHashCode())
                    );
                }
                newValue = target.stats.attack.Value;
                break;

            case StatType.Health:
                prevValue = target.currentHealth;
                target.currentHealth += Mathf.RoundToInt(effect.statChangeValue);
                target.currentHealth = Mathf.Clamp(target.currentHealth, 0, target.baseHealth);
                newValue = target.currentHealth;
                break;

            case StatType.Speed:
                prevValue = target.stats.speed.Value;
                if (effect.isPermanent)
                {
                    float newBaseValue = target.stats.speed.BaseValue;
                    
                    if (effect.modifierType == EStatModifier.Add)
                    {
                        newBaseValue += effect.statChangeValue;
                    }
                    else if (effect.modifierType == EStatModifier.Multiply)
                    {
                        newBaseValue *= effect.statChangeValue;
                    }
                    
                    target.stats.speed.SetBaseValue(newBaseValue);
                }
                else
                {
                    target.stats.speed.AddModifier(
                        new StatModifier(effect.modifierType, effect.statChangeValue, effect.GetHashCode())
                    );
                }
                newValue = target.stats.speed.Value;
                break;

            case StatType.MaxHealth:
                prevValue = target.stats.health.BaseValue;
                
                if (effect.modifierType == EStatModifier.Add)
                {
                    target.stats.health.SetBaseValue(target.stats.health.BaseValue + effect.statChangeValue);
                }
                else if (effect.modifierType == EStatModifier.Multiply)
                {
                    target.stats.health.SetBaseValue(target.stats.health.BaseValue * effect.statChangeValue);
                }
                
                newValue = target.stats.health.BaseValue;
                break;
        }

        if (showDetailedLogs)
        {
            string changeType = effect.isPermanent ? "영구" : "일시";
            string modType = effect.modifierType == EStatModifier.Add ? "+" : "×";
            Debug.Log($"   → {target.name}의 {effect.statType} {changeType} 변경! " +
                     $"({prevValue:F1} → {newValue:F1}) [{modType}{effect.statChangeValue}]");
        }
    }

    private void SummonUnit(SkillEffect effect, CharacterInstance caster, List<CharacterInstance> allies)
    {
        CharacterInstance summon = caster.Clone();
        summon.name = caster.name + " (소환)";
        summon.currentHealth = effect.specialValue > 0 ? effect.specialValue : 1;
        summon.buffs.Add(new BuffData(BuffType.Soul));

        allies.Add(summon);

        if (showDetailedLogs)
        {
            Debug.Log($"   → <color=magenta>{summon.name}</color> 소환!");
        }

        // 영혼 소환 이벤트 트리거
        TriggerSoulSummonEvent(allies);
    }

    private void GrantElement(SkillEffect effect, CharacterInstance target, List<CharacterInstance> allies, CharacterInstance caster)
    {
        if (effect.grantElement == ElementType.None) return;

        List<CharacterInstance> targets = new List<CharacterInstance>();

        if (effect.affectAllAllies)
        {
            targets.AddRange(allies.Where(a => a.isAlive));
        }
        else if (effect.targetPosition >= 0)
        {
            // 뒤 n칸 아군
            int casterIndex = allies.IndexOf(caster);
            if (casterIndex >= 0 && casterIndex + effect.targetPosition < allies.Count)
            {
                var posTarget = allies[casterIndex + effect.targetPosition];
                if (posTarget.isAlive)
                    targets.Add(posTarget);
            }
        }
        else
        {
            targets.Add(target);
        }

        foreach (var t in targets)
        {
            if (!t.elements.Contains(effect.grantElement))
            {
                t.elements.Add(effect.grantElement);
                if (showDetailedLogs)
                {
                    Debug.Log($"   → {t.name}에게 <color=cyan>{effect.grantElement}</color> 속성 부여!");
                }
            }
        }
    }

    private void SyncStat(SkillEffect effect, CharacterInstance caster, CharacterInstance target, List<CharacterInstance> allies)
    {
        // 신령 찾기
        var spirit = allies.FirstOrDefault(a => a.type == CharacterType.Spirit && a.isAlive);
        if (spirit == null) return;

        float spiritValue = 0;
        switch (effect.statType)
        {
            case StatType.Attack:
                spiritValue = spirit.currentAttack;
                target.currentAttack = Mathf.RoundToInt(spiritValue);
                break;
            case StatType.Health:
                spiritValue = spirit.currentHealth;
                target.currentHealth = Mathf.RoundToInt(spiritValue);
                break;
            case StatType.Speed:
                spiritValue = spirit.currentSpeed;
                target.currentSpeed = Mathf.RoundToInt(spiritValue);
                break;
        }

        if (showDetailedLogs)
        {
            Debug.Log($"   → {target.name}의 {effect.statType}을(를) 신령과 동기화! ({spiritValue})");
        }
    }

    private void AddGold(SkillEffect effect)
    {
        if (BackendGameManager.Instance != null)
        {
            BackendGameManager.Instance.AddGold(effect.specialValue);
            if (showDetailedLogs)
            {
                Debug.Log($"   → 골드 {effect.specialValue} 획득!");
            }
        }
    }

    private void ApplySpecialEffect(SkillEffect effect, CharacterInstance caster, CharacterInstance target,
                                     List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        switch (effect.specialEffect)
        {
            case SpecialEffectType.Stun:
                target.buffs.Add(new BuffData(BuffType.Stun, effect.specialValue));
                if (showDetailedLogs)
                    Debug.Log($"   → {target.name} <color=gray>기절</color>! ({effect.specialValue}턴)");
                break;

            case SpecialEffectType.Clone:
                CharacterInstance clone = caster.Clone();
                clone.name = caster.name + " (분신)";
                clone.currentHealth = caster.currentHealth / 2;
                allies.Add(clone);
                if (showDetailedLogs)
                    Debug.Log($"   → <color=cyan>{clone.name}</color> 생성!");
                break;

            case SpecialEffectType.ImmediateAction:
                // 신령 즉시 행동 (턴 시스템에서 처리 필요)
                if (showDetailedLogs)
                    Debug.Log($"   → <color=yellow>신령 즉시 행동!</color>");
                break;

            case SpecialEffectType.ShuffleOrder:
                // 행동 순서 섞기 (턴 시스템에서 처리 필요)
                if (showDetailedLogs)
                    Debug.Log($"   → <color=magenta>행동 순서 무작위 재배열!</color>");
                break;

            case SpecialEffectType.TimeStop:
                // 모든 유닛 n턴 행동 불가
                var allUnits = allies.Concat(enemies).Where(u => u.isAlive);
                foreach (var unit in allUnits)
                {
                    unit.buffs.Add(new BuffData(BuffType.Stun, effect.specialValue));
                }
                if (showDetailedLogs)
                    Debug.Log($"   → <color=gray>시간 정지! 모든 유닛 {effect.specialValue}턴 행동 불가</color>");
                break;

            case SpecialEffectType.SpeedToggle:
                // 속도 토글 (2배 증가 <-> 2배 감소)
                if (!speedToggleState.ContainsKey(caster))
                    speedToggleState[caster] = false;

                if (speedToggleState[caster])
                {
                    // 감소 상태 -> 증가
                    caster.currentSpeed *= 2;
                    speedToggleState[caster] = false;
                    if (showDetailedLogs)
                        Debug.Log($"   → {caster.name} 속도 2배 증가!");
                }
                else
                {
                    // 증가 상태 -> 감소
                    caster.currentSpeed /= 2;
                    speedToggleState[caster] = true;
                    if (showDetailedLogs)
                        Debug.Log($"   → {caster.name} 속도 2배 감소!");
                }
                break;

            case SpecialEffectType.RandomDamage:
                // 랜덤 데미지 (1~3)
                int randomDamage = Random.Range(1, 4);
                var randomTarget = enemies.Where(e => e.isAlive).OrderBy(x => Random.value).FirstOrDefault();
                if (randomTarget != null)
                {
                    randomTarget.currentHealth -= randomDamage;
                    randomTarget.currentHealth = Mathf.Max(0, randomTarget.currentHealth);
                    if (showDetailedLogs)
                        Debug.Log($"   → {randomTarget.name}에게 랜덤 데미지 {randomDamage}!");
                }
                break;

            case SpecialEffectType.CopySoul:
                // 체력 가장 낮은 아군 n명 복사하여 영혼 생성
                var lowestHP = allies.Where(a => a.isAlive)
                    .OrderBy(a => a.currentHealth)
                    .Take(effect.specialValue);

                foreach (var ally in lowestHP)
                {
                    CharacterInstance soul = ally.Clone();
                    soul.name = ally.name + " (영혼)";
                    soul.buffs.Add(new BuffData(BuffType.Soul));
                    allies.Add(soul);
                    if (showDetailedLogs)
                        Debug.Log($"   → <color=magenta>{soul.name}</color> 영혼 생성!");
                }

                TriggerSoulSummonEvent(allies);
                break;

            case SpecialEffectType.InheritStats:
                // 영혼 사망 시 스탯 상속 (턴 시스템에서 처리)
                if (showDetailedLogs)
                    Debug.Log($"   → <color=magenta>스탯 상속 준비</color>");
                break;
        }
    }

    // ============================================
    // 패시브 스킬 처리
    // ============================================

    public void ApplyPassiveSkills(CharacterInstance character, PassiveTriggerType triggerType,
                                    List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        if (character.passiveSkills == null || character.passiveSkills.Count == 0) return;

        foreach (var passive in character.passiveSkills)
        {
            if (passive.triggerType == triggerType || passive.triggerType == PassiveTriggerType.Always)
            {
                if (CheckConditions(passive.conditions, character, allies, enemies))
                {
                    ApplyPassiveEffects(passive, character, allies, enemies);
                }
            }
        }
    }

    private void ApplyPassiveEffects(PassiveSkillDataSO passive, CharacterInstance character,
                                          List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        foreach (var effect in passive.effects)
        {
            if (effect.requiresCondition && !CheckSingleCondition(effect.condition, character, allies, enemies))
            {
                continue;
            }

            switch (effect.effectType)
            {
                case PassiveEffectType.StatBoost:
                    ApplyStatBoost(effect, character);
                    break;

                case PassiveEffectType.DamageBoost:
                    ApplyStatBoost(effect, character);
                    break;

                case PassiveEffectType.SpeedBoost:
                    ApplyStatBoost(effect, character);
                    break;

                case PassiveEffectType.DamageReduction:
                    var healthEffect = new PassiveEffect
                    {
                        statType = StatType.Health,
                        modifierType = effect.modifierType,
                        boostValue = effect.boostValue
                    };
                    ApplyStatBoost(healthEffect, character);
                    break;

                case PassiveEffectType.GrantElement:
                    ApplyGrantElement(effect, character, allies);
                    break;

                case PassiveEffectType.SpeedSync:
                    ApplySpeedSync(effect, character, allies);
                    break;

                case PassiveEffectType.SpeedShare:
                    ApplySpeedShare(effect, allies);
                    break;

                case PassiveEffectType.StatSync:
                    ApplyStatSyncPassive(effect, character, allies);
                    break;

                case PassiveEffectType.ExtraAction:
                case PassiveEffectType.LifeSteal:
                case PassiveEffectType.Thorns:
                case PassiveEffectType.Aura:
                    if (showDetailedLogs)
                    {
                        Debug.Log($"      특수 효과: {effect.effectType} (값: {effect.boostValue})");
                    }
                    break;
            }

            if (showDetailedLogs)
            {
                Debug.Log($"   <color=cyan>⚡ [패시브 적용]</color> {character.name}의 {passive.skillName} - {effect.effectType}");
            }
        }
    }

    private void ApplyStatBoost(PassiveEffect effect, CharacterInstance character)
    {
        Stat targetStat = null;

        switch (effect.statType)
        {
            case StatType.Attack:
                targetStat = character.stats.attack;
                break;
            case StatType.Health:
            case StatType.MaxHealth:
                targetStat = character.stats.health;
                break;
            case StatType.Speed:
                targetStat = character.stats.speed;
                break;
        }

        if (targetStat != null)
        {
            var modifier = new StatModifier(
                effect.modifierType,
                effect.boostValue,
                effect.GetHashCode()
            );
            
            targetStat.AddModifier(modifier);

            if (showDetailedLogs)
            {
                string modType = effect.modifierType == EStatModifier.Add ? "+" : "×";
                Debug.Log($"      {effect.statType} {modType}{effect.boostValue} (최종: {targetStat.Value:F1})");
            }
        }
    }

    private void ApplyGrantElement(PassiveEffect effect, CharacterInstance character, List<CharacterInstance> allies)
    {
        if (effect.grantElement == ElementType.None) return;

        List<CharacterInstance> targets = new List<CharacterInstance>();

        if (effect.affectAllAllies)
        {
            targets.AddRange(allies.Where(a => a.isAlive));
        }
        else if (effect.targetPosition >= 0)
        {
            int charIndex = allies.IndexOf(character);
            if (charIndex >= 0 && charIndex + effect.targetPosition < allies.Count)
            {
                var target = allies[charIndex + effect.targetPosition];
                if (target.isAlive)
                    targets.Add(target);
            }
        }
        else
        {
            targets.Add(character);
        }

        foreach (var target in targets)
        {
            if (!target.elements.Contains(effect.grantElement))
            {
                target.elements.Add(effect.grantElement);
                if (showDetailedLogs)
                {
                    Debug.Log($"      {target.name}에게 {effect.grantElement} 속성 부여!");
                }
            }
        }
    }

    private void ApplySpeedSync(PassiveEffect effect, CharacterInstance character, List<CharacterInstance> allies)
    {
        // 신령 찾기
        var spirit = allies.FirstOrDefault(a => a.type == CharacterType.Spirit && a.isAlive);
        if (spirit != null)
        {
            character.currentSpeed = spirit.currentSpeed;
            if (showDetailedLogs)
            {
                Debug.Log($"      {character.name}의 속도를 신령과 동기화! ({spirit.currentSpeed})");
            }
        }
    }

    private void ApplySpeedShare(PassiveEffect effect, List<CharacterInstance> allies)
    {
        // 모든 아군의 속도 평균 계산
        var aliveAllies = allies.Where(a => a.isAlive).ToList();
        if (aliveAllies.Count == 0) return;

        float avgSpeed = (float)aliveAllies.Average(a => a.currentSpeed);
        
        foreach (var ally in aliveAllies)
        {
            ally.currentSpeed = Mathf.RoundToInt(avgSpeed);
        }

        if (showDetailedLogs)
        {
            Debug.Log($"      모든 아군 속도 공유! (평균: {avgSpeed:F1})");
        }
    }

    private void ApplyStatSyncPassive(PassiveEffect effect, CharacterInstance character, List<CharacterInstance> allies)
    {
        var spirit = allies.FirstOrDefault(a => a.type == CharacterType.Spirit && a.isAlive);
        if (spirit == null) return;

        switch (effect.statType)
        {
            case StatType.Attack:
                character.currentAttack = spirit.currentAttack;
                break;
            case StatType.Health:
                character.currentHealth = spirit.currentHealth;
                break;
            case StatType.Speed:
                character.currentSpeed = spirit.currentSpeed;
                break;
        }

        if (showDetailedLogs)
        {
            Debug.Log($"      {character.name}의 {effect.statType}을(를) 신령과 동기화!");
        }
    }

    // ============================================
    // 이벤트 트리거
    // ============================================

    private void TriggerSoulSummonEvent(List<CharacterInstance> allies)
    {
        foreach (var character in allies.Where(c => c.isAlive))
        {
            ApplyPassiveSkills(character, PassiveTriggerType.OnSoulSummon, allies, new List<CharacterInstance>());
        }
    }

    public void TriggerSoulDeathEvent(CharacterInstance deadSoul, List<CharacterInstance> allies)
    {
        foreach (var character in allies.Where(c => c.isAlive))
        {
            ApplyPassiveSkills(character, PassiveTriggerType.OnSoulDeath, allies, new List<CharacterInstance>());
        }
    }

    // ============================================
    // 조건 체크
    // ============================================

    private bool CheckConditions(List<SkillCondition> conditions, CharacterInstance character,
                                 List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        if (conditions == null || conditions.Count == 0) return true;

        foreach (var condition in conditions)
        {
            if (!CheckSingleCondition(condition, character, allies, enemies))
                return false;
        }

        return true;
    }

    private bool CheckSingleCondition(SkillCondition condition, CharacterInstance character,
                                      List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        switch (condition.conditionType)
        {
            case ConditionType.HealthPercent:
                float healthPercent = character.healthPercent * 100f;
                return Compare(healthPercent, condition.value, condition.comparison);

            case ConditionType.HasBuff:
                return character.buffs.Any(b => b.type == condition.requiredBuff);

            case ConditionType.AlliesAlive:
                int alliesAlive = allies.Count(a => a.isAlive);
                return alliesAlive >= condition.minAlliesAlive && alliesAlive <= condition.maxAlliesAlive;

            case ConditionType.IsSpirit:
                return character.type == CharacterType.Spirit;

            case ConditionType.GoldAmount:
                if (BackendGameManager.Instance != null)
                {
                    return Compare(BackendGameManager.Instance.currentPlayerDeck.gold, condition.value, condition.comparison);
                }
                return false;
        }

        return true;
    }

    private bool Compare(float value, float target, ComparisonType comparison)
    {
        switch (comparison)
        {
            case ComparisonType.Equal: return Mathf.Approximately(value, target);
            case ComparisonType.NotEqual: return !Mathf.Approximately(value, target);
            case ComparisonType.GreaterThan: return value > target;
            case ComparisonType.LessThan: return value < target;
            case ComparisonType.GreaterOrEqual: return value >= target;
            case ComparisonType.LessOrEqual: return value <= target;
        }
        return false;
    }

    // ============================================
    // 계산 유틸리티
    // ============================================

    private int CalculateDamage(SkillEffect effect, CharacterInstance caster, CharacterInstance target)
    {
        int result = 0;

        switch (effect.damageCalcType)
        {
            case DamageCalculationType.Flat:
                result = effect.flatValue;
                break;

            case DamageCalculationType.PercentAttack:
                result = Mathf.RoundToInt(caster.currentAttack * effect.percentValue);
                break;

            case DamageCalculationType.PercentHealth:
                result = Mathf.RoundToInt(caster.currentHealth * effect.percentValue);
                break;

            case DamageCalculationType.PercentSpeed:
                result = Mathf.RoundToInt(caster.currentSpeed * effect.percentValue);
                break;

            case DamageCalculationType.PercentTargetHealth:
                result = Mathf.RoundToInt(target.currentHealth * effect.percentValue);
                break;

            case DamageCalculationType.CurrentHealth:
                result = Mathf.RoundToInt(caster.currentHealth * effect.percentValue);
                break;

            case DamageCalculationType.MissingHealth:
                int missingHP = caster.baseHealth - caster.currentHealth;
                result = Mathf.RoundToInt(missingHP * effect.percentValue);
                break;
        }

        return Mathf.Max(1, result);
    }
}