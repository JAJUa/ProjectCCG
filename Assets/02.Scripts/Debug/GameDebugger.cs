using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 게임 테스트 및 디버깅용 유틸리티
/// </summary>
public class GameDebugger : MonoBehaviour
{
    [Header("📋 빠른 설정")]
    [SerializeField] private bool enableDebugMode = true;
    [SerializeField] private bool showDebugUI = true;
    [SerializeField] private KeyCode toggleUIKey = KeyCode.F1;

    [Header("💰 골드 설정")]
    [SerializeField] private int goldToAdd = 100;
    [SerializeField] private int goldToSet = 999;

    [Header("⚔️ 캐릭터 소환")]
    [SerializeField] private string characterNameToSpawn = "";
    [SerializeField] private bool spawnToFormation = true;
    [SerializeField] private int spawnCount = 1;

    [Header("📊 스탯 조정")]
    [SerializeField] private int selectedCharacterIndex = 0;
    [SerializeField] private int attackModifier = 10;
    [SerializeField] private int healthModifier = 10;
    [SerializeField] private int speedModifier = 5;

    [Header("⚡ 전투 설정")]
    [SerializeField] private bool skipToNextRound = false;
    [SerializeField] private bool instantBattle = false;
    [SerializeField] private bool godMode = false;

    [Header("🎯 적 편성 설정")]
    [SerializeField] private List<string> enemyFormationNames = new List<string>();

    private BackendGameManager gameManager;
    private ShopSystem shopSystem;
    private BattleSystem battleSystem;
    private bool showUI = true;
    private Vector2 scrollPosition;

    private List<CharacterDataSO> allCharacters;
    private string[] characterNames;
    private int selectedSpawnIndex = 0;

    void Start()
    {
        gameManager = BackendGameManager.Instance;
        shopSystem = FindObjectOfType<ShopSystem>();
        battleSystem = FindObjectOfType<BattleSystem>();

        LoadAllCharacters();

        if (enableDebugMode)
        {
            Debug.Log("🔧 <color=cyan>[디버그 모드 활성화]</color>");
            Debug.Log("   F1: 디버그 UI 토글");
            Debug.Log("   F2: 골드 +100");
            Debug.Log("   F3: 상점 새로고침 (무료)");
            Debug.Log("   F4: 전투 즉시 시작");
        }
    }

    void Update()
    {
        if (!enableDebugMode) return;

        // UI 토글
        if (Input.GetKeyDown(toggleUIKey))
        {
            showUI = !showUI;
        }

        // 단축키
        if (Input.GetKeyDown(KeyCode.F2))
        {
            AddGold(100);
        }

        if (Input.GetKeyDown(KeyCode.F3))
        {
            FreeRefreshShop();
        }

        if (Input.GetKeyDown(KeyCode.F4))
        {
            StartBattleNow();
        }

        if (Input.GetKeyDown(KeyCode.F5))
        {
            SkipToNextRound();
        }

        if (Input.GetKeyDown(KeyCode.F6))
        {
            WinCurrentBattle();
        }
    }

    void OnGUI()
    {
        if (!enableDebugMode || !showUI || !showDebugUI) return;

        GUILayout.BeginArea(new Rect(10, 10, 400, Screen.height - 20));
        scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Width(400), GUILayout.Height(Screen.height - 20));

        GUILayout.BeginVertical("box");

        // 제목
        GUILayout.Label("🔧 <b>게임 디버거</b>", GetHeaderStyle());
        GUILayout.Space(10);

        // 게임 상태
        DrawGameStatus();
        GUILayout.Space(10);

        // 골드 컨트롤
        DrawGoldControls();
        GUILayout.Space(10);

        // 캐릭터 소환
        DrawCharacterSpawn();
        GUILayout.Space(10);

        // 편성 관리
        DrawFormationManagement();
        GUILayout.Space(10);

        // 스탯 조정
        DrawStatModification();
        GUILayout.Space(10);

        // 전투 컨트롤
        DrawBattleControls();
        GUILayout.Space(10);

        // 상점 컨트롤
        DrawShopControls();
        GUILayout.Space(10);

        // 유틸리티
        DrawUtilities();

        GUILayout.EndVertical();
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // ============================================
    // 게임 상태 표시
    // ============================================

