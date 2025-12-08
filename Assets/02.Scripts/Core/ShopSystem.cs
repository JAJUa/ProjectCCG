using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ShopSystem : MonoBehaviour
{
    public ShopVisualManager shopVisualManager; //임시 TODO: 나중에 Init으로 싹 다 모으기
    
    private BackendGameManager gameManager;
    private ShopData currentShop;

    // 상점 설정
    private int shopSlotCount = 4; // 수정: 5 → 4
    private int refreshCost = 1;

    // 캐릭터 풀
    private List<CharacterDataSO> followerPool;
    private List<CharacterDataSO> spiritPool;

    void Start()
    {
        gameManager = BackendGameManager.Instance;
        InitializeCharacterPools();

        if (gameManager != null)
        {
            gameManager.OnShopPhaseStart += OnShopPhaseStart;
        }
    }

    void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.OnShopPhaseStart -= OnShopPhaseStart;
        }
    }

    // ============================================
    // 캐릭터 풀 초기화
    // ============================================

    private void InitializeCharacterPools()
    {
        // Resources/Characters/ 폴더에서 모든 CharacterDataSO 로드
        CharacterDataSO[] allCharacters = Resources.LoadAll<CharacterDataSO>("Characters");

        followerPool = new List<CharacterDataSO>();
        spiritPool = new List<CharacterDataSO>();

        foreach (var characterData in allCharacters)
        {
            if (characterData.characterType == CharacterType.Spirit)
            {
                spiritPool.Add(characterData);
            }
            else
            {
                followerPool.Add(characterData);
            }
        }

        Debug.Log($"캐릭터 풀 초기화 완료: 신도자 {followerPool.Count}개, 신령 {spiritPool.Count}개");
    }

    // ============================================
    // 상점 단계 시작
    // ============================================

    private void OnShopPhaseStart()
    {
        RefreshShop();
    }

    // ============================================
    // 상점 새로고침 (중복 방지 추가)
    // ============================================

    public bool RefreshShop()
    {
        // 골드 소모
        if (gameManager.currentPlayerDeck.gold < refreshCost && currentShop != null)
        {
            Debug.Log("골드가 부족합니다!");
            return false;
        }

        if (currentShop != null)
        {
            gameManager.SpendGold(refreshCost);
        }

        currentShop = new ShopData();
        currentShop.availableCharacters.Clear();

        // 중복 방지 로직 추가
        List<CharacterDataSO> usedCharacters = new List<CharacterDataSO>();
        
        for (int i = 0; i < shopSlotCount; i++)
        {
            CharacterInstance character = GetRandomFollowerWithoutDuplicates(usedCharacters);
            if (character != null)
            {
                currentShop.availableCharacters.Add(character);
            }
        }

        // 2라운드 이후 신령 추가
        if (gameManager.currentPlayerDeck.round >= 2)
        {
            currentShop.availableSpirit = GetRandomSpirit();
        }

        Debug.Log($"상점 새로고침 완료! {currentShop.availableCharacters.Count}개 카드");

        // 새로고침 이벤트 발동 (교섭가 진화 체크 등)
        CheckRefreshEvolution();
        
        shopVisualManager.RefreshShop();

        return true;
    }

    // 중복 없이 신도자 가져오기
    private CharacterInstance GetRandomFollowerWithoutDuplicates(List<CharacterDataSO> usedCharacters)
    {
        if (followerPool.Count == 0) return null;

        // 아직 사용되지 않은 캐릭터 풀
        List<CharacterDataSO> availablePool = new List<CharacterDataSO>();
        foreach (var data in followerPool)
        {
            if (!usedCharacters.Contains(data))
            {
                availablePool.Add(data);
            }
        }

        // 모든 캐릭터가 사용되었으면 전체 풀에서 선택
        if (availablePool.Count == 0)
        {
            availablePool = new List<CharacterDataSO>(followerPool);
        }

        int randomIndex = gameManager.GetLogicRandom(0, availablePool.Count);
        CharacterDataSO selectedData = availablePool[randomIndex];
        
        // 사용된 캐릭터 추적
        usedCharacters.Add(selectedData);

        return selectedData.CreateInstance();
    }

    private CharacterInstance GetRandomSpirit()
    {
        if (spiritPool.Count == 0) return null;

        int randomIndex = gameManager.GetLogicRandom(0, spiritPool.Count);
        CharacterDataSO selectedData = spiritPool[randomIndex];

        return selectedData.CreateInstance();
    }

    // ============================================
    // 카드 구매 (✅ Dictionary 버전 - CharacterInstance 직접 전달)
    // ============================================

    public bool BuyCharacter(CharacterInstance character, int targetSlot = -1)
    {
        if (character == null)
        {
            Debug.LogError("구매할 캐릭터가 null입니다!");
            return false;
        }

        // availableCharacters에서 해당 캐릭터 찾기
        int characterIndex = currentShop.availableCharacters.IndexOf(character);
        if (characterIndex < 0)
        {
            Debug.LogError($"상점에서 {character.name}을(를) 찾을 수 없습니다!");
            return false;
        }

        // 골드 체크
        if (gameManager.currentPlayerDeck.gold < character.buyCost)
        {
            Debug.Log($"골드 부족! 필요: {character.buyCost}, 보유: {gameManager.currentPlayerDeck.gold}");
            return false;
        }

        // 편성 슬롯 가득 찬 경우 체크
        if (gameManager.currentPlayerDeck.GetFormationCount() >= gameManager.config.maxFormationSlots)
        {
            Debug.Log("편성 슬롯이 가득 찼습니다! 먼저 캐릭터를 제거하세요.");
            return false;
        }

        // 구매 처리
        gameManager.SpendGold(character.buyCost);
        CharacterInstance purchasedCharacter = character.Clone();
        gameManager.currentPlayerDeck.ownedCharacters.Add(purchasedCharacter);

        // ✅ Dictionary 버전: targetSlot 우선 사용
        if (character.type == CharacterType.Spirit)
        {
            // 기존 신령 제거 (덱에 신령은 1개만)
            gameManager.currentPlayerDeck.RemoveCharactersByType(CharacterType.Spirit);
            
            // 맨 앞(슬롯 0)에 배치
            // 기존 슬롯 0에 있던 캐릭터는 뒤로 밀림
            ShiftFormationRight(0);
            gameManager.currentPlayerDeck.currentFormation[0] = purchasedCharacter;
            
            Debug.Log($"✨ 신령 {character.name}을(를) 맨 앞에 배치!");
        }
        else
        {
            // ✅ targetSlot이 지정되었고 유효한 경우
            if (targetSlot >= 0 && targetSlot < gameManager.config.maxFormationSlots)
            {
                // targetSlot이 비어있으면 바로 배치
                if (!gameManager.currentPlayerDeck.currentFormation.ContainsKey(targetSlot))
                {
                    gameManager.currentPlayerDeck.currentFormation[targetSlot] = purchasedCharacter;
                    Debug.Log($"🎴 {character.name}을(를) 슬롯 {targetSlot}에 배치!");
                }
                else
                {
                    // targetSlot이 차있으면 첫 번째 빈 슬롯에 배치
                    int emptySlot = gameManager.currentPlayerDeck.FindEmptySlot();
                    if (emptySlot >= 0)
                    {
                        gameManager.currentPlayerDeck.currentFormation[emptySlot] = purchasedCharacter;
                        Debug.Log($"🎴 {character.name}을(를) 슬롯 {emptySlot}에 배치! (슬롯 {targetSlot}은 이미 차있음)");
                    }
                }
            }
            else
            {
                // targetSlot이 없으면 첫 번째 빈 슬롯에 배치
                int emptySlot = gameManager.currentPlayerDeck.FindEmptySlot();
                if (emptySlot >= 0)
                {
                    gameManager.currentPlayerDeck.currentFormation[emptySlot] = purchasedCharacter;
                    Debug.Log($"🎴 {character.name}을(를) 슬롯 {emptySlot}에 배치!");
                }
            }
        }

        Debug.Log($"💰 {character.name} 구매 완료! (남은 골드: {gameManager.currentPlayerDeck.gold})");

        // ✅ 구매한 캐릭터를 availableCharacters에서 제거 (인덱스 문제 해결!)
        currentShop.availableCharacters.RemoveAt(characterIndex);

        // 진화 조건 체크
        CheckEvolution(purchasedCharacter);

        return true;
    }
    
    /// <summary>
    /// 특정 슬롯부터 오른쪽으로 캐릭터들을 밀기 (신령 삽입용)
    /// </summary>
    private void ShiftFormationRight(int startSlot)
    {
        var formation = gameManager.currentPlayerDeck.currentFormation;
        
        // 뒤에서부터 앞으로 이동 (덮어쓰기 방지)
        for (int i = 5; i > startSlot; i--)
        {
            if (formation.ContainsKey(i - 1))
            {
                formation[i] = formation[i - 1];
            }
        }
        
        // 시작 슬롯은 비움 (나중에 덮어씀)
        if (formation.ContainsKey(startSlot))
        {
            formation.Remove(startSlot);
        }
    }

    public bool BuySpirit()
    {
        if (currentShop.availableSpirit == null)
        {
            Debug.Log("구매 가능한 신령이 없습니다");
            return false;
        }

        CharacterInstance spirit = currentShop.availableSpirit;

        // 골드 체크
        if (gameManager.currentPlayerDeck.gold < spirit.buyCost)
        {
            Debug.Log($"골드 부족! 필요: {spirit.buyCost}, 보유: {gameManager.currentPlayerDeck.gold}");
            return false;
        }

        // 기존 신령 제거 (덱에 신령은 1개만)
        gameManager.currentPlayerDeck.ownedCharacters.RemoveAll(c => c.type == CharacterType.Spirit);
        gameManager.currentPlayerDeck.RemoveCharactersByType(CharacterType.Spirit);

        // 구매 처리
        gameManager.SpendGold(spirit.buyCost);
        CharacterInstance purchasedSpirit = spirit.Clone();
        gameManager.currentPlayerDeck.ownedCharacters.Add(purchasedSpirit);

        // 맨 앞에 배치
        ShiftFormationRight(0);
        gameManager.currentPlayerDeck.currentFormation[0] = purchasedSpirit;

        Debug.Log($"{spirit.name} 구매 완료!");

        // 구매 후 제거
        currentShop.availableSpirit = null;

        return true;
    }

    // ============================================
    // 카드 판매
    // ============================================

    public bool SellCharacter(CharacterInstance character)
    {
        if (!gameManager.currentPlayerDeck.ownedCharacters.Contains(character))
        {
            Debug.Log("보유하지 않은 캐릭터입니다");
            return false;
        }

        // ⚠️ 수정: 판매 가격 = 구매 가격 (기존: 50%)
        int sellPrice = character.buyCost;

        // 판매 시 스킬 트리거
        OnSellPassiveHandler.HandleOnSellPassive(character);

        // 특수 스킬 발동 체크 (기존 로직)
        CheckSellSkill(character, ref sellPrice);

        gameManager.AddGold(sellPrice);
        gameManager.currentPlayerDeck.ownedCharacters.Remove(character);
        gameManager.currentPlayerDeck.RemoveCharacter(character);

        Debug.Log($"{character.name} 판매 완료! {sellPrice} 골드 획득");

        return true;
    }

    // ============================================
    // 진화 체크
    // ============================================

    private void CheckEvolution(CharacterInstance character)
    {
        // 검사 진화 (스탯 기반)
        if (character.evolutionType == EvolutionType.Swordsman)
        {
            if (character.currentAttack >= character.attackThreshold)
            {
                EvolveCharacter(character, EvolutionType.BerserkerSwordsman);
            }
            else if (character.currentHealth >= character.healthThreshold)
            {
                EvolveCharacter(character, EvolutionType.GuardianSwordsman);
            }
            else if (character.currentSpeed >= character.speedThreshold)
            {
                EvolveCharacter(character, EvolutionType.WindSwordsman);
            }
        }

        // 마법사 진화 (속성 기반)
        if (character.evolutionType == EvolutionType.Mage)
        {
            int iceCount = CountElementInFormation(ElementType.Ice);
            int fireCount = CountElementInFormation(ElementType.Fire);
            int lightningCount = CountElementInFormation(ElementType.Lightning);

            if (iceCount >= 3)
            {
                EvolveCharacter(character, EvolutionType.IceMage);
            }
            else if (fireCount >= 3)
            {
                EvolveCharacter(character, EvolutionType.FireMage);
            }
            else if (lightningCount >= 3)
            {
                EvolveCharacter(character, EvolutionType.LightningMage);
            }
        }

        // 연구자 진화
        if (character.evolutionType == EvolutionType.Researcher)
        {
            // 영혼 속성 발견시
            if (HasElementInOwned(ElementType.Soul))
            {
                EvolveCharacter(character, EvolutionType.Spiritist);
            }
            // 6명 편성 완료시
            else if (gameManager.currentPlayerDeck.GetFormationCount() >= 6) // ✅ Dictionary 버전
            {
                EvolveCharacter(character, EvolutionType.Alchemist);
            }
        }
    }

    private void CheckRefreshEvolution()
    {
        // 교섭가 진화 (새로고침 1번시)
        foreach (var character in gameManager.currentPlayerDeck.ownedCharacters)
        {
            if (character.evolutionType == EvolutionType.Negotiator)
            {
                EvolveCharacter(character, EvolutionType.Clockmaker);
                break;
            }
        }
    }

    private void EvolveCharacter(CharacterInstance character, EvolutionType newType)
    {
        character.evolutionType = newType;

        // 진화에 따른 스탯 증가
        character.currentAttack += 5;
        character.currentHealth += 5;
        character.currentSpeed += 2;

        Debug.Log($"{character.name}이(가) {newType}(으)로 진화했습니다!");

        // 진화에 따른 특수 효과 적용
        ApplyEvolutionEffects(character, newType);
    }

    private void ApplyEvolutionEffects(CharacterInstance character, EvolutionType type)
    {
        switch (type)
        {
            case EvolutionType.IceMage:
                if (!character.elements.Contains(ElementType.Ice))
                    character.elements.Add(ElementType.Ice);
                character.skillDescription = "아군 행동시 앞 적에게 빙결 부여";
                break;

            case EvolutionType.FireMage:
                if (!character.elements.Contains(ElementType.Fire))
                    character.elements.Add(ElementType.Fire);
                character.skillDescription = "아군 행동시 앞 적에게 화상 부여";
                break;

            case EvolutionType.LightningMage:
                if (!character.elements.Contains(ElementType.Lightning))
                    character.elements.Add(ElementType.Lightning);
                character.skillDescription = "아군 행동시 앞 적에게 번개 부여";
                break;

            case EvolutionType.BerserkerSwordsman:
                character.skillDescription = "공격시 앞 2명 적에게 추가 공격";
                break;

            case EvolutionType.GuardianSwordsman:
                character.currentAttack += Mathf.RoundToInt(character.currentHealth * 0.1f);
                character.skillDescription = "체력 비례 공격력 증가";
                break;

            case EvolutionType.WindSwordsman:
                character.currentSpeed *= 2;
                character.skillDescription = "속도 2배";
                break;

            case EvolutionType.Alchemist:
                character.skillDescription = "상점에서 캐릭터 합치기 가능";
                break;

            case EvolutionType.Spiritist:
                character.skillDescription = "아군 사망시 영혼 소환";
                break;

            case EvolutionType.Clockmaker:
                character.skillDescription = "모든 캐릭터 속도 공유";
                break;

            case EvolutionType.Gambler:
                character.skillDescription = "확률 이벤트시 추가 공격";
                break;
        }
    }

    // ============================================
    // 특수 스킬 처리
    // ============================================

    private void CheckSellSkill(CharacterInstance character, ref int sellPrice)
    {
        // 몰락한 귀족, 주인 잃은 병사 등의 판매시 골드 획득 스킬
        if (character.name.Contains("귀족") || character.name.Contains("병사"))
        {
            sellPrice += 2; // 추가 골드
        }

        // 근육질 노예 - 판매시 신령 스탯 영구 증가
        if (character.name.Contains("근육질 노예"))
        {
            var spirit = gameManager.currentPlayerDeck.ownedCharacters.Find(
                c => c.type == CharacterType.Spirit
            );
        
            if (spirit != null)
            {
                if (character.name.Contains("공격"))
                {
                    spirit.currentAttack += 2;
                    Debug.Log($"<color=yellow>{spirit.name}의 공격력이 영구 증가! (+2)</color>");
                }
                else if (character.name.Contains("체력"))
                {
                    spirit.currentHealth += 2;
                    Debug.Log($"<color=yellow>{spirit.name}의 체력이 영구 증가! (+2)</color>");
                }
                else if (character.name.Contains("속도"))
                {
                    spirit.currentSpeed += 2;
                    Debug.Log($"<color=yellow>{spirit.name}의 속도가 영구 증가! (+2)</color>");
                }
            }
        }
    }

    // ============================================
    // 카드 합치기 (연금술사)
    // ============================================

    public bool MergeCharacters(CharacterInstance char1, CharacterInstance char2)
    {
        // 연금술사가 있는지 체크
        bool hasAlchemist = gameManager.currentPlayerDeck.ownedCharacters.Any(
            c => c.evolutionType == EvolutionType.Alchemist
        );

        if (!hasAlchemist)
        {
            Debug.Log("연금술사가 필요합니다!");
            return false;
        }

        // 같은 타입의 신도자만 합치기 가능
        if (char1.evolutionType != char2.evolutionType || char1.type != CharacterType.Follower)
        {
            Debug.Log("같은 타입의 신도자만 합칠 수 있습니다!");
            return false;
        }

        // 합치기 (스탯 합산)
        char1.currentAttack += char2.baseAttack / 2;
        char1.currentHealth += char2.baseHealth / 2;
        char1.currentSpeed += char2.baseSpeed / 2;

        // 속성 합치기
        foreach (var element in char2.elements)
        {
            if (!char1.elements.Contains(element))
                char1.elements.Add(element);
        }

        // 두 번째 캐릭터 제거
        gameManager.currentPlayerDeck.ownedCharacters.Remove(char2);
        gameManager.currentPlayerDeck.RemoveCharacter(char2);

        Debug.Log($"{char1.name}과(와) {char2.name}을(를) 합쳤습니다!");

        return true;
    }

    // ============================================
    // 유틸리티
    // ============================================

    private int CountElementInFormation(ElementType element)
    {
        int count = 0;
        
        // ✅ Dictionary 순회
        foreach (var kvp in gameManager.currentPlayerDeck.currentFormation)
        {
            if (kvp.Value.elements.Contains(element))
                count++;
        }
        
        return count;
    }

    private bool HasElementInOwned(ElementType element)
    {
        return gameManager.currentPlayerDeck.ownedCharacters.Any(c => c.elements.Contains(element));
    }

    public ShopData GetCurrentShop()
    {
        return currentShop;
    }
}

