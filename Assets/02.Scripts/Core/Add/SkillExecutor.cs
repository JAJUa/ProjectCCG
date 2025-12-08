using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 스킬 트리거 타입 (기존 호환)
/// </summary>
public enum SkillTriggerType
{
    OnGameStart,
    OnBattleStart,
    OnTurnStart,
    OnAttack,
    OnHit,
    OnDeath,
    OnKill,
    OnAllyDeath,
    OnEnemyDeath,
    OnSell,
    OnBuy,
    OnRoundStart
}

/// <summary>
/// 스킬 실행 시스템
/// </summary>
public class SkillExecutor : MonoBehaviour
{
    public static SkillExecutor Instance { get; private set; }
    
    // 🎯 스탯 동기화 추적 (실시간 연동)
    private Dictionary<CharacterInstance, CharacterInstance> syncedAttackTargets = new Dictionary<CharacterInstance, CharacterInstance>();
    private Dictionary<CharacterInstance, CharacterInstance> syncedHealthTargets = new Dictionary<CharacterInstance, CharacterInstance>();
    private Dictionary<CharacterInstance, CharacterInstance> syncedSpeedTargets = new Dictionary<CharacterInstance, CharacterInstance>();
    
    private void Awake()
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
    // 🎯 스킬 실행 메인 엔트리 포인트
    // ============================================
    
    /// <summary>
    /// 스킬 트리거 시도 (기존 호환)
    /// </summary>
    public void TryTriggerSkills(CharacterInstance character, SkillTriggerType triggerType, 
                                 List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        if (character.skills != null && character.skills.Count > 0)
        {
            foreach (var skill in character.skills)
            {
                if (ShouldTriggerSkill(skill, triggerType))
                {
                    if (BackendGameManager.Instance.GetRandomFloat() < skill.activationChance)
                    {
                        ExecuteSkill(skill, character, allies, enemies);
                    }
                }
            }
        }
        if (character.passiveSkills != null && character.passiveSkills.Count > 0)
        {
            foreach (var passive in character.passiveSkills)
            {
                if (ShouldTriggerPassive(passive, triggerType))
                {
                    if (BackendGameManager.Instance.GetRandomFloat() < passive.activationChance)
                    {
                        ExecutePassive(passive, character, allies, enemies);
                    }
                }
            }
        }
    }
    
    private bool ShouldTriggerSkill(SkillDataSO skill, SkillTriggerType triggerType)
    {
        switch (triggerType)
        {
            case SkillTriggerType.OnAttack:
                return skill.skillType == SkillType.OnAttack;
            case SkillTriggerType.OnHit:
                return skill.skillType == SkillType.OnHit;
            case SkillTriggerType.OnDeath:
                return skill.skillType == SkillType.OnDeath;
            default:
                return false;
        }
    }
    
    private bool ShouldTriggerPassive(PassiveSkillDataSO passive, SkillTriggerType triggerType)
    {
        switch (triggerType)
        {
            case SkillTriggerType.OnGameStart:
                return passive.triggerType == PassiveTriggerType.OnGameStart;
            case SkillTriggerType.OnBattleStart:
                return passive.triggerType == PassiveTriggerType.OnBattleStart;
            case SkillTriggerType.OnSell:
                return passive.triggerType == PassiveTriggerType.OnSell;
            case SkillTriggerType.OnAttack:
                return passive.triggerType == PassiveTriggerType.OnAttack;
            case SkillTriggerType.OnDeath:
                return passive.triggerType == PassiveTriggerType.OnDeath;
            case SkillTriggerType.OnAllyDeath:
                return passive.triggerType == PassiveTriggerType.OnAllyDeath;
            default:
                return false;
        }
    }
    
    // ============================================
    // 🎯 스킬 실행
    // ============================================
    
