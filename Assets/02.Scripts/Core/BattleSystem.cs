using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BattleSystem : MonoBehaviour
{
    // 전투 중인 캐릭터들
    private List<CharacterInstance> playerTeam;
    private List<CharacterInstance> enemyTeam;

    // 전투 로그
    private BattleResult battleResult;

    // 전투 설정
    [SerializeField] private float actionDelay = 1.5f;

    // 전투 상태
    private bool isBattleActive = false;

    // UI 참조
    private GameUIManager uiManager;
    
    // 배틀 비주얼 매니저 참조
    private BattleVisualManager visualManager;

    // 전투 UI 업데이트를 위한 이벤트
    public System.Action<List<CharacterInstance>, List<CharacterInstance>> OnBattleUIUpdate;

    // 재행동 시스템
    private Queue<(CharacterInstance, bool)> actionQueue = new Queue<(CharacterInstance, bool)>();
    private bool hasImmediateAction = false;
    
    // ✅ 사망 처리 추적 (중복 방지)
    private HashSet<CharacterInstance> processedDeaths = new HashSet<CharacterInstance>();
    
    // 난수 시드 생성 인스턴스
    private System.Random _battleRng;

    // ============================================
    // CTB 행동 게이지 시스템
    // ============================================
    // 각 캐릭터의 행동 게이지 (key: CharacterInstance, value: 현재 게이지)
    private Dictionary<CharacterInstance, float> actionGauges = new Dictionary<CharacterInstance, float>();
    
    // 캐릭터가 아군인지 적군인지 저장
    private Dictionary<CharacterInstance, bool> characterIsPlayer = new Dictionary<CharacterInstance, bool>();
    
    // 행동 게이지 최대값 (100 도달 시 행동)
    private const float MAX_ACTION_GAUGE = 100f;

    void Start()
    {
        uiManager = GetComponent<GameUIManager>();
        visualManager = GetComponent<BattleVisualManager>();
    }
    
    void Update()
    {
        // 🎯 스탯 동기화 업데이트 (매 프레임)
        if (isBattleActive && SkillExecutor.Instance != null)
        {
            SkillExecutor.Instance.UpdateSyncedStats();
        }
    }

    // ============================================
    // 전투 시작
    // ============================================

    public void StartBattle(List<CharacterInstance> playerFormation, List<CharacterInstance> enemyFormation, int seed)
    {
        if (isBattleActive)
        {
            Debug.LogWarning("이미 전투가 진행 중입니다");
            return;
        }
        
        // 시드 초기화
        _battleRng = new System.Random(seed);
        Debug.Log($"<color=green>전투 시스템 난수 초기화 완료 (Seed: {seed})</color>");
        
        // 배틀 시작 전 자동 정렬 (빈칸 제거)
        playerTeam = CompactFormation(playerFormation);
        enemyTeam = CompactFormation(enemyFormation);

        // 팀 복사 (원본 데이터 보호)
        playerTeam = new List<CharacterInstance>();
        foreach (var character in playerFormation)
        {
            playerTeam.Add(character.Clone());
        }

        enemyTeam = new List<CharacterInstance>();
        foreach (var character in enemyFormation)
        {
            enemyTeam.Add(character.Clone());
        }

        battleResult = new BattleResult();
        isBattleActive = true;

        // 🎯 전투 시작 로그 (상세)
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Debug.Log("<color=yellow><b>전투 시작!</b></color>");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");

        Debug.Log("\n<color=cyan>【 아군 편성 】</color>");
        for (int i = 0; i < playerTeam.Count; i++)
        {
            var c = playerTeam[i];
            Debug.Log($"  {i + 1}. <color=cyan><b>{c.name}</b></color> " +
                     $"[{c.type}] [{c.evolutionType}] " +
                     $"| ATK:{c.currentAttack} HP:{c.currentHealth} SPD:{c.currentSpeed} " +
                     $"| 스킬: {c.skillDescription}");
            if (c.elements.Count > 0)
                Debug.Log($"     속성: {string.Join(", ", c.elements)}");
        }

        Debug.Log("\n<color=red>【 적군 편성 】</color>");
        for (int i = 0; i < enemyTeam.Count; i++)
        {
            var c = enemyTeam[i];
            Debug.Log($"  {i + 1}. <color=red><b>{c.name}</b></color> " +
                     $"[{c.type}] [{c.evolutionType}] " +
                     $"| ATK:{c.currentAttack} HP:{c.currentHealth} SPD:{c.currentSpeed} " +
                     $"| 스킬: {c.skillDescription}");
            if (c.elements.Count > 0)
                Debug.Log($"     속성: {string.Join(", ", c.elements)}");
        }
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n");

        // 🎯 게임 시작 스킬 트리거
        TriggerGameStartSkills();
        
        // 🎯 CTB 시스템 초기화
        InitializeActionGauges();
        
        // ⚠️ 추가: 비주얼 매니저 초기화
        visualManager?.InitializeBattle(playerTeam, enemyTeam);

        StartCoroutine(BattleLoop());
    }
    
    // 배틀 시작 시 편성 빈칸 제거
    private List<CharacterInstance> CompactFormation(List<CharacterInstance> formation)
    {
        List<CharacterInstance> compacted = new List<CharacterInstance>();
    
        foreach (var character in formation)
        {
            if (character != null)
            {
                compacted.Add(character);
            }
        }
    
        Debug.Log($"[BattleSystem] 편성 압축: {formation.Count}명 → {compacted.Count}명");
    
        return compacted;
    }
    
    // ============================================
    // CTB 행동 게이지 초기화
    // ============================================
    
    private void InitializeActionGauges()
    {
        actionGauges.Clear();
        characterIsPlayer.Clear();
        processedDeaths.Clear(); // ✅ 사망 처리 추적 초기화
        
        // 아군 게이지 초기화
        foreach (var character in playerTeam)
        {
            if (character.currentHealth > 0)
            {
                actionGauges[character] = 0f;
                characterIsPlayer[character] = true;
            }
        }
        
        // 적군 게이지 초기화
        foreach (var character in enemyTeam)
        {
            if (character.currentHealth > 0)
            {
                actionGauges[character] = 0f;
                characterIsPlayer[character] = false;
            }
        }
        
        Debug.Log($"<color=cyan>CTB 시스템 초기화: 총 {actionGauges.Count}명 참전</color>");
    }
    
    // ============================================
    // 행동 게이지 증가 (속도에 비례)
    // ============================================
    
    private void IncreaseAllGauges()
    {
        // ⭐ ToList()로 복사해서 순회하면 원본 Dictionary 수정 가능
        var gaugesCopy = actionGauges.ToList();
        
        foreach (var kvp in gaugesCopy)
        {
            var character = kvp.Key;
            
            // 사망한 캐릭터는 제거
            if (character.currentHealth <= 0 || !character.isAlive)
            {
                actionGauges.Remove(character);
                characterIsPlayer.Remove(character);
                continue;
            }
            
            // 기절 상태면 게이지 증가 안 함
            if (HasBuff(character, BuffType.Stun))
            {
                continue;
            }
            
            // 속도에 비례하여 게이지 증가
            actionGauges[character] += character.currentSpeed;
        }
    }
    
    // ============================================
    // 행동 가능한 캐릭터 찾기 (게이지 100 이상)
    // ============================================
    
    private List<(CharacterInstance character, bool isPlayer)> GetReadyCharacters()
    {
        List<(CharacterInstance, bool)> ready = new List<(CharacterInstance, bool)>();
        
        // 게이지가 MAX 이상인 캐릭터 찾기
        foreach (var kvp in actionGauges)
        {
            if (kvp.Value >= MAX_ACTION_GAUGE)
            {
                ready.Add((kvp.Key, characterIsPlayer[kvp.Key]));
            }
        }
        
        return ready;
    }
    
    // ============================================
    // 행동 후 게이지 감소
    // ============================================
    
    private void ConsumeActionGauge(CharacterInstance character)
    {
        if (actionGauges.ContainsKey(character))
        {
            actionGauges[character] -= MAX_ACTION_GAUGE;
            
            // 음수 방지
            if (actionGauges[character] < 0)
            {
                actionGauges[character] = 0;
            }
        }
    }
    
    // ============================================
    // 🎯 게이지 조작 메서드 (재행동 시스템용)
    // ============================================
    
    /// <summary>
    /// 특정 캐릭터의 행동 게이지를 설정 (재행동 시스템용)
    /// </summary>
    public void SetActionGauge(CharacterInstance character, float value)
    {
        if (actionGauges.ContainsKey(character))
        {
            actionGauges[character] = value;
            Debug.Log($"<color=cyan>[게이지 설정]</color> {character.name}: {value}");
        }
        else
        {
            Debug.LogWarning($"[게이지 설정 실패] {character.name}이(가) actionGauges에 없습니다!");
        }
    }
    
    /// <summary>
    /// 특정 캐릭터의 현재 게이지 값 가져오기
    /// </summary>
    public float GetActionGauge(CharacterInstance character)
    {
        if (actionGauges.ContainsKey(character))
        {
            return actionGauges[character];
        }
        return 0f;
    }
    
    /// <summary>
    /// 모든 캐릭터의 게이지 정보 출력 (디버그용)
    /// </summary>
    public void LogAllGauges()
    {
        Debug.Log("<color=yellow>━━━ 현재 게이지 상태 ━━━</color>");
        
        foreach (var kvp in actionGauges.OrderByDescending(g => g.Value))
        {
            string color = characterIsPlayer[kvp.Key] ? "<color=cyan>" : "<color=red>";
            Debug.Log($"  {color}{kvp.Key.name}</color>: {kvp.Value:F1} (SPD:{kvp.Key.currentSpeed})");
        }
    }
    
    // ============================================
    // 랜덤 메서드 (배틀 라운드용)
    // ============================================
    
    /// <summary>
    /// 0.0 ~ 1.0 사이 랜덤 float 반환 (확률 체크용)
    /// </summary>
    public float GetRandomFloat()
    {
        return (float)_battleRng.NextDouble();
    }
    
    /// <summary>
    /// min ~ max-1 사이 랜덤 int 반환
    /// </summary>
    public int GetRandomInt(int min, int max)
    {
        return _battleRng.Next(min, max);
    }

    // ============================================
    // 전투 루프 (동시 발동 시스템)
    // ============================================
    
    private IEnumerator BattleLoop()
    {
        int tickCount = 0;
        
        while (isBattleActive)
        {
            // 1. 모든 캐릭터 게이지 증가
            IncreaseAllGauges();
            tickCount++;
            
            // 2. 행동 가능한 캐릭터 찾기
            var readyCharacters = GetReadyCharacters();
            
            if (readyCharacters.Count > 0)
            {
                // 🎯 동시 발동 처리
                Debug.Log("\n╔═══════════════════════════════════╗");
                Debug.Log($"║  <color=yellow>틱 {tickCount} - {readyCharacters.Count}명 동시 행동</color>");
                Debug.Log("╚═══════════════════════════════════╝\n");
                
                // 동시 발동 순서 로그 (게이지 높은 순)
                if (readyCharacters.Count > 1)
                {
                    Debug.Log("<color=magenta>【 동시 발동 순서 】</color>");
                    var sorted = readyCharacters.OrderByDescending(r => actionGauges[r.character]).ToList();
                    for (int i = 0; i < sorted.Count; i++)
                    {
                        var (character, isPlayer) = sorted[i];
                        string color = isPlayer ? "<color=cyan>아군</color>" : "<color=red>적군</color>";
                        Debug.Log($"  [{i+1}] {color} {character.name} (SPD:{character.currentSpeed}, 게이지:{actionGauges[character]})");
                    }
                }
                
                // 4단계 동시 발동 시스템 실행
                yield return StartCoroutine(ExecuteSimultaneousActions(readyCharacters));
                
                Debug.Log("\n<color=yellow>━━━ 동시 발동 종료 ━━━</color>\n");
                
                // 3. 사용한 캐릭터 게이지 소모
                foreach (var (character, _) in readyCharacters)
                {
                    ConsumeActionGauge(character);
                }
                
                // 4. 전투 종료 체크
                if (CheckBattleEnd())
                {
                    EndBattle();
                    yield break;
                }
                
                yield return new WaitForSeconds(actionDelay);
            }
            
            yield return null;
        }
    }
    
    // ============================================
    // 4단계 동시 발동 시스템
    // ============================================
    
    private IEnumerator ExecuteSimultaneousActions(List<(CharacterInstance character, bool isPlayer)> actors)
    {
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // Phase 1: 행동 결정 (Decision Phase)
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        
        List<BattleAction> pendingActions = new List<BattleAction>();
        
        Debug.Log("<color=cyan>━━━ Phase 1: 행동 결정 ━━━</color>");
        
        foreach (var (actor, isPlayer) in actors)
        {
            // 턴 시작 시 버프 처리
            ProcessBuffs(actor);
            
            // 기절 상태면 행동 불가
            if (HasBuff(actor, BuffType.Stun))
            {
                Debug.Log($"  {actor.name}는 기절 상태로 행동 불가!");
                continue;
            }
            
            // 행동 로그
            Debug.Log("─────────────────────────────");
            LogCharacterTurn(actor, isPlayer);
            
            // 🎯 스킬 트리거 (OnAttack)
            if (SkillExecutor.Instance != null)
            {
                SkillExecutor.Instance.TryTriggerSkills(
                    actor,
                    SkillTriggerType.OnAttack,
                    isPlayer ? playerTeam : enemyTeam,
                    isPlayer ? enemyTeam : playerTeam
                );
            }
            
            // 행동 결정
            var action = DecideAction(actor, isPlayer);
            if (action != null)
            {
                pendingActions.Add(action);
            }
        }
        
        if (pendingActions.Count == 0)
        {
            yield break;
        }
        
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // Phase 2: 데미지/효과 계산 (Calculation Phase)
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        
        Debug.Log("\n<color=yellow>━━━ Phase 2: 데미지 계산 ━━━</color>");
        
        foreach (var action in pendingActions)
        {
            CalculateActionEffects(action);
            
            // 로그
            string actorColor = action.isPlayerAction ? "<color=cyan>아군</color>" : "<color=red>적군</color>";
            string targetColor = action.isPlayerAction ? "<color=red>적군</color>" : "<color=cyan>아군</color>";
            
            Debug.Log($"  {actorColor} <b>{action.actor.name}</b> → {targetColor} <b>{action.primaryTarget.name}</b>");
            Debug.Log($"    예상 데미지: <color=red>{action.calculatedDamage}</color>");
        }
        
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // Phase 3: 동시 적용 (Application Phase)
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        
        Debug.Log("\n<color=red>━━━ Phase 3: 데미지 동시 적용 ━━━</color>");
        
        // 🎯 우선순위 정렬 (스킬/패시브 효과만)
        var sortedActions = SortActionsByPriority(pendingActions);
        
        // 음수 우선순위 (힐/버프) 먼저 실행
        foreach (var action in sortedActions.Where(a => a.priority < 0))
        {
            ApplyActionEffects(action);
        }
        
        // 일반 공격 & 양수 우선순위 동시 적용
        var damageActions = sortedActions.Where(a => a.priority >= 0).ToList();
        ApplyDamageWithOverkill(damageActions);
        
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // Phase 4: 결과 처리 (Resolution Phase)
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        
        Debug.Log("\n<color=green>━━━ Phase 4: 결과 처리 ━━━</color>");
        
        // 사망 처리
        ProcessDeaths();
        
        // ✅ 시각 업데이트
        visualManager?.UpdateAllCharacters(playerTeam, enemyTeam);
        
        yield return new WaitForSeconds(0.5f);
    }
    
    // ============================================
    // 행동 결정
    // ============================================
    
    private BattleAction DecideAction(CharacterInstance actor, bool isPlayerAction)
    {
        List<CharacterInstance> enemyList = isPlayerAction ? enemyTeam : playerTeam;
        List<CharacterInstance> aliveEnemies = enemyList.Where(c => c.isAlive && c.currentHealth > 0).ToList();
        
        if (aliveEnemies.Count == 0)
        {
            return null;
        }
        
        // 타겟 선택
        CharacterInstance target = aliveEnemies[_battleRng.Next(aliveEnemies.Count)];
        
        var action = new BattleAction
        {
            actor = actor,
            isPlayerAction = isPlayerAction,
            actionType = BattleActionType.Attack,
            primaryTarget = target,
            targets = new List<CharacterInstance> { target },
            priority = 0, // 기본 공격은 우선순위 0
            calculatedDamage = 0
        };
        
        return action;
    }
    
    // ============================================
    // 데미지/효과 계산
    // ============================================
    
    private void CalculateActionEffects(BattleAction action)
    {
        // 기본 공격력
        int damage = action.actor.currentAttack;
        
        // 광기 버프 (공격력 +50%)
        if (HasBuff(action.actor, BuffType.Madness))
        {
            damage = Mathf.RoundToInt(damage * 1.5f);
        }
        
        action.calculatedDamage = damage;
    }
    
    // ============================================
    // 🎯 우선순위 정렬
    // ============================================
    
    private List<BattleAction> SortActionsByPriority(List<BattleAction> actions)
    {
        return actions.OrderByDescending(a => a.priority)
                     .ThenBy(a => _battleRng.Next()) // 🎯 같은 우선순위면 랜덤 (임시로 확률 처리함)
                     .ToList();
    }
    
    // ============================================
    // 🎯 오버킬 시스템 (합산 후 처리)
    // ============================================
    
    private void ApplyDamageWithOverkill(List<BattleAction> damageActions)
    {
        // 타겟별로 데미지 그룹화
        var damageByTarget = new Dictionary<CharacterInstance, int>();
        
        foreach (var action in damageActions)
        {
            var target = action.primaryTarget;
            
            if (!damageByTarget.ContainsKey(target))
            {
                damageByTarget[target] = 0;
            }
            
            damageByTarget[target] += action.calculatedDamage;
        }
        
        // 각 타겟에 대해 오버킬 처리
        foreach (var kvp in damageByTarget)
        {
            var target = kvp.Key;
            int totalDamage = kvp.Value;
            
            bool isPlayerTarget = playerTeam.Contains(target);
            List<CharacterInstance> targetTeam = isPlayerTarget ? playerTeam : enemyTeam;
            
            ApplyOverkillDamage(target, totalDamage, targetTeam);
        }
    }
    
    // 🎯 오버킬 데미지 재귀 적용 + 영혼 즉사 처리
    private void ApplyOverkillDamage(CharacterInstance target, int damage, List<CharacterInstance> team)
    {
        // 🎯 영혼은 공격받으면 무조건 즉사
        bool isSoul = target.buffs.Any(b => b.type == BuffType.Soul);
        if (isSoul)
        {
            target.currentHealth = 0;
            Debug.Log($"  <color=magenta>💀 {target.name} (영혼) 공격받아 즉사!</color>");
            
            // ✅ 애니메이션은 ExecuteSimultaneousActions에서 처리됨
            return; // 오버킬 없이 즉시 종료
        }
        
        // 일반 데미지 처리
        int prevHP = target.currentHealth;
        target.currentHealth -= damage;
        
        string targetColor = playerTeam.Contains(target) ? "<color=cyan>" : "<color=red>";
        
        Debug.Log($"  {targetColor}{target.name}</color> 피격: {damage} 데미지 (HP: {prevHP} → {target.currentHealth})");
        
        // 오버킬 체크
        if (target.currentHealth < 0)
        {
            int overkillDamage = -target.currentHealth; // 남은 데미지
            target.currentHealth = 0;
            
            if (overkillDamage > 0)
            {
                Debug.Log($"    <color=yellow>오버킬!</color> 남은 데미지: {overkillDamage}");
                
                // 다음 살아있는 적 찾기 (생존자 기준)
                var aliveTargets = team.Where(c => c.isAlive && c.currentHealth > 0 && c != target).ToList();
                
                if (aliveTargets.Count > 0)
                {
                    var nextTarget = aliveTargets[0]; // 첫 번째 생존자
                    Debug.Log($"    → {nextTarget.name}에게 전달!");
                    
                    // 🎯 재귀 호출 (연쇄 오버킬)
                    ApplyOverkillDamage(nextTarget, overkillDamage, team);
                }
            }
        }
        
        // ✅ 애니메이션은 ExecuteSimultaneousActions에서 처리됨
    }
    
    // ============================================
    // 효과 적용 (버프/힐 등)
    // ============================================
    
    private void ApplyActionEffects(BattleAction action)
    {
        // 힐이나 버프 등 다른 효과 처리
        // TODO: 스킬 시스템 연동 시 구현
    }
    
    // ============================================
    // 사망 처리
    // ============================================
    
    private void ProcessDeaths()
    {
        // ✅ 아군 사망 체크 (isAlive는 currentHealth로 자동 계산됨)
        foreach (var character in playerTeam.Where(c => c.currentHealth <= 0).ToList())
        {
            // currentHealth가 0 이하면 isAlive는 자동으로 false
            if (!processedDeaths.Contains(character))
            {
                processedDeaths.Add(character);
                Debug.Log($"<color=red>{character.name}이(가) 쓰러졌습니다!</color>");
                OnCharacterDeath(character, true);
            }
        }
        
        // ✅ 적군 사망 체크
        foreach (var character in enemyTeam.Where(c => c.currentHealth <= 0).ToList())
        {
            if (!processedDeaths.Contains(character))
            {
                processedDeaths.Add(character);
                Debug.Log($"<color=red>{character.name}이(가) 쓰러졌습니다!</color>");
                OnCharacterDeath(character, false);
            }
        }
    }

    // ============================================
    // 게임 시작 스킬 트리거
    // ============================================
    
    private void TriggerGameStartSkills()
    {
        Debug.Log("<color=cyan>━━━ 게임 시작 스킬 발동 ━━━</color>");
        
        if (SkillExecutor.Instance != null)
        {
            // 아군 게임 시작 스킬
            foreach (var character in playerTeam.Where(c => c.isAlive))
            {
                SkillExecutor.Instance.TryTriggerSkills(
                    character,
                    SkillTriggerType.OnGameStart,
                    playerTeam,
                    enemyTeam
                );
            }
            
            // 적군 게임 시작 스킬
            foreach (var character in enemyTeam.Where(c => c.isAlive))
            {
                SkillExecutor.Instance.TryTriggerSkills(
                    character,
                    SkillTriggerType.OnGameStart,
                    enemyTeam,
                    playerTeam
                );
            }
        }
    }

    // ============================================
    // 캐릭터 턴 로그
    // ============================================
    
    private void LogCharacterTurn(CharacterInstance character, bool isPlayer)
    {
        string color = isPlayer ? "<color=cyan> [아군] </color>" : "<color=red> [적군] </color>";
        Debug.Log($"{color} <b>{character.name}</b>의 차례!");
        Debug.Log($"  현재 스탯 → ATK:<color=yellow>{character.currentAttack}</color> " +
                 $"HP:<color=green>{character.currentHealth}</color> " +
                 $"SPD:<color=cyan>{character.currentSpeed}</color>");
        
        if (character.buffs.Count > 0)
        {
            Debug.Log($"  버프: {string.Join(", ", character.buffs.Select(b => b.type))}");
        }
        
        if (!string.IsNullOrEmpty(character.skillDescription))
        {
            Debug.Log($"  스킬: <color=orange>{character.skillDescription}</color>");
        }
    }

    // ============================================
    // 버프/디버프 관리
    // ============================================

    private void ProcessBuffs(CharacterInstance character)
    {
        if (character.buffs.Count == 0) return;

        Debug.Log($"  버프/디버프 처리:");
        List<BuffData> buffsToRemove = new List<BuffData>();

        foreach (var buff in character.buffs)
        {
            switch (buff.type)
            {
                case BuffType.Freeze:
                    Debug.Log($"    <color=cyan>빙결</color>: 속도 감소 적용 중");
                    break;

                case BuffType.Burn:
                    int burnDamage = 2;
                    int prevHP = character.currentHealth;
                    character.currentHealth -= burnDamage;
                    character.currentHealth = Mathf.Max(0, character.currentHealth);
                    Debug.Log($"    <color=red>화상</color>: {burnDamage} 데미지 (HP: {prevHP} → {character.currentHealth})");
                    AddBattleLog($"{character.name}이(가) 화상으로 {burnDamage} 데미지!");
                    break;

                case BuffType.Madness:
                    Debug.Log($"    <color=red>광기</color>: 공격력 +50%");
                    break;
                    
                case BuffType.Lightning:
                    Debug.Log($"    <color=yellow>⚡ 번개</color>: 중첩 {buff.stack}");
                    break;
                    
                case BuffType.Soul:
                    Debug.Log($"    <color=magenta>💀 영혼</color>: 공격받으면 즉사");
                    break;
            }

            // 지속시간 감소
            if (buff.duration > 0)
            {
                buff.duration--;
                if (buff.duration <= 0)
                {
                    buffsToRemove.Add(buff);
                    Debug.Log($"    {buff.type} 효과 종료");
                    character.RemoveBuff(buff);
                }
            }
        }

        foreach (var buff in buffsToRemove)
        {
            character.buffs.Remove(buff);
        }
    }

    private void AddBuff(CharacterInstance character, BuffType type, int duration, int stack = 1)
    {
        var existingBuff = character.buffs.Find(b => b.type == type);

        if (existingBuff != null)
        {
            existingBuff.stack += stack;
            if (duration > 0)
                existingBuff.duration = Mathf.Max(existingBuff.duration, duration);
        }
        else
        {
            var newBuff = new BuffData(type, duration, stack);
            character.buffs.Add(newBuff);
            character.ApplyBuff(newBuff);
        }
    }

    private bool HasBuff(CharacterInstance character, BuffType type)
    {
        return character.buffs.Any(b => b.type == type);
    }

    private int GetBuffStack(CharacterInstance character, BuffType type)
    {
        var buff = character.buffs.Find(b => b.type == type);
        return buff != null ? buff.stack : 0;
    }

    private void RemoveBuff(CharacterInstance character, BuffType type)
    {
        var buffsToRemove = character.buffs.FindAll(b => b.type == type);
        foreach (var buff in buffsToRemove)
        {
            character.RemoveBuff(buff);
        }
        character.buffs.RemoveAll(b => b.type == type);
    }

    // ============================================
    // 캐릭터 사망 처리
    // ============================================

    private void OnCharacterDeath(CharacterInstance deadCharacter, bool isPlayerUnit)
    {
        List<CharacterInstance> team = isPlayerUnit ? playerTeam : enemyTeam;
        
        // 사망 애니메이션 및 위치 조정
        visualManager?.OnCharacterDeath(deadCharacter, playerTeam, enemyTeam); 

        // 🎯 영혼이 죽었는지 체크
        bool isSoul = deadCharacter.buffs.Any(b => b.type == BuffType.Soul);
        
        if (isSoul && SkillExecutor.Instance != null)
        {
            // 혼령 인도자 효과 (스탯 상속)
            var inheritor = team.FirstOrDefault(c => 
                c.isAlive && c.name.Contains("혼령 인도자")
            );
            
            if (inheritor != null)
            {
                inheritor.currentAttack += deadCharacter.currentAttack;
                inheritor.currentHealth += deadCharacter.currentHealth;
                inheritor.currentSpeed += deadCharacter.currentSpeed;
                
                Debug.Log($"<color=magenta>혼령 인도자가 {deadCharacter.name}의 스탯 흡수!</color>");
                Debug.Log($"  ATK +{deadCharacter.currentAttack}, HP +{deadCharacter.currentHealth}, SPD +{deadCharacter.currentSpeed}");
            }
            
            // 영혼 사망 이벤트 트리거
            SkillExecutor.Instance.TriggerSoulDeathEvent(deadCharacter, team);
        }

        // 사망 스킬 트리거
        if (SkillExecutor.Instance != null)
        {
            SkillExecutor.Instance.TryTriggerSkills(
                deadCharacter,
                SkillTriggerType.OnDeath,
                team,
                isPlayerUnit ? enemyTeam : playerTeam
            );
        }

        // 아군/적군 사망에 대한 스킬 트리거
        SkillTriggerType deathTrigger = isPlayerUnit ? SkillTriggerType.OnAllyDeath : SkillTriggerType.OnEnemyDeath;
        
        foreach (var character in team.Where(c => c.isAlive))
        {
            if (SkillExecutor.Instance != null)
            {
                SkillExecutor.Instance.TryTriggerSkills(
                    character,
                    deathTrigger,
                    team,
                    isPlayerUnit ? enemyTeam : playerTeam
                );
            }
        }
        
        // 게이지에서 제거
        if (actionGauges.ContainsKey(deadCharacter))
        {
            actionGauges.Remove(deadCharacter);
            characterIsPlayer.Remove(deadCharacter);
        }
    }

    // ============================================
    // 전투 종료 체크
    // ============================================

    private bool CheckBattleEnd()
    {
        bool playerAlive = playerTeam.Any(c => c.currentHealth > 0);
        bool enemyAlive = enemyTeam.Any(c => c.currentHealth > 0);

        if (!playerAlive || !enemyAlive)
        {
            isBattleActive = false;
            return true;
        }

        return false;
    }

    private void EndBattle()
    {
        bool playerAlive = playerTeam.Any(c => c.currentHealth > 0);
        bool enemyAlive = enemyTeam.Any(c => c.currentHealth > 0);

        // 🎯 무승부 체크
        if (!playerAlive && !enemyAlive)
        {
            battleResult.isWin = false;
            battleResult.damageDealt = 0;
            battleResult.goldEarned = 2;
            
            Debug.Log("\n╔═══════════════════════════════════╗");
            Debug.Log("║   <color=gray>전투 무승부!</color>           ║");
            Debug.Log("╚═══════════════════════════════════╝");
        }
        else
        {
            battleResult.isWin = playerAlive && !enemyAlive;
            battleResult.damageDealt = battleResult.isWin ? 10 : 0;
            battleResult.goldEarned = battleResult.isWin ? 5 : 3;

            Debug.Log("\n╔═══════════════════════════════════╗");
            if (battleResult.isWin)
            {
                Debug.Log("║   <color=yellow>전투 승리!</color>           ║");
            }
            else
            {
                Debug.Log("║   <color=red>전투 패배...</color>              ║");
            }
            Debug.Log("╚═══════════════════════════════════╝");
        }
        
        Debug.Log($"데미지: {battleResult.damageDealt}");
        Debug.Log($"획득 골드: {battleResult.goldEarned}");

        BackendGameManager.Instance.OnBattleComplete(battleResult);
    }
    
    // 결과 반환용 Getter
    public BattleResult GetLastResult()
    {
        return battleResult;
    }

    // ============================================
    // 유틸리티
    // ============================================

    private void AddBattleLog(string message)
    {
        battleResult.battleLog.Add(message);

        if (uiManager != null)
        {
            uiManager.AddBattleLog(message);
        }
    }
}

// ============================================
// 🎯 전투 액션 데이터 구조
// ============================================

public class BattleAction
{
    public CharacterInstance actor;
    public bool isPlayerAction;
    public BattleActionType actionType;
    public CharacterInstance primaryTarget;
    public List<CharacterInstance> targets;
    public int priority;
    public int calculatedDamage;
    public List<BuffData> calculatedBuffs;
}

public enum BattleActionType
{
    Attack,
    Skill,
    Heal,
    Buff
}