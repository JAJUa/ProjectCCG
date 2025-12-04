using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

/// <summary>
/// 배틀 위치 관리 시스템
/// 30칸 그리드를 관리하고, 캐릭터 사망 시 앞으로 당기는 애니메이션 처리
/// </summary>
public class BattlePositionManager : MonoBehaviour
{
    [Header("Grid Settings")]
    public int gridSize = 30; // 총 칸 수
    public float cellSpacing = 1f; // 칸 간격 (10 유닛 → 1 유닛으로 조정, 필요시 10으로 변경)
    
    [Header("Team Anchors")]
    public Vector3 playerAnchor = new Vector3(10f, 0f, 0f); // 아군 시작 위치 (오른쪽)
    public Vector3 enemyAnchor = new Vector3(-10f, 0f, 0f); // 적군 시작 위치 (왼쪽)
    
    [Header("Animation Settings")]
    public float moveAnimationDuration = 0.3f;
    
    // 캐릭터 추적
    private Dictionary<CharacterInstance, BattleCharacterSprite> characterSprites = new Dictionary<CharacterInstance, BattleCharacterSprite>();
    private List<CharacterInstance> playerTeam = new List<CharacterInstance>();
    private List<CharacterInstance> enemyTeam = new List<CharacterInstance>();

    // ============================================
    // 초기화
    // ============================================
    
    public void Initialize(List<CharacterInstance> players, List<CharacterInstance> enemies, 
                          Dictionary<CharacterInstance, BattleCharacterSprite> spriteMap)
    {
        playerTeam = new List<CharacterInstance>(players);
        enemyTeam = new List<CharacterInstance>(enemies);
        characterSprites = spriteMap;
        
        // 초기 위치 배치
        PositionTeam(playerTeam, true);
        PositionTeam(enemyTeam, false);
        
        Debug.Log($"[BattlePosition] 초기화 완료 - 아군:{playerTeam.Count}, 적군:{enemyTeam.Count}");
    }
    
    private void PositionTeam(List<CharacterInstance> team, bool isPlayerSide)
    {
        Vector3 anchor = isPlayerSide ? playerAnchor : enemyAnchor;
        int direction = isPlayerSide ? -1 : 1; // 아군: 왼쪽으로, 적군: 오른쪽으로
        
        for (int i = 0; i < team.Count; i++)
        {
            CharacterInstance character = team[i];
            if (!characterSprites.ContainsKey(character)) continue;
            
            BattleCharacterSprite sprite = characterSprites[character];
            
            // 위치 계산
            Vector3 position = anchor + new Vector3(direction * i * cellSpacing, 0, 0);
            sprite.MoveToImmediate(position);
            sprite.SetGridPosition(i);
        }
    }

    // ============================================
    // 캐릭터 사망 처리
    // ============================================
    
    public void OnCharacterDeath(CharacterInstance deadCharacter, bool isPlayerSide)
    {
        List<CharacterInstance> team = isPlayerSide ? playerTeam : enemyTeam;
        
        // 팀에서 제거
        int deadIndex = team.IndexOf(deadCharacter);
        if (deadIndex < 0) return;
        
        team.RemoveAt(deadIndex);
        
        // 죽은 캐릭터 뒤의 모든 캐릭터를 앞으로 이동
        PullForward(team, isPlayerSide, deadIndex);
        
        Debug.Log($"[BattlePosition] {deadCharacter.name} 사망, 뒤 캐릭터들 앞으로 이동");
    }
    
    private void PullForward(List<CharacterInstance> team, bool isPlayerSide, int fromIndex)
    {
        Vector3 anchor = isPlayerSide ? playerAnchor : enemyAnchor;
        int direction = isPlayerSide ? -1 : 1;
        
        // fromIndex부터 끝까지 재배치
        for (int i = fromIndex; i < team.Count; i++)
        {
            CharacterInstance character = team[i];
            if (!characterSprites.ContainsKey(character)) continue;
            
            BattleCharacterSprite sprite = characterSprites[character];
            
            // 새로운 위치 계산
            Vector3 newPosition = anchor + new Vector3(direction * i * cellSpacing, 0, 0);
            
            // DOTween으로 이동 애니메이션
            sprite.MoveTo(newPosition, moveAnimationDuration);
            sprite.SetGridPosition(i);
        }
    }

    // ============================================
    // 위치 업데이트 (실시간)
    // ============================================
    
    public void UpdatePositions()
    {
        // 현재 팀 상태에 맞춰 재정렬
        PositionTeam(playerTeam, true);
        PositionTeam(enemyTeam, false);
    }
    
    public Vector3 GetPositionForCharacter(CharacterInstance character, bool isPlayerSide)
    {
        List<CharacterInstance> team = isPlayerSide ? playerTeam : enemyTeam;
        int index = team.IndexOf(character);
        
        if (index < 0) return Vector3.zero;
        
        Vector3 anchor = isPlayerSide ? playerAnchor : enemyAnchor;
        int direction = isPlayerSide ? -1 : 1;
        
        return anchor + new Vector3(direction * index * cellSpacing, 0, 0);
    }

    // ============================================
    // 디버그
    // ============================================
    
    void OnDrawGizmos()
    {
        // 그리드 시각화 (에디터에서만)
        Gizmos.color = Color.green;
        
        // 아군 그리드
        for (int i = 0; i < gridSize / 2; i++)
        {
            Vector3 pos = playerAnchor + new Vector3(-i * cellSpacing, 0, 0);
            Gizmos.DrawWireSphere(pos, 0.2f);
        }
        
        // 적군 그리드
        Gizmos.color = Color.red;
        for (int i = 0; i < gridSize / 2; i++)
        {
            Vector3 pos = enemyAnchor + new Vector3(i * cellSpacing, 0, 0);
            Gizmos.DrawWireSphere(pos, 0.2f);
        }
    }
}