    private void DrawGameStatus()
    {
        if (gameManager == null || gameManager.currentPlayerDeck == null) return;

        GUILayout.Label("📊 <b>게임 상태</b>", GetSubHeaderStyle());
        GUILayout.BeginVertical("box");

        var deck = gameManager.currentPlayerDeck;
        GUILayout.Label($"라운드: {deck.round}");
        GUILayout.Label($"골드: {deck.gold}");
        GUILayout.Label($"체력: {deck.health}");
        // GUILayout.Label($"승/패: {deck.wins}승 {deck.losses}패"); // 속성이 없으면 주석 처리
        GUILayout.Label($"보유 캐릭터: {deck.ownedCharacters.Count}개");
        
        // maxFormationSlots가 config에 없을 수 있으므로 안전하게 처리
        int maxSlots = 6; // 기본값
        try { maxSlots = gameManager.config.maxFormationSlots; } catch { }
        GUILayout.Label($"편성: {deck.currentFormation.Count}/{maxSlots}");

        GUILayout.EndVertical();
    }

    // ============================================
    // 골드 컨트롤
    // ============================================

    private void DrawGoldControls()
    {
        GUILayout.Label("💰 <b>골드 관리</b>", GetSubHeaderStyle());
        GUILayout.BeginVertical("box");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button($"+{goldToAdd} 골드", GUILayout.Height(30)))
        {
            AddGold(goldToAdd);
        }
        if (GUILayout.Button($"-{goldToAdd} 골드", GUILayout.Height(30)))
        {
            AddGold(-goldToAdd);
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label($"설정 골드:", GUILayout.Width(80));
        goldToSet = int.Parse(GUILayout.TextField(goldToSet.ToString(), GUILayout.Width(100)));
        if (GUILayout.Button("적용", GUILayout.Height(25)))
        {
            SetGold(goldToSet);
        }
        GUILayout.EndHorizontal();

        if (GUILayout.Button("골드 무한 (999)", GUILayout.Height(25)))
        {
            SetGold(999);
        }

        GUILayout.EndVertical();
    }

    // ============================================
    // 캐릭터 소환
    // ============================================

    private void DrawCharacterSpawn()
    {
        GUILayout.Label("⚔️ <b>캐릭터 소환</b>", GetSubHeaderStyle());
        GUILayout.BeginVertical("box");

        if (characterNames != null && characterNames.Length > 0)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("캐릭터:", GUILayout.Width(80));
            selectedSpawnIndex = EditorGUILayout.Popup(selectedSpawnIndex, characterNames, GUILayout.Width(250));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("수량:", GUILayout.Width(80));
            spawnCount = int.Parse(GUILayout.TextField(spawnCount.ToString(), GUILayout.Width(50)));
            spawnToFormation = GUILayout.Toggle(spawnToFormation, "편성에 추가");
            GUILayout.EndHorizontal();

            if (GUILayout.Button("소환", GUILayout.Height(30)))
            {
                if (selectedSpawnIndex >= 0 && selectedSpawnIndex < allCharacters.Count)
                {
                    SpawnCharacter(allCharacters[selectedSpawnIndex], spawnCount);
                }
            }
        }
        else
        {
            GUILayout.Label("⚠️ 캐릭터 데이터를 불러올 수 없습니다.");
            if (GUILayout.Button("다시 로드"))
            {
                LoadAllCharacters();
            }
        }

        GUILayout.Space(5);