    private void ExecuteSkill(SkillDataSO skill, CharacterInstance caster, 
                             List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        Debug.Log($"<color=orange>[스킬 발동]</color> {caster.name}: {skill.skillName}");
        
        foreach (var effect in skill.effects)
        {
            ApplySkillEffect(effect, caster, allies, enemies, skill.priority);
        }
    }
    
    private void ExecutePassive(PassiveSkillDataSO passive, CharacterInstance owner,
                               List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        Debug.Log($"<color=cyan>[패시브 발동]</color> {owner.name}: {passive.passiveName}");
        
        foreach (var effect in passive.effects)
        {
            ApplySkillEffect(effect, owner, allies, enemies, passive.priority);
        }
    }
    
    // ============================================
    // 🎯 효과 적용 (거대 스위치)
    // ============================================
    
    private void ApplySkillEffect(SkillEffect effect, CharacterInstance caster,
                                  List<CharacterInstance> allies, List<CharacterInstance> enemies, int priority)
    {
        switch (effect.effectType)
        {
            case SkillEffectType.Damage:
                ApplyDamageEffect(effect, caster, allies, enemies);
                break;
                
            case SkillEffectType.Heal:
                ApplyHealEffect(effect, caster, allies, enemies);
                break;
                
            case SkillEffectType.Buff:
                ApplyBuffEffect(effect, caster, allies, enemies);
                break;
                
            case SkillEffectType.Debuff:
                ApplyDebuffEffect(effect, caster, allies, enemies);
                break;
                
            case SkillEffectType.ChangeStat:
                ApplyStatChangeEffect(effect, caster, allies, enemies);
                break;
                
            case SkillEffectType.SyncStat:
                ApplySyncStatEffect(effect, caster, allies);
                break;
                
            case SkillEffectType.CloneAsGhost:
                ApplyCloneAsGhostEffect(effect, caster, allies);
                break;
                
            case SkillEffectType.ResetGauge:
                ApplyResetGaugeEffect(effect, caster, allies);
                break;
                
            case SkillEffectType.ShuffleSpeed:
                ApplyShuffleSpeedEffect(effect, allies, enemies);
                break;
        }
    }
    
    // ============================================
    // 🎯 개별 효과 구현
    // ============================================
    
    // 데미지 효과
    private void ApplyDamageEffect(SkillEffect effect, CharacterInstance caster,
                                   List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        int damage = effect.damageAmount + (effect.scalingValue * GetTier(caster));
        damage = Mathf.RoundToInt(damage * effect.multiplier);
        
        var targets = GetTargets(effect, caster, allies, enemies);
        
        foreach (var target in targets)
        {
            target.currentHealth -= damage;
            Debug.Log($"  → {target.name}에게 {damage} 데미지!");
        }
    }
    
    // 힐 효과
    private void ApplyHealEffect(SkillEffect effect, CharacterInstance caster,
                                List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        int heal = effect.healAmount + (effect.scalingValue * GetTier(caster));
        heal = Mathf.RoundToInt(heal * effect.multiplier);
        
        var targets = GetTargets(effect, caster, allies, enemies);
        
        foreach (var target in targets)
        {
            int prevHP = target.currentHealth;
            target.currentHealth += heal;
            target.currentHealth = Mathf.Min(target.currentHealth, target.baseHealth);
            Debug.Log($"  → {target.name} 회복: {prevHP} → {target.currentHealth}");
        }
    }
    
    // 버프 효과
    private void ApplyBuffEffect(SkillEffect effect, CharacterInstance caster,
                                List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        var targets = GetTargets(effect, caster, allies, enemies);
        
        foreach (var target in targets)
        {
            int stack = effect.buffStack + (effect.scalingValue * GetTier(caster));
            
            var existingBuff = target.buffs.Find(b => b.type == effect.buffType);
            if (existingBuff != null)
            {
                existingBuff.stack += stack;
                existingBuff.duration = Mathf.Max(existingBuff.duration, effect.buffDuration);
            }
            else
            {
                var newBuff = new BuffData(effect.buffType, effect.buffDuration, stack);
                target.buffs.Add(newBuff);
                target.ApplyBuff(newBuff);
            }
            
            Debug.Log($"  → {target.name}에게 {effect.buffType} 버프 부여! (스택: {stack})");
            
            // 🎯 번개 3중첩 시 기절
            if (effect.buffType == BuffType.Lightning)
            {
                CheckLightningStun(target);
            }
        }
    }
    
