using System;
using System.Collections.Generic;

// ============================================
// 플레이어 덱 데이터
// ============================================

[Serializable]
public class PlayerDeckData
{
    public string playerId;
    public List<CharacterInstance> ownedCharacters = new List<CharacterInstance>(); // 이거 지울까, 생각중
    public Dictionary<int, CharacterInstance> currentFormation = new Dictionary<int, CharacterInstance>(); // 인덱스: 0~5
    
    public int gold;
    public int health;
    public int round;

    public PlayerDeckData()
    {
        gold = 10;
        health = 100;
        round = 1;
        currentFormation = new Dictionary<int, CharacterInstance>();
    }
    
    // ============================================
    // 유틸리티 메서드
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
            return true;
        }
        return false;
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