using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

// ============================================
// 플레이어 덱 데이터 (진화 시스템 통합)
// ============================================

[Serializable]
public class PlayerDeckData
{
    [Header("플레이어 정보")]
    public string playerId;
    
    [Header("캐릭터 관리")]
    public List<CharacterInstance> ownedCharacters = new List<CharacterInstance>(); // 소유 캐릭터 (미사용, 추후 제거 가능)
    public Dictionary<int, CharacterInstance> currentFormation = new Dictionary<int, CharacterInstance>(); // 인덱스: 0~5
    
    [Header("게임 상태")]
    public int gold;
    public int health;
    public int round;
    
    [Header("? 진화 추적 변수")]
    public int totalRefreshCount = 0;       // 총 새로고침 횟수 (전체 게임)
    public int totalSoulCreated = 0;        // 총 생성된 영혼 수 (전체 게임)
    public int currentRoundRefreshCount = 0; // 현재 라운드 새로고침 횟수

    public PlayerDeckData()
    {
        gold = 10;
        health = 100;
        round = 1;
        currentFormation = new Dictionary<int, CharacterInstance>();
        
        // 진화 변수 초기화
        totalRefreshCount = 0;
        totalSoulCreated = 0;
        currentRoundRefreshCount = 0;
    }
    
    // ============================================
    // ? 진화 시스템 메서드
    // ============================================
    
    /// <summary>
    /// 새로고침 카운트 증가
    /// </summary>
    public void IncrementRefreshCount()
    {
        totalRefreshCount++;
        currentRoundRefreshCount++;
        UnityEngine.Debug.Log($"[진화 추적] 새로고침: {totalRefreshCount}회 (이번 라운드: {currentRoundRefreshCount}회)");
    }
    
    /// <summary>
    /// 영혼 생성 카운트 증가
    /// </summary>
    public void IncrementSoulCreated()
    {
        totalSoulCreated++;
        UnityEngine.Debug.Log($"<color=magenta>[진화 추적] 영혼 생성: 총 {totalSoulCreated}명</color>");
    }
    
    /// <summary>
    /// 라운드 종료 시 호출 (현재 라운드 카운터 리셋)
    /// </summary>
    public void OnRoundEnd()
    {
        currentRoundRefreshCount = 0;
        UnityEngine.Debug.Log($"[진화 추적] 라운드 {round} 종료 - 새로고침 카운터 리셋");
    }
    
    /// <summary>
    /// 진화 조건 체크용 - 특정 속성 캐릭터 수 계산
    /// </summary>
    public int CountCharactersByElement(ElementType element)
    {
        int count = 0;
        foreach (var kvp in currentFormation)
        {
            if (kvp.Value.elements.Contains(element))
            {
                count++;
            }
        }
        return count;
    }
    
    /// <summary>
    /// 진화 조건 체크용 - 특정 타입 캐릭터 수 계산
    /// </summary>
    public int CountCharactersByType(CharacterType type)
    {
        int count = 0;
        foreach (var kvp in currentFormation)
        {
            if (kvp.Value.type == type)
            {
                count++;
            }
        }
        return count;
    }
    
    // ============================================
    // 편성 관리 유틸리티 메서드
    // ============================================
    
    /// <summary>
    /// 편성에서 특정 슬롯에 캐릭터가 있는지 확인
    /// </summary>
    public bool HasCharacterAt(int slotIndex)
    {
        return currentFormation.ContainsKey(slotIndex);
    }
    
    /// <summary>
    /// 편성의 총 캐릭터 수
    /// </summary>
    public int GetFormationCount()
    {
        return currentFormation.Count;
    }
    
    /// <summary>
    /// 편성에서 빈 슬롯 찾기 (0~5 중 첫 번째 빈 슬롯)
    /// </summary>
    public int FindEmptySlot()
    {
        for (int i = 0; i < 6; i++)
        {
            if (!currentFormation.ContainsKey(i))
            {
                return i;
            }
        }
        return -1; // 모두 찼음
    }
    
    /// <summary>
    /// 편성을 List로 변환 (배틀용 - 빈칸 제거)
    /// </summary>
    public List<CharacterInstance> GetFormationAsList()
    {
        List<CharacterInstance> list = new List<CharacterInstance>();
        
        // 인덱스 순서대로 정렬하여 추가
        for (int i = 0; i < 6; i++)
        {
            if (currentFormation.ContainsKey(i))
            {
                list.Add(currentFormation[i]);
            }
        }
        
        return list;
    }
    