    // 디버프 효과 (버프와 동일하지만 적에게)
    private void ApplyDebuffEffect(SkillEffect effect, CharacterInstance caster,
                                   List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        ApplyBuffEffect(effect, caster, allies, enemies);
    }
    
    // 스탯 변경 효과
    private void ApplyStatChangeEffect(SkillEffect effect, CharacterInstance caster,
                                      List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        int value = effect.baseValue + (effect.scalingValue * GetTier(caster));
        value = Mathf.RoundToInt(value * effect.multiplier);
        
        var targets = GetTargets(effect, caster, allies, enemies);
        
        foreach (var target in targets)
        {
            switch (effect.statType)
            {
                case StatType.Attack:
                    target.currentAttack += value;
                    Debug.Log($"  → {target.name} 공격력: {target.currentAttack - value} → {target.currentAttack}");
                    break;
                    
                case StatType.Health:
                    target.currentHealth += value;
                    Debug.Log($"  → {target.name} 체력: {target.currentHealth - value} → {target.currentHealth}");
                    break;
                    
                case StatType.Speed:
                    target.currentSpeed += value;
                    Debug.Log($"  → {target.name} 속도: {target.currentSpeed - value} → {target.currentSpeed}");
                    break;
            }
        }
    }
    
    // 🎯 스탯 동기화 (실시간 연동)
    private void ApplySyncStatEffect(SkillEffect effect, CharacterInstance caster, List<CharacterInstance> allies)
    {
        // 신령 찾기
        var spirit = allies.FirstOrDefault(c => c.type == CharacterType.Spirit && c.isAlive);
        
        if (spirit == null)
        {
            Debug.LogWarning("  ⚠️ 신령을 찾을 수 없습니다!");
            return;
        }
        
        // 동기화 등록
        switch (effect.statType)
        {
            case StatType.Attack:
                syncedAttackTargets[caster] = spirit;
                caster.currentAttack = spirit.currentAttack;
                Debug.Log($"  → {caster.name}의 공격력이 {spirit.name}과 동기화! ({spirit.currentAttack})");
                break;
                
            case StatType.Health:
                syncedHealthTargets[caster] = spirit;
                caster.currentHealth = spirit.currentHealth;
                Debug.Log($"  → {caster.name}의 체력이 {spirit.name}과 동기화! ({spirit.currentHealth})");
                break;
                
            case StatType.Speed:
                syncedSpeedTargets[caster] = spirit;
                caster.currentSpeed = spirit.currentSpeed;
                Debug.Log($"  → {caster.name}의 속도가 {spirit.name}과 동기화! ({spirit.currentSpeed})");
                break;
        }
    }
    
    // 🎯 영혼으로 복사
    private void ApplyCloneAsGhostEffect(SkillEffect effect, CharacterInstance caster, List<CharacterInstance> allies)
    {
        int count = effect.targetCount + (effect.scalingValue * GetTier(caster));
        
        // 체력 가장 낮은 아군 찾기
        var sortedAllies = allies.Where(c => c.isAlive && c != caster)
                                 .OrderBy(c => c.currentHealth)
                                 .Take(count)
                                 .ToList();
        
        foreach (var target in sortedAllies)
        {
            // 영혼 복사본 생성
            var ghost = target.Clone();
            ghost.name = $"{target.name} (영혼)";
            ghost.buffs.Add(new BuffData(BuffType.Soul, 9999, 1)); // 영혼 버프 (공격받으면 즉사)
            
            allies.Add(ghost);
            
            // PlayerDeck 카운트 증가
            if (BackendGameManager.Instance != null)
            {
                BackendGameManager.Instance.currentPlayerDeck.IncrementSoulCreated();
            }
            
            Debug.Log($"  → <color=magenta>{target.name}을(를) 영혼으로 복사!</color>");
        }
    }
    