/// <summary>
/// OnSell 패시브 처리 예시
/// ShopManager 또는 캐릭터 판매 처리 부분에 추가
/// </summary>
public class OnSellPassiveHandler
{
    /// <summary>
    /// ✅ 올바른 OnSell 패시브 처리 방법
    /// </summary>
    public static void HandleOnSellPassive(CharacterInstance character)
    {
        if (character == null || character.passiveSkills == null)
            return;
        
        // OnSell 패시브 직접 처리
        foreach (var passive in character.passiveSkills)
        {
            if (passive.triggerType == PassiveTriggerType.OnSell)
            {
                Debug.Log($"<color=yellow>[OnSell 패시브]</color> {character.name}: {passive.passiveName}");
                
                // 패시브 효과 적용
                foreach (var effect in passive.effects)
                {
                    ApplyOnSellEffect(effect, character);
                }
            }
        }
    }
    
    /// <summary>
    /// OnSell 효과 적용
    /// </summary>
    private static void ApplyOnSellEffect(SkillEffect effect, CharacterInstance character)
    {
        switch (effect.effectType)
        {
            case SkillEffectType.ChangeStat:
                ApplyStatChange(effect, character);
                break;
                
            case SkillEffectType.Buff:
                ApplyBuff(effect, character);
                break;
                
            // 필요한 다른 효과 타입 추가
        }
    }
    