    /// <summary>
    /// 특정 타입의 캐릭터 모두 제거 (신령 교체용)
    /// </summary>
    public void RemoveCharactersByType(CharacterType type)
    {
        List<int> toRemove = new List<int>();
        
        foreach (var kvp in currentFormation)
        {
            if (kvp.Value.type == type)
            {
                toRemove.Add(kvp.Key);
            }
        }
        
        foreach (int key in toRemove)
        {
            currentFormation.Remove(key);
        }
        
        UnityEngine.Debug.Log($"[편성 관리] {type} 타입 캐릭터 {toRemove.Count}명 제거");
    }
    
    /// <summary>
    /// 특정 캐릭터가 편성의 어느 슬롯에 있는지 찾기
    /// </summary>
    public int FindCharacterSlot(CharacterInstance character)
    {
        foreach (var kvp in currentFormation)
        {
            if (kvp.Value == character)
            {
                return kvp.Key;
            }
        }
        return -1; // 없음
    }
    
    /// <summary>
    /// 특정 캐릭터를 편성에서 제거
    /// </summary>
    public bool RemoveCharacter(CharacterInstance character)
    {
        int slot = FindCharacterSlot(character);
        if (slot >= 0)
        {
            currentFormation.Remove(slot);
            UnityEngine.Debug.Log($"[편성 관리] {character.name} 제거 (슬롯 {slot})");
            return true;
        }
        return false;
    }
    
    /// <summary>
    /// 편성에 캐릭터 추가 (빈 슬롯에 자동 배치)
    /// </summary>
    public bool AddCharacterToFormation(CharacterInstance character)
    {
        int emptySlot = FindEmptySlot();
        if (emptySlot >= 0)
        {
            currentFormation[emptySlot] = character;
            UnityEngine.Debug.Log($"[편성 관리] {character.name} 추가 (슬롯 {emptySlot})");
            return true;
        }
        
        UnityEngine.Debug.LogWarning("[편성 관리] 편성이 가득 참!");
        return false;
    }
    
    /// <summary>
    /// 특정 슬롯에 캐릭터 배치
    /// </summary>
    public bool SetCharacterAtSlot(int slotIndex, CharacterInstance character)
    {
        if (slotIndex < 0 || slotIndex >= 6)
        {
            UnityEngine.Debug.LogError($"[편성 관리] 잘못된 슬롯 인덱스: {slotIndex}");
            return false;
        }
        
        currentFormation[slotIndex] = character;
        UnityEngine.Debug.Log($"[편성 관리] {character.name} 배치 (슬롯 {slotIndex})");
        return true;
    }
    
    /// <summary>
    /// 특정 슬롯 비우기
    /// </summary>
    public void ClearSlot(int slotIndex)
    {
        if (currentFormation.ContainsKey(slotIndex))
        {
            var character = currentFormation[slotIndex];
            currentFormation.Remove(slotIndex);
            UnityEngine.Debug.Log($"[편성 관리] 슬롯 {slotIndex} 비움 ({character.name} 제거)");
        }
    }
    
    /// <summary>
    /// 편성 전체 비우기
    /// </summary>
    public void ClearFormation()
    {
        int count = currentFormation.Count;
        currentFormation.Clear();
        UnityEngine.Debug.Log($"[편성 관리] 편성 전체 비움 ({count}명 제거)");
    }
    
    /// <summary>
    /// 두 슬롯의 캐릭터 위치 교환
    /// </summary>
    public bool SwapSlots(int slotA, int slotB)
    {
        if (slotA < 0 || slotA >= 6 || slotB < 0 || slotB >= 6)
        {
            UnityEngine.Debug.LogError("[편성 관리] 잘못된 슬롯 인덱스");
            return false;
        }
        
        bool hasA = currentFormation.ContainsKey(slotA);
        bool hasB = currentFormation.ContainsKey(slotB);
        
        if (!hasA && !hasB)
        {
            // 둘 다 비어있음
            return false;
        }
        
        CharacterInstance tempA = hasA ? currentFormation[slotA] : null;
        CharacterInstance tempB = hasB ? currentFormation[slotB] : null;
        
        // 스왑
        if (tempA != null)
        {
            currentFormation[slotB] = tempA;
        }
        else
        {
            currentFormation.Remove(slotB);
        }
        
        if (tempB != null)
        {
            currentFormation[slotA] = tempB;
        }
        else
        {
            currentFormation.Remove(slotA);
        }
        
        UnityEngine.Debug.Log($"[편성 관리] 슬롯 {slotA} ↔ {slotB} 교환");
        return true;
    }
    