    // 🎯 게이지 리셋 (신령 재행동)
    private void ApplyResetGaugeEffect(SkillEffect effect, CharacterInstance caster, List<CharacterInstance> allies)
    {
        // 신령 찾기
        var spirit = allies.FirstOrDefault(c => c.type == CharacterType.Spirit && c.isAlive);
        
        if (spirit == null) return;
        
        // BattleSystem에 게이지 100으로 설정 요청
        var battleSystem = FindObjectOfType<BattleSystem>();
        if (battleSystem != null)
        {
            battleSystem.SetActionGauge(spirit, 100f);
            Debug.Log($"  → <color=cyan>{spirit.name}의 게이지를 100으로!</color>");
        }
    }
    
    // 🎯 속도 섞기
    private void ApplyShuffleSpeedEffect(SkillEffect effect, List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        var allCharacters = new List<CharacterInstance>();
        allCharacters.AddRange(allies.Where(c => c.isAlive));
        allCharacters.AddRange(enemies.Where(c => c.isAlive));
        
        // 모든 속도 수집
        var speeds = allCharacters.Select(c => c.currentSpeed).ToList();
        
        // 셔플
        for (int i = speeds.Count - 1; i > 0; i--)
        {
            int j = BackendGameManager.Instance.GetRandomInt(0, i + 1);
            int temp = speeds[i];
            speeds[i] = speeds[j];
            speeds[j] = temp;
        }
        
        // 재배정
        for (int i = 0; i < allCharacters.Count; i++)
        {
            allCharacters[i].currentSpeed = speeds[i];
        }
        
        Debug.Log("  → <color=yellow>모든 유닛의 속도가 무작위로 섞였습니다!</color>");
    }
    
    // ============================================
    // 🎯 타겟 선택
    // ============================================
    
    private List<CharacterInstance> GetTargets(SkillEffect effect, CharacterInstance caster,
                                               List<CharacterInstance> allies, List<CharacterInstance> enemies)
    {
        // TODO: SkillTargetType에 따라 타겟 선택
        // 지금은 임시로 빈 리스트 반환
        return new List<CharacterInstance>();
    }
    
    // 🎯 개선된 타겟 선택 (SkillTargetType 기반)
    private List<CharacterInstance> GetTargetsByType(SkillTargetType targetType, CharacterInstance caster,
                                                     List<CharacterInstance> allies, List<CharacterInstance> enemies,
                                                     int targetCount = 1)
    {
        List<CharacterInstance> targets = new List<CharacterInstance>();
        
        switch (targetType)
        {
            case SkillTargetType.Self:
                targets.Add(caster);
                break;
                
            case SkillTargetType.SingleEnemy:
                var aliveEnemies = enemies.Where(c => c.isAlive).ToList();
                if (aliveEnemies.Count > 0)
                {
                    int randIdx = BackendGameManager.Instance.GetRandomInt(0, aliveEnemies.Count);
                    targets.Add(aliveEnemies[randIdx]);
                }
                break;
                
            case SkillTargetType.AllEnemies:
                targets.AddRange(enemies.Where(c => c.isAlive));
                break;
                
            case SkillTargetType.SingleAlly:
                var aliveAllies = allies.Where(c => c.isAlive && c != caster).ToList();
                if (aliveAllies.Count > 0)
                {
                    int randIdx = BackendGameManager.Instance.GetRandomInt(0, aliveAllies.Count);
                    targets.Add(aliveAllies[randIdx]);
                }
                break;
                
            case SkillTargetType.AllAllies:
                targets.AddRange(allies.Where(c => c.isAlive));
                break;
                
            case SkillTargetType.BehindAllies:
                // 🎯 뒤 n칸 아군 (편성 순서 기준)
                int casterIndex = allies.IndexOf(caster);
                for (int i = casterIndex + 1; i < allies.Count && i < casterIndex + 1 + targetCount; i++)
                {
                    if (allies[i].isAlive)
                    {
                        targets.Add(allies[i]);
                    }
                }
                break;
                
            case SkillTargetType.FrontEnemy:
                // 🎯 앞에 있는 적 (첫 번째 생존자)
                var firstEnemy = enemies.FirstOrDefault(c => c.isAlive);
                if (firstEnemy != null)
                {
                    targets.Add(firstEnemy);
                }
                break;
                
            case SkillTargetType.Random:
                var allAlive = allies.Concat(enemies).Where(c => c.isAlive).ToList();
                for (int i = 0; i < targetCount && allAlive.Count > 0; i++)
                {
                    int randIdx = BackendGameManager.Instance.GetRandomInt(0, allAlive.Count);
                    targets.Add(allAlive[randIdx]);
                    allAlive.RemoveAt(randIdx);
                }
                break;
        }
        
        return targets;
    }

