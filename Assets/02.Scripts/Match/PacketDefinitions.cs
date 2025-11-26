using System;
using System.Collections.Generic;

public enum PacketType : byte
{
    GameStart = 0,  // 시드 공유
    Ready = 1,      // 상점 준비 완료
    DeckInfo = 2,   // 전투 진입 전 덱 정보 공유
    BattleResult = 3 // 전투 종료 후 결과 검증
}

[Serializable]
public class MatchPacket
{
    public PacketType type;
    public string jsonData; // 세부 데이터는 JSON 문자열로 직렬화
}

// 0. 게임 시작 데이터 (시드 공유)
[Serializable]
public class GameStartData
{
    public int randomSeed;
    public string p1Name;
    public string p2Name; // AI일 경우 "AI_Player"
}

// 2. 덱 정보 (네트워크 전송용 경량화)
[Serializable]
public class NetworkDeckData
{
    public List<NetworkUnitData> units = new List<NetworkUnitData>();
    public int currentHealth;
}

[Serializable]
public class NetworkUnitData
{
    public string characterID; // SO 파일명 또는 ID
    public int positionIndex;  // 배치 순서
    // 필요 시 현재 체력, 강화 수치 등 추가
}

// 3. 전투 결과 데이터
[Serializable]
public class MatchResultData
{
    public bool isWin;     // 내가 이겼는지?
    public int damageDealt; // 상대에게 준 피해
}