        // 빠른 소환 버튼들
        GUILayout.Label("빠른 소환:", GetSmallHeaderStyle());
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("검사"))
        {
            SpawnCharacterByName("검사", 1);
        }
        if (GUILayout.Button("마법사"))
        {
            SpawnCharacterByName("마법사", 1);
        }
        if (GUILayout.Button("연구자"))
        {
            SpawnCharacterByName("연구자", 1);
        }
        if (GUILayout.Button("교섭가"))
        {
            SpawnCharacterByName("교섭가", 1);
        }
        GUILayout.EndHorizontal();

        GUILayout.EndVertical();
    }

    // ============================================
    // 편성 관리
    // ============================================

    private void DrawFormationManagement()
    {
        if (gameManager == null) return;

        GUILayout.Label("🎯 <b>편성 관리</b>", GetSubHeaderStyle());
        GUILayout.BeginVertical("box");

        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (formation.Count == 0)
        {
            GUILayout.Label("편성이 비어있습니다.");
        }
        else
        {
            for (int i = 0; i < formation.Count; i++)
            {
                var character = formation[i];
                GUILayout.BeginHorizontal("box");

                GUILayout.Label($"{i + 1}.", GUILayout.Width(25));
                GUILayout.Label(character.name, GUILayout.Width(150));
                GUILayout.Label($"ATK:{character.currentAttack}", GUILayout.Width(60));
                GUILayout.Label($"HP:{character.currentHealth}", GUILayout.Width(60));
                GUILayout.Label($"SPD:{character.currentSpeed}", GUILayout.Width(60));

                if (GUILayout.Button("X", GUILayout.Width(30)))
                {
                    RemoveCharacterFromFormation(i);
                }

                GUILayout.EndHorizontal();
            }
        }

        GUILayout.Space(5);

        if (GUILayout.Button("편성 전체 제거", GUILayout.Height(25)))
        {
            ClearFormation();
        }

        GUILayout.EndVertical();
    }

    // ============================================
    // 스탯 조정
    // ============================================

    private void DrawStatModification()
    {
        if (gameManager == null) return;

        GUILayout.Label("📊 <b>스탯 조정</b>", GetSubHeaderStyle());
        GUILayout.BeginVertical("box");

        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (formation.Count == 0)
        {
            GUILayout.Label("편성에 캐릭터가 없습니다.");
        }
        else
        {
            string[] formationNames = formation.Select((c, i) => $"{i + 1}. {c.name}").ToArray();
            selectedCharacterIndex = Mathf.Clamp(selectedCharacterIndex, 0, formation.Count - 1);

            GUILayout.BeginHorizontal();
            GUILayout.Label("대상:", GUILayout.Width(50));
            selectedCharacterIndex = EditorGUILayout.Popup(selectedCharacterIndex, formationNames, GUILayout.Width(200));
            GUILayout.EndHorizontal();

            var targetChar = formation[selectedCharacterIndex];

            GUILayout.Space(5);
            GUILayout.Label($"현재 스탯: ATK {targetChar.currentAttack} | HP {targetChar.currentHealth} | SPD {targetChar.currentSpeed}");
            GUILayout.Space(5);

            // 공격력
            GUILayout.BeginHorizontal();
            GUILayout.Label("공격력:", GUILayout.Width(80));
            if (GUILayout.Button("-", GUILayout.Width(30)))
            {
                ModifyCharacterStat(selectedCharacterIndex, StatType.Attack, -attackModifier);
            }
            attackModifier = int.Parse(GUILayout.TextField(attackModifier.ToString(), GUILayout.Width(50)));
            if (GUILayout.Button("+", GUILayout.Width(30)))
            {
                ModifyCharacterStat(selectedCharacterIndex, StatType.Attack, attackModifier);
            }
            GUILayout.EndHorizontal();

            // 체력
            GUILayout.BeginHorizontal();
            GUILayout.Label("체력:", GUILayout.Width(80));
            if (GUILayout.Button("-", GUILayout.Width(30)))
            {
                ModifyCharacterStat(selectedCharacterIndex, StatType.Health, -healthModifier);
            }
            healthModifier = int.Parse(GUILayout.TextField(healthModifier.ToString(), GUILayout.Width(50)));
            if (GUILayout.Button("+", GUILayout.Width(30)))
            {
                ModifyCharacterStat(selectedCharacterIndex, StatType.Health, healthModifier);
            }
            GUILayout.EndHorizontal();

            // 속도
            GUILayout.BeginHorizontal();
            GUILayout.Label("속도:", GUILayout.Width(80));
            if (GUILayout.Button("-", GUILayout.Width(30)))
            {
                ModifyCharacterStat(selectedCharacterIndex, StatType.Speed, -speedModifier);
            }
            speedModifier = int.Parse(GUILayout.TextField(speedModifier.ToString(), GUILayout.Width(50)));
            if (GUILayout.Button("+", GUILayout.Width(30)))
            {
                ModifyCharacterStat(selectedCharacterIndex, StatType.Speed, speedModifier);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            if (GUILayout.Button("스탯 최대치로", GUILayout.Height(25)))
            {
                MaximizeCharacterStats(selectedCharacterIndex);
            }
        }

        GUILayout.EndVertical();
    }

    // ============================================
    // 전투 컨트롤
    // ============================================

    private void DrawBattleControls()
    {
        GUILayout.Label("⚡ <b>전투 컨트롤</b>", GetSubHeaderStyle());
        GUILayout.BeginVertical("box");

        if (GUILayout.Button("전투 즉시 시작 (F4)", GUILayout.Height(30)))
        {
            StartBattleNow();
        }

        if (GUILayout.Button("전투 승리", GUILayout.Height(30)))
        {
            WinCurrentBattle();
        }

        if (GUILayout.Button("다음 라운드로 (F5)", GUILayout.Height(30)))
        {
            SkipToNextRound();
        }

        GUILayout.Space(5);

        godMode = GUILayout.Toggle(godMode, "무적 모드 (개발 중)");

        GUILayout.EndVertical();
    }

    // ============================================
    // 상점 컨트롤
    // ============================================

    private void DrawShopControls()
    {
        GUILayout.Label("🛒 <b>상점 컨트롤</b>", GetSubHeaderStyle());
        GUILayout.BeginVertical("box");

        if (GUILayout.Button("무료 새로고침 (F3)", GUILayout.Height(30)))
        {
            FreeRefreshShop();
        }

        if (GUILayout.Button("상점 모두 구매", GUILayout.Height(25)))
        {
            BuyAllShopCards();
        }

        GUILayout.EndVertical();
    }

    // ============================================
    // 유틸리티
    // ============================================

    private void DrawUtilities()
    {
        GUILayout.Label("🔧 <b>유틸리티</b>", GetSubHeaderStyle());
        GUILayout.BeginVertical("box");

        if (GUILayout.Button("체력 회복 (MAX)", GUILayout.Height(25)))
        {
            RestoreHealth();
        }

        if (GUILayout.Button("게임 상태 로그 출력", GUILayout.Height(25)))
        {
            LogGameState();
        }

        if (GUILayout.Button("모든 캐릭터 정보 출력", GUILayout.Height(25)))
        {
            LogAllCharacters();
        }

        GUILayout.Space(5);

        if (GUILayout.Button("⚠️ 게임 초기화", GUILayout.Height(30)))
        {
            ResetGame();
        }

        GUILayout.EndVertical();
    }

    // ============================================
    // 기능 구현
    // ============================================

    private void LoadAllCharacters()
    {
        allCharacters = Resources.LoadAll<CharacterDataSO>("Characters").ToList();
        characterNames = allCharacters.Select(c => c.characterName).ToArray();
        Debug.Log($"캐릭터 데이터 로드 완료: {allCharacters.Count}개");
    }

    private void AddGold(int amount)
    {
        if (gameManager == null) return;
        gameManager.AddGold(amount);
        Debug.Log($"💰 골드 {(amount > 0 ? "+" : "")}{amount} (현재: {gameManager.currentPlayerDeck.gold})");
    }

    private void SetGold(int amount)
    {
        if (gameManager == null) return;
        gameManager.currentPlayerDeck.gold = amount;
        Debug.Log($"💰 골드를 {amount}로 설정");
    }

    private void SpawnCharacter(CharacterDataSO characterData, int count)
    {
        if (gameManager == null) return;

        for (int i = 0; i < count; i++)
        {
            var instance = characterData.CreateInstance();
            gameManager.currentPlayerDeck.ownedCharacters.Add(instance);

            if (spawnToFormation && gameManager.currentPlayerDeck.currentFormation.Count < gameManager.config.maxFormationSlots)
            {
                if (instance.type == CharacterType.Spirit)
                {
                    gameManager.currentPlayerDeck.currentFormation.RemoveAll(c => c.type == CharacterType.Spirit);
                    gameManager.currentPlayerDeck.currentFormation.Insert(0, instance);
                }
                else
                {
                    gameManager.currentPlayerDeck.currentFormation.Add(instance);
                }
            }
        }

        Debug.Log($"⚔️ {characterData.characterName} x{count} 소환 완료!");
    }

    private void SpawnCharacterByName(string name, int count)
    {
        var character = allCharacters.FirstOrDefault(c => c.characterName.Contains(name));
        if (character != null)
        {
            SpawnCharacter(character, count);
        }
        else
        {
            Debug.LogWarning($"⚠️ '{name}' 캐릭터를 찾을 수 없습니다.");
        }
    }

    private void RemoveCharacterFromFormation(int index)
    {
        if (gameManager == null) return;
        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (index >= 0 && index < formation.Count)
        {
            var character = formation[index];
            formation.RemoveAt(index);
            gameManager.currentPlayerDeck.ownedCharacters.Remove(character);
            Debug.Log($"❌ {character.name}을(를) 편성에서 제거");
        }
    }

    private void ClearFormation()
    {
        if (gameManager == null) return;
        int count = gameManager.currentPlayerDeck.currentFormation.Count;
        gameManager.currentPlayerDeck.currentFormation.Clear();
        Debug.Log($"❌ 편성 전체 제거 ({count}개)");
    }

    private void ModifyCharacterStat(int index, StatType statType, int value)
    {
        if (gameManager == null) return;
        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (index >= 0 && index < formation.Count)
        {
            var character = formation[index];
            string statName = "";

            switch (statType)
            {
                case StatType.Attack:
                    character.currentAttack = Mathf.Max(1, character.currentAttack + value);
                    statName = "공격력";
                    break;
                case StatType.Health:
                    character.currentHealth = Mathf.Max(1, character.currentHealth + value);
                    statName = "체력";
                    break;
                case StatType.Speed:
                    character.currentSpeed = Mathf.Max(1, character.currentSpeed + value);
                    statName = "속도";
                    break;
            }

            Debug.Log($"📊 {character.name}의 {statName} {(value > 0 ? "+" : "")}{value}");
        }
    }

    private void MaximizeCharacterStats(int index)
    {
        if (gameManager == null) return;
        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (index >= 0 && index < formation.Count)
        {
            var character = formation[index];
            character.currentAttack = 999;
            character.currentHealth = 999;
            character.currentSpeed = 999;
            Debug.Log($"⭐ {character.name} 스탯 최대치!");
        }
    }

    private void StartBattleNow()
    {
        if (battleSystem != null && gameManager != null)
        {
            // 전투 시스템이 있으면 직접 호출
            var playerFormation = gameManager.currentPlayerDeck.currentFormation;
            
            // 임시 적 편성 생성 (간단한 테스트용)
            var enemyFormation = new List<CharacterInstance>();
            
            // 적 편성이 비어있으면 간단한 적 생성
            if (enemyFormation.Count == 0)
            {
                Debug.Log("⚠️ 적 편성이 없어 테스트용 적을 생성합니다.");
                // 간단한 테스트 적 생성은 생략 - 실제 게임 로직에서 처리하도록
            }
            
            // battleSystem.StartBattle(playerFormation, enemyFormation);
            Debug.Log("⚡ 전투 시작 시도! (gameManager에 StartBattle 메서드가 없으면 직접 BattleSystem 호출 필요)");
            
            // gameManager에 StartBattle이 있다면:
            try
            {
                // Reflection으로 메서드 존재 확인 후 호출
                var method = gameManager.GetType().GetMethod("StartBattle");
                if (method != null)
                {
                    method.Invoke(gameManager, null);
                    Debug.Log("⚡ 전투 즉시 시작!");
                }
                else
                {
                    Debug.LogWarning("⚠️ StartBattle 메서드를 찾을 수 없습니다.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"⚠️ 전투 시작 실패: {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ BattleSystem 또는 GameManager를 찾을 수 없습니다.");
        }
    }

    private void WinCurrentBattle()
    {
        if (gameManager != null)
        {
            var result = new BattleResult
            {
                isWin = true,
                damageDealt = 10,
                goldEarned = 5
            };
            gameManager.OnBattleComplete(result);
            Debug.Log("🎉 전투 승리 처리!");
        }
    }

    private void SkipToNextRound()
    {
        if (gameManager != null)
        {
            gameManager.currentPlayerDeck.round++;
            WinCurrentBattle();
            Debug.Log($"⏭️ 다음 라운드로! (현재: {gameManager.currentPlayerDeck.round})");
        }
    }

    private void FreeRefreshShop()
    {
        if (shopSystem != null)
        {
            int currentGold = gameManager.currentPlayerDeck.gold;
            gameManager.currentPlayerDeck.gold += 10; // 새로고침 비용 보상
            shopSystem.RefreshShop();
            gameManager.currentPlayerDeck.gold = currentGold;
            Debug.Log("🛒 상점 무료 새로고침!");
        }
    }

    private void BuyAllShopCards()
    {
        if (shopSystem == null || gameManager == null) return;

        var shop = shopSystem.GetCurrentShop();
        if (shop == null) return;

        int originalGold = gameManager.currentPlayerDeck.gold;
        gameManager.currentPlayerDeck.gold = 9999;

        int count = shop.availableCharacters.Count;
        for (int i = count - 1; i >= 0; i--)
        {
            shopSystem.BuyCharacter(i);
        }

        gameManager.currentPlayerDeck.gold = originalGold;
        Debug.Log($"🛒 상점 카드 {count}개 모두 구매!");
    }

    private void RestoreHealth()
    {
        if (gameManager != null)
        {
            // config.startingHealth가 없을 수 있으므로 기본값 사용
            int maxHealth = 100; // 기본값
            try 
            { 
                // config에서 가져오기 시도
                maxHealth = gameManager.config.startHealth; 
            } 
            catch 
            { 
                // config가 없으면 그냥 100으로 설정
            }
            
            gameManager.currentPlayerDeck.health = maxHealth;
            Debug.Log($"💚 체력 최대치 회복! ({maxHealth})");
        }
    }

    private void LogGameState()
    {
        if (gameManager == null) return;

        var deck = gameManager.currentPlayerDeck;
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Debug.Log("<color=cyan><b>📊 게임 상태</b></color>");
        Debug.Log($"라운드: {deck.round}");
        Debug.Log($"골드: {deck.gold}");
        Debug.Log($"체력: {deck.health}");
        // Debug.Log($"전적: {deck.wins}승 {deck.losses}패"); // 속성이 없으면 주석 처리
        Debug.Log($"보유 캐릭터: {deck.ownedCharacters.Count}개");
        
        int maxSlots = 6; // 기본값
        try { maxSlots = gameManager.config.maxFormationSlots; } catch { }
        Debug.Log($"편성: {deck.currentFormation.Count}/{maxSlots}");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
    }

    private void LogAllCharacters()
    {
        if (gameManager == null) return;

        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Debug.Log("<color=yellow><b>📋 보유 캐릭터 목록</b></color>");

        var owned = gameManager.currentPlayerDeck.ownedCharacters;
        for (int i = 0; i < owned.Count; i++)
        {
            var c = owned[i];
            Debug.Log($"{i + 1}. {c.name} [{c.type}] [{c.evolutionType}]");
            Debug.Log($"   ATK:{c.currentAttack} HP:{c.currentHealth} SPD:{c.currentSpeed}");
            Debug.Log($"   스킬: {c.skillDescription}");
        }

        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
    }

    private void ResetGame()
    {
        if (gameManager != null)
        {
            gameManager.currentPlayerDeck = new PlayerDeckData();
            
            // config에서 가져오기 시도
            try
            {
                gameManager.currentPlayerDeck.gold = gameManager.config.startGold;
            }
            catch
            {
                gameManager.currentPlayerDeck.gold = 10; // 기본값
            }
            
            try
            {
                gameManager.currentPlayerDeck.health = gameManager.config.startHealth;
            }
            catch
            {
                gameManager.currentPlayerDeck.health = 100; // 기본값
            }
            
            Debug.Log("⚠️ 게임 초기화 완료!");
        }
    }

    // ============================================
    // 스타일
    // ============================================

    private GUIStyle GetHeaderStyle()
    {
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = 18;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.cyan;
        return style;
    }

    private GUIStyle GetSubHeaderStyle()
    {
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = 14;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.yellow;
        return style;
    }

    private GUIStyle GetSmallHeaderStyle()
    {
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = 11;
        style.fontStyle = FontStyle.Bold;
        return style;
    }
}

#if UNITY_EDITOR
// ============================================
// 커스텀 에디터 Inspector
// ============================================

[CustomEditor(typeof(GameDebugger))]
public class GameDebuggerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GameDebugger debugger = (GameDebugger)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("빠른 실행 버튼", EditorStyles.boldLabel);

        EditorGUILayout.BeginVertical("box");

        if (GUILayout.Button("💰 골드 +100", GUILayout.Height(30)))
        {
            debugger.SendMessage("AddGold", 100);
        }

        if (GUILayout.Button("🛒 상점 새로고침 (무료)", GUILayout.Height(30)))
        {
            debugger.SendMessage("FreeRefreshShop");
        }

        if (GUILayout.Button("⚡ 전투 즉시 시작", GUILayout.Height(30)))
        {
            debugger.SendMessage("StartBattleNow");
        }

        if (GUILayout.Button("📊 게임 상태 로그", GUILayout.Height(30)))
        {
            debugger.SendMessage("LogGameState");
        }

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(5);
        EditorGUILayout.HelpBox("단축키\nF1: UI 토글\nF2: 골드 +100\nF3: 무료 새로고침\nF4: 전투 시작\nF5: 다음 라운드", MessageType.Info);
    }
}
#endif