    // ============================================
    // 🎯 특수 스킬 메서드들
    // ============================================

    /// <summary>
    /// 시간 공명자: 행동 시, 자신 속도 2 감소, 나머지 아군 속도 n×2 상승
    /// </summary>
    public void Skill_TimeResonance(CharacterInstance caster, List<CharacterInstance> allies, int tier)
    {
        // 자신 속도 2 감소
        caster.currentSpeed -= 2;
        Debug.Log($"  → {caster.name} 속도 감소: {caster.currentSpeed + 2} → {caster.currentSpeed}");
        
        // 나머지 아군 속도 증가
        int bonus = tier * 2; // n×2
        foreach (var ally in allies.Where(c => c.isAlive && c != caster))
        {
            ally.currentSpeed += bonus;
            Debug.Log($"  → {ally.name} 속도 증가: {ally.currentSpeed - bonus} → {ally.currentSpeed}");
        }
    }

    /// <summary>
    /// 시계태엽 병사: 행동 시, n% 확률로 신령 다음 행동 즉시 진행
    /// </summary>
    public void Skill_ClockworkSoldier(CharacterInstance caster, List<CharacterInstance> allies, int tier)
    {
        float chance = tier * 0.01f; // n%
        
        if (BackendGameManager.Instance.GetRandomFloat() < chance)
        {
            var spirit = allies.FirstOrDefault(c => c.type == CharacterType.Spirit && c.isAlive);
            
            if (spirit != null)
            {
                ApplyResetGaugeEffect(new SkillEffect(), caster, allies);
                Debug.Log($"  ✨ <color=cyan>시계태엽 발동! {spirit.name} 즉시 행동!</color>");
            }
        }
    }

    /// <summary>
    /// 시승: 행동 시, 신령 속도 2배 증가/다음 행동 시 2배 감소 반복 (토글)
    /// </summary>
    public void Skill_SpeedToggle(CharacterInstance caster, List<CharacterInstance> allies)
    {
        var spirit = allies.FirstOrDefault(c => c.type == CharacterType.Spirit && c.isAlive);
        
        if (spirit == null) return;
        
        var toggleBuff = spirit.buffs.Find(b => b.type == BuffType.SpeedToggle);
        
        if (toggleBuff == null || toggleBuff.stack == 0)
        {
            // 2배 증가
            int prevSpeed = spirit.currentSpeed;
            spirit.currentSpeed *= 2;
            
            // 토글 버프 추가 (stack=1: 현재 2배 상태)
            spirit.buffs.Add(new BuffData(BuffType.SpeedToggle, 9999, 1));
            
            Debug.Log($"  → {spirit.name} 속도 2배: {prevSpeed} → {spirit.currentSpeed}");
        }
        else
        {
            // 0.5배 감소 (원래대로)
            int prevSpeed = spirit.currentSpeed;
            spirit.currentSpeed /= 2;
            
            // 토글 상태 변경 (stack=0: 원래 상태)
            toggleBuff.stack = 0;
            
            Debug.Log($"  → {spirit.name} 속도 감소: {prevSpeed} → {spirit.currentSpeed}");
        }
    }

