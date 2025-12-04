using System.Collections.Generic;
using UnityEngine;
using Systems.Managers;

/// <summary>
/// 배틀 비주얼 관리 (Pooling 사용)
/// </summary>
public class BattleVisualManager : MonoBehaviour
{
    public BattlePositionManager positionManager;
    
    [Header("Pool Tags")]
    public string playerCharacterSpriteTag = "PlayerCharacterSprite";
    public string playerCharacterUITag = "PlayerCharacterUI";
    public string enemyCharacterSpriteTag = "EnemyCharacterSprite";
    public string enemyCharacterUITag = "EnemyCharacterUI";
    
    //[Header("Containers (PoolingManager에서 관리)")]
    //public Transform playerContainer;
    //public Transform enemyContainer;
    //public Transform uiContainer;
    
    // 캐릭터 추적
    private Dictionary<CharacterInstance, BattleCharacterSprite> characterSprites = new Dictionary<CharacterInstance, BattleCharacterSprite>();
    private Dictionary<CharacterInstance, BattleCharacterUI> characterUIs = new Dictionary<CharacterInstance, BattleCharacterUI>();

    // ============================================
    // 배틀 초기화
    // ============================================

    public void InitializeBattle(List<CharacterInstance> playerTeam, List<CharacterInstance> enemyTeam)
    {
        // 기존 스프라이트/UI 정리
        ClearAll();
        
        // 아군 생성
        foreach (var character in playerTeam)
        {
            CreateCharacterVisuals(character, true);
        }
        
        // 적군 생성
        foreach (var character in enemyTeam)
        {
            CreateCharacterVisuals(character, false);
        }
        
        // 위치 매니저 초기화
        if (positionManager != null)
        {
            positionManager.Initialize(playerTeam, enemyTeam, characterSprites);
        }
        
        Debug.Log($"[BattleVisual] 배틀 초기화 완료 - 아군:{playerTeam.Count}, 적군:{enemyTeam.Count}");
    }
    
    private void CreateCharacterVisuals(CharacterInstance character, bool isPlayerSide)
    {
        string spriteTag = isPlayerSide ? playerCharacterSpriteTag : enemyCharacterSpriteTag;
        string uiTag = isPlayerSide ? playerCharacterUITag : enemyCharacterUITag;
        
        // 스프라이트 풀에서 가져오기
        GameObject spriteObj = PoolingManager.Instance.SpawnFromPool(spriteTag, Vector3.zero, Quaternion.identity);
        if (spriteObj == null)
        {
            Debug.LogError($"[BattleVisual] 풀에서 스프라이트를 가져올 수 없습니다: {spriteTag}");
            return;
        }
        
        BattleCharacterSprite sprite = spriteObj.GetComponent<BattleCharacterSprite>();
        if (sprite != null)
        {
            sprite.Initialize(character, isPlayerSide, 0, spriteTag);
            characterSprites[character] = sprite;
        }
        
        // UI 풀에서 가져오기
        GameObject uiObj = PoolingManager.Instance.SpawnFromPool(uiTag, Vector3.zero, Quaternion.identity);
        if (uiObj != null)
        {
            BattleCharacterUI ui = uiObj.GetComponent<BattleCharacterUI>();
            
            if (ui != null)
            {
                ui.Initialize(character, sprite, uiTag);
                characterUIs[character] = ui;
            }
        }
    }

    // ============================================
    // 업데이트
    // ============================================
    
    public void UpdateAllCharacters(List<CharacterInstance> playerTeam, List<CharacterInstance> enemyTeam)
    {
        // 모든 캐릭터 UI 업데이트
        foreach (var character in playerTeam)
        {
            if (characterUIs.ContainsKey(character))
            {
                characterUIs[character].UpdateUI();
            }
        }
        
        foreach (var character in enemyTeam)
        {
            if (characterUIs.ContainsKey(character))
            {
                characterUIs[character].UpdateUI();
            }
        }
    }

    // ============================================
    // 애니메이션
    // ============================================
    
    public void PlayAttackAnimation(CharacterInstance attacker, CharacterInstance target)
    {
        // 공격자 애니메이션
        if (characterSprites.ContainsKey(attacker))
        {
            characterSprites[attacker].PlayAttackAnimation();
        }
        
        // 피격자 애니메이션
        if (characterSprites.ContainsKey(target))
        {
            characterSprites[target].PlayHitAnimation();
        }
    }

    public void OnCharacterDeath(CharacterInstance character, List<CharacterInstance> playerTeam, List<CharacterInstance> enemyTeam)
    {
        if (!characterSprites.ContainsKey(character)) return;
        
        BattleCharacterSprite sprite = characterSprites[character];
        
        sprite.PlayDeathAnimation(() =>
        {
            // 풀에 반환
            characterSprites.Remove(character);
            sprite.ReturnToPool();
            
            // UI도 반환
            if (characterUIs.ContainsKey(character))
            {
                BattleCharacterUI ui = characterUIs[character];
                characterUIs.Remove(character);
                ui.ReturnToPool();
            }
            
            // 위치 재정렬
            if (positionManager != null)
            {
                positionManager.Initialize(playerTeam, enemyTeam, characterSprites);
            }
        });
    }

    // ============================================
    // 정리
    // ============================================
    
    private void ClearAll()
    {
        foreach (var kvp in characterSprites)
        {
            if (kvp.Value != null)
            {
                kvp.Value.ReturnToPool();
            }
        }
        characterSprites.Clear();
        
        foreach (var kvp in characterUIs)
        {
            if (kvp.Value != null)
            {
                kvp.Value.ReturnToPool();
            }
        }
        characterUIs.Clear();
    }

    // ============================================
    // Public API
    // ============================================
    
    public BattleCharacterSprite GetCharacterSprite(CharacterInstance character)
    {
        return characterSprites.ContainsKey(character) ? characterSprites[character] : null;
    }
}