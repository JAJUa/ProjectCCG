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
                actionGauges[character] = 0;
        }
    }
    
    // ============================================
    // 난수 헬퍼 함수들
    // ============================================

    private int Testingint;
    // int 범위 랜덤 (min 이상, max 미만)
    public int GetRandomInt(int min, int max)
    {
        Testingint++;
        int val = _battleRng.Next(min, max);
        Debug.Log($"[배틀 RNG]: {Testingint}회 - {val}, 확률 범위: [{min}, {max})");
        return val;
    }
    
    // float 확률 체크용 (0.0 ~ 1.0)
    public float GetRandomFloat()
    {
        Testingint++;
        float val = (float)_battleRng.NextDouble();
        Debug.Log($"[배틀 RNG]: {Testingint}회 - {val}");
        return val;
    }

    // 리스트 셔플 (Fisher-Yates) - System.Random 사용 버전
    private void ShuffleList<T>(List<T> list)
    {
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = GetRandomInt(0, n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }

    // ============================================
    // 게임 시작 시 스킬 트리거
    // ============================================

    private void TriggerGameStartSkills()
    {
        Debug.Log("\n<color=cyan>━━━ 게임 시작 스킬 발동 ━━━</color>");
        
        if (SkillExecutor.Instance != null)
        {
            // 아군 게임 시작 스킬
            foreach (var character in playerTeam.Where(c => c.isAlive))
            {
                SkillExecutor.Instance.TryTriggerSkills(
                    character,
                    SkillTriggerType.GameStart,
                    playerTeam,
                    enemyTeam
                );
                
                SkillExecutor.Instance.ApplyPassiveSkills(
                    character,
                    PassiveTriggerType.GameStart,
                    playerTeam,
                    enemyTeam
                );
            }
            
            // 적군 게임 시작 스킬
            foreach (var character in enemyTeam.Where(c => c.isAlive))
            {
                SkillExecutor.Instance.TryTriggerSkills(
                    character,
                    SkillTriggerType.GameStart,
                    enemyTeam,
                    playerTeam
                );
                
                SkillExecutor.Instance.ApplyPassiveSkills(
                    character,
                    PassiveTriggerType.GameStart,
                    enemyTeam,
                    playerTeam
                );
            }
        }
    }

    // ============================================
    // 속도 공유 시스템
    // ============================================

    private void UpdateSpeedShare()
    {
        // 시계상 찾기 (속도 공유 스킬)
        var clockmaker = playerTeam.FirstOrDefault(c => 
            c.evolutionType == EvolutionType.Clockmaker && c.isAlive
        );
        
        if (clockmaker != null)
        {
            // 모든 아군 속도 평균 계산
            var aliveAllies = playerTeam.Where(a => a.isAlive).ToList();
            if (aliveAllies.Count > 0)
            {
                float avgSpeed = (float)aliveAllies.Average(a => a.currentSpeed);
                
                foreach (var ally in aliveAllies)
                {
                    ally.currentSpeed = Mathf.RoundToInt(avgSpeed);
                }
                
                Debug.Log($"<color=cyan>시계상 효과: 모든 아군 속도 공유! (평균: {avgSpeed:F1})</color>");
            }
        }
        
        // 적군도 동일하게 처리
        var enemyClockmaker = enemyTeam.FirstOrDefault(c => 
            c.evolutionType == EvolutionType.Clockmaker && c.isAlive
        );
        
        if (enemyClockmaker != null)
        {
            var aliveEnemies = enemyTeam.Where(e => e.isAlive).ToList();
            if (aliveEnemies.Count > 0)
            {
                float avgSpeed = (float)aliveEnemies.Average(e => e.currentSpeed);
                
                foreach (var enemy in aliveEnemies)
                {
                    enemy.currentSpeed = Mathf.RoundToInt(avgSpeed);
                }
            }
        }
    }

    // ============================================
    // 재행동 시스템
    // ============================================

    public void AddImmediateAction(CharacterInstance character, bool isPlayer)
    {
        Debug.Log($"<color=yellow>⚡ {character.name} 즉시 재행동!</color>");
        hasImmediateAction = true;
        
        // 게이지를 MAX로 설정하여 즉시 행동 가능하게
        if (actionGauges.ContainsKey(character))
        {
            actionGauges[character] = MAX_ACTION_GAUGE;
        }
    }

    // ============================================
    // 행동 순서 섞기
    // ============================================

    public void ShuffleActionOrder(List<(CharacterInstance, bool)> actionOrder)
    {
        ShuffleList(actionOrder);
        Debug.Log("<color=magenta>🌀 시간 균열 발동! 행동 순서 무작위 재배열!</color>");
    }

    // ============================================
    // 시간 균열 트리거 체크
    // ============================================

    private bool CheckTimeRiftTrigger()
    {
        // 시간 균열 캐릭터가 있고 확률 체크
        foreach (var character in playerTeam.Concat(enemyTeam))
        {
            if (character.isAlive && character.name.Contains("시간 균열"))
            {
                if (GetRandomFloat() <= 0.3f) // 30% 확률
                {
                    return true;
                }
            }
        }
        return false;
    }

    // ============================================
    // 전투 루프 (CTB 방식)
    // ============================================

    private IEnumerator BattleLoop()
    {
        int tickCount = 0;
        const int maxTicks = 10000; // 무한 루프 방지

        yield return new WaitForSeconds(actionDelay);

        while (isBattleActive && tickCount < maxTicks)
        {
            tickCount++;

            // 🎯 속도 공유 업데이트
            UpdateSpeedShare();

            // 모든 캐릭터의 행동 게이지 증가
            IncreaseAllGauges();

            // 행동 가능한 캐릭터 찾기
            List<(CharacterInstance character, bool isPlayer)> readyCharacters = GetReadyCharacters();

            // 행동할 캐릭터가 없으면 다음 틱으로
            if (readyCharacters.Count == 0)
            {
                continue;
            }

            // 🎯 동시 발동 처리
            Debug.Log($"\n╔═══════════════════════════════════╗");
            Debug.Log($"║  <color=yellow>틱 {tickCount} - {readyCharacters.Count}명 동시 행동</color>");
            Debug.Log($"╚═══════════════════════════════════╝");

            // 🎯 시간 균열 체크 (행동 순서 섞기)
            if (CheckTimeRiftTrigger())
            {
                ShuffleActionOrder(readyCharacters);
            }

            Debug.Log("\n<color=magenta>【 동시 발동 순서 】</color>");
            for (int i = 0; i < readyCharacters.Count; i++)
            {
                var (character, isPlayer) = readyCharacters[i];
                string team = isPlayer ? "<color=cyan>아군</color>" : "<color=red>적군</color>";
                float gauge = actionGauges.ContainsKey(character) ? actionGauges[character] : 0;
                Debug.Log($"  [{i + 1}] {team} {character.name} (SPD:{character.currentSpeed}, 게이지:{gauge:F1})");
            }

            // 🎯 동시 발동 처리 (모두 행동 후 한꺼번에 결과 적용)
            foreach (var (character, isPlayer) in readyCharacters)
            {
                if (character.currentHealth <= 0) 
                {
                    ConsumeActionGauge(character);
                    continue;
                }

                Debug.Log($"\n─────────────────────────────");
                LogCharacterTurn(character, isPlayer);

                // 버프/디버프 처리
                ProcessBuffs(character);

                // 기절 상태 체크
                if (HasBuff(character, BuffType.Stun))
                {
                    Debug.Log($"<color=gray>{character.name}은(는) 기절 상태로 행동 불가!</color>");
                    AddBattleLog($"{character.name}은(는) 기절 상태입니다!");
                    ConsumeActionGauge(character);
                    yield return new WaitForSeconds(actionDelay * 0.5f);
                    continue;
                }

                // 패시브 스킬 적용 (턴 시작 시)
                if (SkillExecutor.Instance != null)
                {
                    SkillExecutor.Instance.ApplyPassiveSkills(
                        character, 
                        PassiveTriggerType.TurnStart,
                        isPlayer ? playerTeam : enemyTeam,
                        isPlayer ? enemyTeam : playerTeam
                    );
                }

                // 공격 실행
                ExecuteAttack(character, isPlayer);

                // 게이지 소모
                ConsumeActionGauge(character);

                // UI 업데이트
                UpdateBattleUI();

                yield return new WaitForSeconds(actionDelay * 0.5f);

                // 전투 종료 체크
                if (CheckBattleEnd())
                {
                    break;
                }
            }

            Debug.Log($"\n<color=yellow>━━━ 동시 발동 종료 ━━━</color>");

            // 턴 종료 후 상태 출력
            if (tickCount % 10 == 0) // 10틱마다 상태 출력
            {
                LogTeamStatus();
                LogActionGauges();
            }

            // UI 업데이트
            UpdateBattleUI();

            // 전투 종료 체크
            if (CheckBattleEnd())
            {
                break;
            }

            yield return new WaitForSeconds(actionDelay * 0.3f);
        }

        if (tickCount >= maxTicks)
        {
            Debug.LogWarning("최대 틱 수 도달! 전투 강제 종료");
        }

        EndBattle();
    }
    
    // ============================================
    // 행동 게이지 상태 로그
    // ============================================
    
    private void LogActionGauges()
    {
        Debug.Log("\n<color=yellow>━━━ 행동 게이지 상태 ━━━</color>");
        
        // 게이지 순으로 정렬
        var sortedGauges = actionGauges.OrderByDescending(kvp => kvp.Value).ToList();
        
        foreach (var kvp in sortedGauges)
        {
            var character = kvp.Key;
            var gauge = kvp.Value;
            string team = characterIsPlayer[character] ? "<color=cyan>[아군]</color>" : "<color=red>[적군]</color>";
            
            Debug.Log($"  {team} {character.name}: {gauge:F1}/100 (SPD:{character.currentSpeed})");
        }
    }

    // ============================================
    // 캐릭터 턴 로그
    // ============================================

    private void LogCharacterTurn(CharacterInstance character, bool isPlayer)
    {
        string team = isPlayer ? "<color=cyan> [아군] </color>" : "<color=red> [적군] </color>";
        Debug.Log($"{team} <b>{character.name}</b>의 차례!");
        Debug.Log($"  현재 스탯 → ATK:<color=yellow>{character.currentAttack}</color> " +
                 $"HP:<color=green>{character.currentHealth}</color> " +
                 $"SPD:<color=cyan>{character.currentSpeed}</color>");

        if (character.buffs.Count > 0)
        {
            Debug.Log($"  활성 버프/디버프:");
            foreach (var buff in character.buffs)
            {
                string buffColor = GetBuffLogColor(buff.type);
                string durationText = buff.duration > 0 ? $"(남은 턴:{buff.duration})" : "(영구)";
                string stackText = buff.stack > 1 ? $" x{buff.stack}" : "";
                Debug.Log($"    {buffColor}{buff.type}{stackText}</color> {durationText}");
            }
        }

        if (!string.IsNullOrEmpty(character.skillDescription))
        {
            Debug.Log($"  스킬: <color=orange>{character.skillDescription}</color>");
        }
    }

    // ============================================
    // 팀 상태 로그
    // ============================================

    private void LogTeamStatus()
    {
        Debug.Log("\n<color=cyan>━━━ 아군 상태 ━━━</color>");
        foreach (var c in playerTeam)
        {
            if (c.currentHealth > 0)
            {
                Debug.Log($"  {c.name}: HP {c.currentHealth} / ATK {c.currentAttack} / SPD {c.currentSpeed}");
            }
            else
            {
                Debug.Log($"  <color=gray>{c.name}: 전투불능</color>");
            }
        }

        Debug.Log("\n<color=red>━━━ 적군 상태 ━━━</color>");
        foreach (var c in enemyTeam)
        {
            if (c.currentHealth > 0)
            {
                Debug.Log($"  {c.name}: HP {c.currentHealth} / ATK {c.currentAttack} / SPD {c.currentSpeed}");
            }
            else
            {
                Debug.Log($"  <color=gray>{c.name}: 전투불능</color>");
            }
        }
    }

    // ============================================
    // UI 업데이트
    // ============================================

    private void UpdateBattleUI()
    {
        OnBattleUIUpdate?.Invoke(playerTeam, enemyTeam);
        
        // 비주얼 매니저를 통한 UI 업데이트
        visualManager?.UpdateAllCharacters(playerTeam, enemyTeam);
        
        // TODO: UIManager 통한 UI 업데이트
        // uiManager?.UpdateBattleUnits(playerTeam, enemyTeam);
    }

    // ============================================
    // 공격 실행
    // ============================================

    private void ExecuteAttack(CharacterInstance attacker, bool isPlayerUnit)
    {
        List<CharacterInstance> targets = isPlayerUnit ? enemyTeam : playerTeam;
        List<CharacterInstance> allies = isPlayerUnit ? playerTeam : enemyTeam;
        CharacterInstance target = GetFrontTarget(targets);

        if (target == null) return;

        string attackerTeam = isPlayerUnit ? "<color=cyan>아군</color>" : "<color=red>적군</color>";
        string targetTeam = isPlayerUnit ? "<color=red>적군</color>" : "<color=cyan>아군</color>";

        // 공격 전 스킬 트리거
        if (SkillExecutor.Instance != null)
        {
            SkillExecutor.Instance.TryTriggerSkills(
                attacker,
                SkillTriggerType.OnAttack,
                allies,
                targets,
                target
            );
        }
        
        // 공격 애니메이션 / 피격 애니메이션 TODO: 피격을 여기서 관리하기 좀 애메함
        visualManager?.PlayAttackAnimation(attacker, target);

        int damage = CalculateDamage(attacker, target);
        int previousHealth = target.currentHealth;
        target.currentHealth -= damage;
        target.currentHealth = Mathf.Max(0, target.currentHealth);

        Debug.Log($"{attackerTeam} <b>{attacker.name}</b>이(가) {targetTeam} <b>{target.name}</b>을(를) 공격!");
        Debug.Log($"   데미지: <color=red>{damage}</color> " +
                 $"| {target.name} HP: {previousHealth} → <color=red>{target.currentHealth}</color>");

        AddBattleLog($"{attacker.name}이(가) {target.name}에게 {damage} 데미지!");

        // 피격 스킬 트리거
        if (SkillExecutor.Instance != null && target.isAlive)
        {
            SkillExecutor.Instance.TryTriggerSkills(
                target,
                SkillTriggerType.OnHit,
                isPlayerUnit ? enemyTeam : playerTeam,
                isPlayerUnit ? playerTeam : enemyTeam
            );
        }

        // 속성 공격 적용
        ApplyElementalEffects(attacker, target);

        // 대상이 죽었는지 체크
        if (target.currentHealth <= 0)
        {
            Debug.Log($"<color=red>{target.name}이(가) 쓰러졌습니다!</color>");
            AddBattleLog($"{target.name}이(가) 쓰러졌습니다!");
            
            // 처치 스킬 트리거
            if (SkillExecutor.Instance != null)
            {
                SkillExecutor.Instance.TryTriggerSkills(
                    attacker,
                    SkillTriggerType.OnKill,
                    allies,
                    targets
                );
            }
            
            OnCharacterDeath(target, !isPlayerUnit);
        }
    }

    private CharacterInstance GetFrontTarget(List<CharacterInstance> targets)
    {
        foreach (var target in targets)
        {
            if (target.currentHealth > 0)
                return target;
        }
        return null;
    }

    private int CalculateDamage(CharacterInstance attacker, CharacterInstance target)
    {
        int baseDamage = attacker.currentAttack;

        // 광기 버프가 있으면 공격력 증가
        if (HasBuff(attacker, BuffType.Madness))
        {
            int madnessBonus = Mathf.RoundToInt(baseDamage * 0.5f);
            Debug.Log($"   <color=red>광기 효과!</color> 공격력 {baseDamage} → {baseDamage + madnessBonus}");
            baseDamage = Mathf.RoundToInt(baseDamage * 1.5f);
        }

        // 빙결 상태의 적에 대한 추가 데미지
        if (HasBuff(target, BuffType.Freeze))
        {
            int freezeBonus = Mathf.RoundToInt(baseDamage * 0.2f);
            Debug.Log($"   <color=cyan>빙결 추가 데미지!</color> +{freezeBonus}");
            baseDamage = Mathf.RoundToInt(baseDamage * 1.2f);
        }

        return Mathf.Max(1, baseDamage);
    }

    // ============================================
    // 속성 효과 적용
    // ============================================

    private void ApplyElementalEffects(CharacterInstance attacker, CharacterInstance target)
    {
        foreach (ElementType element in attacker.elements)
        {
            switch (element)
            {
                case ElementType.Ice:
                    AddBuff(target, BuffType.Freeze, 2);
                    Debug.Log($"   <color=cyan>빙결 속성 공격!</color> {target.name}의 속도 감소");
                    AddBattleLog($"{target.name}이(가) 빙결 상태가 되었습니다!");
                    break;

                case ElementType.Fire:
                    AddBuff(target, BuffType.Burn, 3);
                    Debug.Log($"   <color=red>화염 속성 공격!</color> {target.name}에게 지속 데미지");
                    AddBattleLog($"{target.name}이(가) 화상 상태가 되었습니다!");
                    break;

                case ElementType.Lightning:
                    AddBuff(target, BuffType.Lightning, -1, 1);
                    int lightningStack = GetBuffStack(target, BuffType.Lightning);
                    Debug.Log($"   <color=yellow>번개 속성 공격!</color> {target.name} 번개 스택: {lightningStack}/3");
                    AddBattleLog($"{target.name}에게 번개 ({lightningStack}/3)!");

                    if (lightningStack >= 3)
                    {
                        AddBuff(target, BuffType.Stun, 1);
                        RemoveBuff(target, BuffType.Lightning);
                        Debug.Log($"   <color=yellow>번개 3중첩!</color> {target.name} 기절!");
                        AddBattleLog($"{target.name}이(가) 기절했습니다!");
                    }
                    break;
            }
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

    private string GetBuffLogColor(BuffType type)
    {
        switch (type)
        {
            case BuffType.Freeze: return "<color=cyan>";
            case BuffType.Burn: return "<color=red>";
            case BuffType.Lightning: return "<color=yellow>";
            case BuffType.Soul: return "<color=magenta>";
            case BuffType.Madness: return "<color=red>";
            case BuffType.Stun: return "<color=gray>";
            default: return "<color=white>";
        }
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