    /// <summary>
    /// 시정: 행동 시, 모든 유닛 n턴 행동 불가 (기절)
    /// </summary>
    public void Skill_TimeStop(List<CharacterInstance> allies, List<CharacterInstance> enemies, int tier)
    {
        int duration = tier; // n턴
        
        var allUnits = allies.Concat(enemies).Where(c => c.isAlive);
        
        foreach (var unit in allUnits)
        {
            var stunBuff = new BuffData(BuffType.Stun, duration, 1);
            unit.buffs.Add(stunBuff);
            unit.ApplyBuff(stunBuff);
        }
        
        Debug.Log($"  ⏸️ <color=gray>시정 발동! 모든 유닛 {duration}턴 기절!</color>");
    }

    /// <summary>
    /// 운명의 딜러: 행동 시, n% 확률로 추가 공격 (재귀)
    /// </summary>
    public void Skill_FortuneDealerAttack(CharacterInstance caster, List<CharacterInstance> enemies, int tier)
    {
        float chance = tier * 0.01f; // n%
        
        if (BackendGameManager.Instance.GetRandomFloat() < chance)
        {
            Debug.Log($"  🎲 <color=yellow>운명의 딜러 발동! 추가 공격!</color>");
            
            var aliveEnemies = enemies.Where(c => c.isAlive).ToList();
            
            if (aliveEnemies.Count > 0)
            {
                int randIndex = BackendGameManager.Instance.GetRandomInt(0, aliveEnemies.Count);
                var target = aliveEnemies[randIndex];
            
                int damage = caster.currentAttack;
                target.currentHealth -= damage;
                Debug.Log($"  → {target.name}에게 {damage} 추가 데미지!");
                
                // 재귀 (추가 공격에도 확률 적용)
                Skill_FortuneDealerAttack(caster, enemies, tier);
            }
        }
    }

    /// <summary>
    /// 질풍의 신관: 아군 행동 시, n% 확률로 해당 아군 재행동
    /// </summary>
    public void Passive_WindPriestess(CharacterInstance actingAlly, List<CharacterInstance> allies, int tier)
    {
        float chance = tier * 0.01f; // n%
        
        if (BackendGameManager.Instance.GetRandomFloat() < chance)
        {
            Debug.Log($"  🌪️ <color=cyan>질풍의 신관 발동! {actingAlly.name} 재행동!</color>");
            
            var battleSystem = FindObjectOfType<BattleSystem>();
            if (battleSystem != null)
            {
                battleSystem.SetActionGauge(actingAlly, 100f);
            }
        }
    }

    /// <summary>
    /// 순풍의 무녀: 신령 행동 시, n% 확률로 신령 재행동, 재행동 시 공격력 n% 감소
    /// </summary>
    public void Passive_FavorableWindMaiden(CharacterInstance spirit, int tier)
    {
        float chance = tier * 0.01f; // n%
        
        if (BackendGameManager.Instance.GetRandomFloat() < chance)
        {
            Debug.Log($"  🌸 <color=cyan>순풍의 무녀 발동! {spirit.name} 재행동!</color>");
            
            // 재행동 시 공격력 감소
            int attackReduction = Mathf.RoundToInt(spirit.currentAttack * (tier * 0.01f));
            spirit.currentAttack -= attackReduction;
            
            Debug.Log($"  → 공격력 감소: {spirit.currentAttack + attackReduction} → {spirit.currentAttack}");
            
            var battleSystem = FindObjectOfType<BattleSystem>();
            if (battleSystem != null)
            {
                battleSystem.SetActionGauge(spirit, 100f);
            }
        }
    }