    // ============================================
    // 디버그 & 정보 출력
    // ============================================
    
    /// <summary>
    /// 현재 편성 출력 (디버그용)
    /// </summary>
    public void LogFormation()
    {
        UnityEngine.Debug.Log("<color=cyan>━━━ 현재 편성 ━━━</color>");
        UnityEngine.Debug.Log($"골드: {gold} | 체력: {health} | 라운드: {round}");
        UnityEngine.Debug.Log($"진화 추적: 새로고침 {totalRefreshCount}회, 영혼 {totalSoulCreated}명");
        
        for (int i = 0; i < 6; i++)
        {
            if (currentFormation.ContainsKey(i))
            {
                var c = currentFormation[i];
                UnityEngine.Debug.Log($"  [{i}] <color=yellow>{c.name}</color> " +
                                     $"[{c.evolutionType}] ATK:{c.currentAttack} HP:{c.currentHealth} SPD:{c.currentSpeed}");
            }
            else
            {
                UnityEngine.Debug.Log($"  [{i}] <color=gray>빈 슬롯</color>");
            }
        }
        UnityEngine.Debug.Log("<color=cyan>━━━━━━━━━━━━━━━</color>");
    }
    
    /// <summary>
    /// 진화 추적 정보 출력
    /// </summary>
    public void LogEvolutionTracking()
    {
        UnityEngine.Debug.Log("<color=magenta>━━━ 진화 추적 정보 ━━━</color>");
        UnityEngine.Debug.Log($"총 새로고침 횟수: {totalRefreshCount}");
        UnityEngine.Debug.Log($"현재 라운드 새로고침: {currentRoundRefreshCount}");
        UnityEngine.Debug.Log($"총 영혼 생성: {totalSoulCreated}");
        UnityEngine.Debug.Log($"현재 골드: {gold}");
        UnityEngine.Debug.Log($"편성 캐릭터 수: {GetFormationCount()}/6");
        
        // 속성별 캐릭터 수
        var elements = new[] { ElementType.Ice, ElementType.Fire, ElementType.Lightning, ElementType.Soul };
        foreach (var element in elements)
        {
            int count = CountCharactersByElement(element);
            if (count > 0)
            {
                UnityEngine.Debug.Log($"  {element} 속성: {count}명");
            }
        }
        
        UnityEngine.Debug.Log("<color=magenta>━━━━━━━━━━━━━━━━━━</color>");
    }
}

// ============================================
// 매칭 데이터
// ============================================

[Serializable]
public class MatchData
{
    public string matchId;
    public string player1Id;
    public string player2Id;
    public PlayerDeckData player1Deck;
    public PlayerDeckData player2Deck;
    public int currentRound;
    public string currentPhase; // "Shop", "Battle", "Result"
    public string winnerId;
}

// ============================================
// 상점 데이터
// ============================================

[Serializable]
public class ShopData
{
    public List<CharacterInstance> availableCharacters = new List<CharacterInstance>();
    public CharacterInstance availableSpirit; // 2라운드 이후 등장
    public int refreshCost = 1;
}

// ============================================
// 전투 결과
// ============================================

[Serializable]
public class BattleResult
{
    public bool isWin;
    public int damageDealt;
    public int goldEarned;
    public List<string> battleLog = new List<string>();
}

// ============================================
// 게임 설정 데이터
// ============================================

[Serializable]
public class GameConfig
{
    // 상점 설정
    public int shopSlotCount = 5;
    public int spiritUnlockRound = 2;
    public int maxFormationSlots = 6;

    // 골드 설정
    public int winGold = 5;
    public int loseGold = 3;
    public int startGold = 10;

    // 체력 설정
    public int startHealth = 100;
    public int damagePerLoss = 10;

    // 전투 설정
    public float actionDelay = 0.5f;
    public int stunLightningStack = 3; // 번개 3중첩시 기절
}