    /// <summary>
    /// 스탯 변경 (예: 굶주린 노예 - 판매 시 공격력 증가)
    /// </summary>
    private static void ApplyStatChange(SkillEffect effect, CharacterInstance character)
    {
        int value = effect.baseValue + (effect.scalingValue * GetTier(character));
        value = Mathf.RoundToInt(value * effect.multiplier);
        
        switch (effect.statType)
        {
            case StatType.Attack:
                character.currentAttack += value;
                Debug.Log($"  → {character.name} 공격력 증가: +{value} (현재: {character.currentAttack})");
                break;
                
            case StatType.Health:
                character.currentHealth += value;
                Debug.Log($"  → {character.name} 체력 증가: +{value} (현재: {character.currentHealth})");
                break;
                
            case StatType.Speed:
                character.currentSpeed += value;
                Debug.Log($"  → {character.name} 속도 증가: +{value} (현재: {character.currentSpeed})");
                break;
        }
    }
    
    /// <summary>
    /// 버프 적용
    /// </summary>
    private static void ApplyBuff(SkillEffect effect, CharacterInstance character)
    {
        int stack = effect.buffStack + (effect.scalingValue * GetTier(character));
        
        var buff = new BuffData(effect.buffType, effect.buffDuration, stack);
        character.buffs.Add(buff);
        character.ApplyBuff(buff);
        
        Debug.Log($"  → {character.name}에게 {effect.buffType} 버프 부여! (스택: {stack})");
    }
    
    /// <summary>
    /// 캐릭터 티어 계산
    /// </summary>
    private static int GetTier(CharacterInstance character)
    {
        // 진화 단계에 따라 티어 반환
        switch (character.evolutionType)
        {
            case EvolutionType.None:
            case EvolutionType.Swordsman:
            case EvolutionType.Mage:
            case EvolutionType.Researcher:
            case EvolutionType.Negotiator:
                return 1; // 1성
                
            case EvolutionType.BerserkerSwordsman:
            case EvolutionType.GuardianSwordsman:
            case EvolutionType.WindSwordsman:
            case EvolutionType.IceMage:
            case EvolutionType.FireMage:
            case EvolutionType.LightningMage:
            case EvolutionType.Alchemist:
            case EvolutionType.Spiritist:
            case EvolutionType.Clockmaker:
            case EvolutionType.Gambler:
                return 2; // 2성
                
            default:
                return 1;
        }
    }
}