    /// <summary>
    /// 빙결/화염/번개 전도사: 적 상태이상 수에 따라 아군 공격력 n% 상승
    /// </summary>
    public void Passive_ElementalPreacher(BuffType targetBuffType, List<CharacterInstance> allies, List<CharacterInstance> enemies, int tier)
    {
        int debuffCount = 0;
        
        foreach (var enemy in enemies.Where(c => c.isAlive))
        {
            if (enemy.buffs.Any(b => b.type == targetBuffType))
            {
                debuffCount++;
            }
        }
        
        if (debuffCount > 0)
        {
            float bonusPercent = tier * 0.01f * debuffCount; // n% × count
            
            foreach (var ally in allies.Where(c => c.isAlive))
            {
                int prevAttack = ally.currentAttack;
                ally.currentAttack = Mathf.RoundToInt(prevAttack * (1 + bonusPercent));
                Debug.Log($"  → {ally.name} 공격력 증가: {prevAttack} → {ally.currentAttack} (+{bonusPercent * 100:F0}%)");
            }
        }
    }

    /// <summary>
    /// 심판의 전도자: 행동 시, 랜덤 적 n명에게 공격력 비례 번개 추가공격
    /// </summary>
    public void Skill_JudgmentPreacher(CharacterInstance caster, List<CharacterInstance> enemies, int tier)
    {
        int targetCount = tier; // n명
        
        var aliveEnemies = enemies.Where(c => c.isAlive).ToList();
        
        // 랜덤으로 n명 선택
        for (int i = 0; i < targetCount && aliveEnemies.Count > 0; i++)
        {
            int randIndex = BackendGameManager.Instance.GetRandomInt(0, aliveEnemies.Count);
            var enemy = aliveEnemies[randIndex];
            aliveEnemies.RemoveAt(randIndex); // 중복 선택 방지
        
            int damage = caster.currentAttack;
            enemy.currentHealth -= damage;
        
            // 번개 부여
            var lightningBuff = new BuffData(BuffType.Lightning, 3, 1);
            enemy.buffs.Add(lightningBuff);
            enemy.ApplyBuff(lightningBuff);
        
            Debug.Log($"  ⚡ {enemy.name}에게 번개 추가공격! ({damage} 데미지 + 번개)");
        
            CheckLightningStun(enemy);
        }
    }

    /// <summary>
    /// 폭뢰의 주교: 적 기절 상태일 경우 공격력 비례 추가공격
    /// </summary>
    public void Passive_ThunderBishop(CharacterInstance target, CharacterInstance attacker)
    {
        if (target.buffs.Any(b => b.type == BuffType.Stun))
        {
            int extraDamage = attacker.currentAttack;
            target.currentHealth -= extraDamage;
            
            Debug.Log($"  💥 <color=yellow>폭뢰의 주교 발동! 기절한 {target.name}에게 추가 {extraDamage} 데미지!</color>");
        }
    }

    /// <summary>
    /// 영겁의 사제: 사망 시, 자신의 스탯을 n명의 영혼에 균등 분배
    /// </summary>
    public void OnDeath_EternalPriest(CharacterInstance deadPriest, List<CharacterInstance> allies, int tier)
    {
        var souls = allies.Where(c => c.isAlive && c.buffs.Any(b => b.type == BuffType.Soul))
                         .Take(tier) // n명
                         .ToList();
        
        if (souls.Count > 0)
        {
            int attackPerSoul = deadPriest.currentAttack / souls.Count;
            int healthPerSoul = deadPriest.currentHealth / souls.Count;
            int speedPerSoul = deadPriest.currentSpeed / souls.Count;
            
            foreach (var soul in souls)
            {
                soul.currentAttack += attackPerSoul;
                soul.currentHealth += healthPerSoul;
                soul.currentSpeed += speedPerSoul;
                
                Debug.Log($"  → <color=magenta>{soul.name}이(가) 스탯 분배 받음!</color> ATK+{attackPerSoul}, HP+{healthPerSoul}, SPD+{speedPerSoul}");
            }
        }
    }

