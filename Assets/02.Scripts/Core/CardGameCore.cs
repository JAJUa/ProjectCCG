using System;
using System.Collections.Generic;

// ============================================
// 플레이어 덱 데이터
// ============================================

[Serializable]
public class PlayerDeckData
{
    public string playerId;
    public List<CharacterInstance> ownedCharacters = new List<CharacterInstance>();
    public List<CharacterInstance> currentFormation = new List<CharacterInstance>(); // 최대 6개
    public int gold;
    public int health;
    public int round;

    public PlayerDeckData()
    {
        gold = 10;
        health = 100;
        round = 1;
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