    /// <summary>
    /// 영혼의 전도자: 영혼 등장 시, 모든 영혼 공격력 n% 상승
    /// </summary>
    public void OnSoulSpawn_SoulPreacher(List<CharacterInstance> allies, int tier)
    {
        var souls = allies.Where(c => c.isAlive && c.buffs.Any(b => b.type == BuffType.Soul)).ToList();
        
        if (souls.Count > 0)
        {
            float bonusPercent = tier * 0.01f; // n%
            
            foreach (var soul in souls)
            {
                int prevAttack = soul.currentAttack;
                soul.currentAttack = Mathf.RoundToInt(prevAttack * (1 + bonusPercent));
                Debug.Log($"  → <color=magenta>{soul.name} 공격력 증가!</color> {prevAttack} → {soul.currentAttack}");
            }
        }
    }
    
    // ============================================
    // 🎯 유틸리티
    // ============================================
    
    // 캐릭터 티어 (진화 단계) 계산
    private int GetTier(CharacterInstance character)
    {
        // TODO: 진화 타입에 따라 티어 반환
        // 기본: 1성, 진화: 2성, 최종진화: 3성
        return 1;
    }
    
    // 번개 3중첩 기절 체크
    private void CheckLightningStun(CharacterInstance target)
    {
        var lightningBuff = target.buffs.Find(b => b.type == BuffType.Lightning);
        
        if (lightningBuff != null && lightningBuff.stack >= 3)
        {
            // 기절 부여
            var stunBuff = new BuffData(BuffType.Stun, 1, 1);
            target.buffs.Add(stunBuff);
            target.ApplyBuff(stunBuff);
            
            // 번개 제거
            target.buffs.Remove(lightningBuff);
            
            Debug.Log($"  ⚡ <color=yellow>{target.name}이(가) 번개 3중첩으로 기절!</color>");
        }
    }
    
    // 🎯 동기화 업데이트 (매 프레임 or 매 스탯 변경 시)
    public void UpdateSyncedStats()
    {
        // 공격력 동기화
        foreach (var kvp in syncedAttackTargets)
        {
            if (kvp.Key.isAlive && kvp.Value.isAlive)
            {
                kvp.Key.currentAttack = kvp.Value.currentAttack;
            }
        }
        
        // 체력 동기화
        foreach (var kvp in syncedHealthTargets)
        {
            if (kvp.Key.isAlive && kvp.Value.isAlive)
            {
                kvp.Key.currentHealth = kvp.Value.currentHealth;
            }
        }
        
        // 속도 동기화
        foreach (var kvp in syncedSpeedTargets)
        {
            if (kvp.Key.isAlive && kvp.Value.isAlive)
            {
                kvp.Key.currentSpeed = kvp.Value.currentSpeed;
            }
        }
    }
    
    // 영혼 사망 이벤트
    public void TriggerSoulDeathEvent(CharacterInstance deadSoul, List<CharacterInstance> team)
    {
        Debug.Log($"<color=magenta>영혼 사망: {deadSoul.name}</color>");
        
        // 혼령 인도자 스탯 흡수
        var inheritor = team.FirstOrDefault(c => c.isAlive && c.name.Contains("혼령 인도자"));
        
        if (inheritor != null)
        {
            inheritor.currentAttack += deadSoul.currentAttack;
            inheritor.currentHealth += deadSoul.currentHealth;
            inheritor.currentSpeed += deadSoul.currentSpeed;
            
            Debug.Log($"  → 혼령 인도자가 스탯 흡수! ATK+{deadSoul.currentAttack}, HP+{deadSoul.currentHealth}, SPD+{deadSoul.currentSpeed}");
        }
    }
}