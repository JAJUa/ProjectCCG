#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Unity Editor Window 기반 게임 디버그 도구
/// </summary>
public class GameDebugWindow : EditorWindow
{
    /*
    private BackendGameManager gameManager;
    private ShopSystem shopSystem;
    private BattleSystem battleSystem;

    private Vector2 scrollPosition;
    private int selectedTab = 0;
    private string[] tabNames = { "기본", "캐릭터", "전투", "상점", "로그" };

    // 캐릭터 관련
    private List<CharacterDataSO> allCharacters;
    private int selectedCharacterIndex = 0;
    private Vector2 characterScrollPosition;

    // 스탯 조정
    private int formationIndex = 0;
    private int statAttack = 10;
    private int statHealth = 10;
    private int statSpeed = 5;

    // 전투 설정
    private List<string> enemyPreset = new List<string>();
    private bool autoWin = false;

    // 로그
    private List<string> debugLogs = new List<string>();
    private Vector2 logScrollPosition;
    private int maxLogs = 100;

    [MenuItem("Tools/게임 디버거 🔧")]
    public static void ShowWindow()
    {
        var window = GetWindow<GameDebugWindow>("게임 디버거");
        window.minSize = new Vector2(600, 400);
        window.Show();
    }

    void OnEnable()
    {
        LoadAllCharacters();
        FindManagers();
        
        // 로그 리스너 등록
        Application.logMessageReceived += HandleLog;
        
        AddLog("디버거 시작됨");
    }

    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void OnGUI()
    {
        FindManagers();

        EditorGUILayout.BeginVertical();

        // 헤더
        DrawHeader();
        EditorGUILayout.Space(5);

        // 게임 상태 바
        DrawStatusBar();
        EditorGUILayout.Space(10);

        // 탭
        selectedTab = GUILayout.Toolbar(selectedTab, tabNames, GUILayout.Height(30));
        EditorGUILayout.Space(5);

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        switch (selectedTab)
        {
            case 0: DrawBasicTab(); break;
            case 1: DrawCharacterTab(); break;
            case 2: DrawBattleTab(); break;
            case 3: DrawShopTab(); break;
            case 4: DrawLogTab(); break;
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    // ============================================
    // UI 그리기
    // ============================================

    private void DrawHeader()
    {
        EditorGUILayout.BeginHorizontal("box");
        GUILayout.Label("🔧 게임 디버거", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("🔄 새로고침", GUILayout.Width(100)))
        {
            FindManagers();
            AddLog("매니저 새로고침");
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawStatusBar()
    {
        if (gameManager == null || gameManager.currentPlayerDeck == null)
        {
            EditorGUILayout.HelpBox("⚠️ 게임이 실행되지 않았습니다. Play 버튼을 눌러주세요.", MessageType.Warning);
            return;
        }

        var deck = gameManager.currentPlayerDeck;

        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.BeginHorizontal();

        // 라운드
        EditorGUILayout.LabelField($"🎮 라운드: {deck.round}", GUILayout.Width(100));

        // 골드
        EditorGUILayout.LabelField($"💰 골드: {deck.gold}", GUILayout.Width(100));

        // 체력
        EditorGUILayout.LabelField($"❤️ 체력: {deck.health}", GUILayout.Width(100));

        // 전적 (속성이 없으면 주석)
        // EditorGUILayout.LabelField($"📊 {deck.wins}승 {deck.losses}패", GUILayout.Width(100));

        // 편성
        int maxSlots = 6;
        try { maxSlots = gameManager.config.maxFormationSlots; } catch { }
        EditorGUILayout.LabelField($"⚔️ 편성: {deck.currentFormation.Count}/{maxSlots}", GUILayout.Width(100));

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    // ============================================
    // 기본 탭
    // ============================================

    private void DrawBasicTab()
    {
        if (gameManager == null) return;

        EditorGUILayout.LabelField("💰 골드 관리", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+10", GUILayout.Height(30)))
        {
            ModifyGold(10);
        }
        if (GUILayout.Button("+50", GUILayout.Height(30)))
        {
            ModifyGold(50);
        }
        if (GUILayout.Button("+100", GUILayout.Height(30)))
        {
            ModifyGold(100);
        }
        if (GUILayout.Button("+500", GUILayout.Height(30)))
        {
            ModifyGold(500);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        int targetGold = EditorGUILayout.IntField("설정 골드:", gameManager.currentPlayerDeck.gold);
        if (GUILayout.Button("적용", GUILayout.Width(60)))
        {
            SetGold(targetGold);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // 체력 관리
        EditorGUILayout.LabelField("❤️ 체력 관리", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("체력 회복 (MAX)", GUILayout.Height(30)))
        {
            RestoreHealth();
        }
        if (GUILayout.Button("체력 설정 (50)", GUILayout.Height(30)))
        {
            SetHealth(50);
        }
        EditorGUILayout.EndHorizontal();

        int targetHealth = EditorGUILayout.IntSlider("체력 설정:", gameManager.currentPlayerDeck.health, 1, 100);
        if (GUILayout.Button("적용"))
        {
            SetHealth(targetHealth);
        }

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // 라운드 관리
        EditorGUILayout.LabelField("🎮 라운드 관리", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("다음 라운드", GUILayout.Height(30)))
        {
            AdvanceRound();
        }
        if (GUILayout.Button("라운드 +5", GUILayout.Height(30)))
        {
            AdvanceRound(5);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // 게임 리셋
        EditorGUILayout.LabelField("⚠️ 위험 영역", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        GUI.backgroundColor = Color.red;
        if (GUILayout.Button("게임 초기화", GUILayout.Height(40)))
        {
            if (EditorUtility.DisplayDialog("게임 초기화", "정말로 게임을 초기화하시겠습니까?", "초기화", "취소"))
            {
                ResetGame();
            }
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndVertical();
    }

    // ============================================
    // 캐릭터 탭
    // ============================================

    private void DrawCharacterTab()
    {
        if (gameManager == null) return;

        EditorGUILayout.LabelField("⚔️ 캐릭터 소환", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        if (allCharacters != null && allCharacters.Count > 0)
        {
            string[] characterNames = allCharacters.Select(c => c.characterName).ToArray();
            selectedCharacterIndex = EditorGUILayout.Popup("캐릭터:", selectedCharacterIndex, characterNames);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("소환 (보유)", GUILayout.Height(30)))
            {
                SpawnCharacter(allCharacters[selectedCharacterIndex], false);
            }
            if (GUILayout.Button("소환 (편성)", GUILayout.Height(30)))
            {
                SpawnCharacter(allCharacters[selectedCharacterIndex], true);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("빠른 소환:", EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("검사")) SpawnByName("검사");
            if (GUILayout.Button("마법사")) SpawnByName("마법사");
            if (GUILayout.Button("연구자")) SpawnByName("연구자");
            if (GUILayout.Button("교섭가")) SpawnByName("교섭가");
            EditorGUILayout.EndHorizontal();
        }
        else
        {
            EditorGUILayout.HelpBox("캐릭터 데이터를 불러올 수 없습니다.", MessageType.Warning);
            if (GUILayout.Button("다시 로드"))
            {
                LoadAllCharacters();
            }
        }

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // 편성 관리
        EditorGUILayout.LabelField("🎯 현재 편성", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (formation.Count == 0)
        {
            EditorGUILayout.HelpBox("편성이 비어있습니다.", MessageType.Info);
        }
        else
        {
            characterScrollPosition = EditorGUILayout.BeginScrollView(characterScrollPosition, GUILayout.Height(200));

            for (int i = 0; i < formation.Count; i++)
            {
                var character = formation[i];

                EditorGUILayout.BeginHorizontal("box");

                // 캐릭터 정보
                EditorGUILayout.LabelField($"{i + 1}.", GUILayout.Width(25));
                EditorGUILayout.LabelField(character.name, GUILayout.Width(150));
                EditorGUILayout.LabelField($"ATK:{character.currentAttack}", GUILayout.Width(70));
                EditorGUILayout.LabelField($"HP:{character.currentHealth}", GUILayout.Width(70));
                EditorGUILayout.LabelField($"SPD:{character.currentSpeed}", GUILayout.Width(70));

                // 버튼
                if (GUILayout.Button("📊", GUILayout.Width(30)))
                {
                    formationIndex = i;
                    selectedTab = 1; // 스탯 조정 탭으로
                }

                GUI.backgroundColor = Color.red;
                if (GUILayout.Button("✕", GUILayout.Width(30)))
                {
                    RemoveFromFormation(i);
                }
                GUI.backgroundColor = Color.white;

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        if (GUILayout.Button("편성 전체 제거"))
        {
            ClearFormation();
        }

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // 스탯 조정
        EditorGUILayout.LabelField("📊 스탯 조정", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        if (formation.Count > 0)
        {
            string[] formationNames = formation.Select((c, i) => $"{i + 1}. {c.name}").ToArray();
            formationIndex = EditorGUILayout.Popup("대상:", formationIndex, formationNames);
            formationIndex = Mathf.Clamp(formationIndex, 0, formation.Count - 1);

            var target = formation[formationIndex];

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField($"현재: ATK {target.currentAttack} | HP {target.currentHealth} | SPD {target.currentSpeed}", EditorStyles.helpBox);
            EditorGUILayout.Space(5);

            // 공격력
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("공격력:", GUILayout.Width(60));
            if (GUILayout.Button("-", GUILayout.Width(30))) ModifyStat(StatType.Attack, -statAttack);
            statAttack = EditorGUILayout.IntField(statAttack, GUILayout.Width(50));
            if (GUILayout.Button("+", GUILayout.Width(30))) ModifyStat(StatType.Attack, statAttack);
            EditorGUILayout.EndHorizontal();

            // 체력
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("체력:", GUILayout.Width(60));
            if (GUILayout.Button("-", GUILayout.Width(30))) ModifyStat(StatType.Health, -statHealth);
            statHealth = EditorGUILayout.IntField(statHealth, GUILayout.Width(50));
            if (GUILayout.Button("+", GUILayout.Width(30))) ModifyStat(StatType.Health, statHealth);
            EditorGUILayout.EndHorizontal();

            // 속도
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("속도:", GUILayout.Width(60));
            if (GUILayout.Button("-", GUILayout.Width(30))) ModifyStat(StatType.Speed, -statSpeed);
            statSpeed = EditorGUILayout.IntField(statSpeed, GUILayout.Width(50));
            if (GUILayout.Button("+", GUILayout.Width(30))) ModifyStat(StatType.Speed, statSpeed);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            if (GUILayout.Button("스탯 최대치 (999)", GUILayout.Height(30)))
            {
                MaximizeStat();
            }
        }
        else
        {
            EditorGUILayout.HelpBox("편성에 캐릭터가 없습니다.", MessageType.Info);
        }

        EditorGUILayout.EndVertical();
    }

    // ============================================
    // 전투 탭
    // ============================================

    private void DrawBattleTab()
    {
        EditorGUILayout.LabelField("⚡ 전투 컨트롤", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        if (GUILayout.Button("전투 즉시 시작", GUILayout.Height(40)))
        {
            StartBattle();
        }

        EditorGUILayout.Space(5);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("전투 승리", GUILayout.Height(35)))
        {
            WinBattle();
        }
        if (GUILayout.Button("전투 패배", GUILayout.Height(35)))
        {
            LoseBattle();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(5);

        autoWin = EditorGUILayout.Toggle("자동 승리 모드", autoWin);

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // 적 편성 프리셋
        EditorGUILayout.LabelField("👹 적 편성 설정 (개발 예정)", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.HelpBox("적 편성을 미리 설정하는 기능은 아직 개발 중입니다.", MessageType.Info);
        EditorGUILayout.EndVertical();
    }

    // ============================================
    // 상점 탭
    // ============================================

    private void DrawShopTab()
    {
        EditorGUILayout.LabelField("🛒 상점 컨트롤", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        if (GUILayout.Button("무료 새로고침", GUILayout.Height(40)))
        {
            FreeRefreshShop();
        }

        EditorGUILayout.Space(5);

        if (GUILayout.Button("상점 모두 구매", GUILayout.Height(35)))
        {
            BuyAllShop();
        }

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // 현재 상점 카드
        if (shopSystem != null)
        {
            EditorGUILayout.LabelField("📋 현재 상점", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");

            var shop = shopSystem.GetCurrentShop();
            if (shop != null && shop.availableCharacters.Count > 0)
            {
                foreach (var character in shop.availableCharacters)
                {
                    EditorGUILayout.BeginHorizontal("box");
                    EditorGUILayout.LabelField(character.name, GUILayout.Width(150));
                    EditorGUILayout.LabelField($"{character.buyCost}G", GUILayout.Width(50));
                    EditorGUILayout.LabelField($"ATK:{character.currentAttack}", GUILayout.Width(70));
                    EditorGUILayout.LabelField($"HP:{character.currentHealth}", GUILayout.Width(70));
                    EditorGUILayout.LabelField($"SPD:{character.currentSpeed}", GUILayout.Width(70));
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("상점이 비어있습니다.", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }
    }

    // ============================================
    // 로그 탭
    // ============================================

    private void DrawLogTab()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("📝 디버그 로그", EditorStyles.boldLabel);
        if (GUILayout.Button("지우기", GUILayout.Width(80)))
        {
            debugLogs.Clear();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginVertical("box");

        logScrollPosition = EditorGUILayout.BeginScrollView(logScrollPosition, GUILayout.Height(300));

        foreach (var log in debugLogs)
        {
            EditorGUILayout.LabelField(log, EditorStyles.wordWrappedLabel);
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(5);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("게임 상태 로그"))
        {
            LogGameState();
        }
        if (GUILayout.Button("캐릭터 목록 로그"))
        {
            LogAllCharacters();
        }
        EditorGUILayout.EndHorizontal();
    }

    // ============================================
    // 기능 구현
    // ============================================

    private void FindManagers()
    {
        if (Application.isPlaying)
        {
            if (gameManager == null)
                gameManager = BackendGameManager.Instance;
            if (shopSystem == null)
                shopSystem = FindObjectOfType<ShopSystem>();
            if (battleSystem == null)
                battleSystem = FindObjectOfType<BattleSystem>();
        }
    }

    private void LoadAllCharacters()
    {
        allCharacters = Resources.LoadAll<CharacterDataSO>("Characters").ToList();
        AddLog($"캐릭터 데이터 로드: {allCharacters.Count}개");
    }

    private void ModifyGold(int amount)
    {
        if (gameManager == null) return;
        gameManager.AddGold(amount);
        AddLog($"골드 {(amount > 0 ? "+" : "")}{amount} (현재: {gameManager.currentPlayerDeck.gold})");
    }

    private void SetGold(int amount)
    {
        if (gameManager == null) return;
        gameManager.currentPlayerDeck.gold = amount;
        AddLog($"골드 설정: {amount}");
    }

    private void RestoreHealth()
    {
        if (gameManager == null) return;
        
        int maxHealth = 100; // 기본값
        try { maxHealth = gameManager.config.startHealth; } catch { }
        
        gameManager.currentPlayerDeck.health = maxHealth;
        AddLog($"체력 회복: {maxHealth}");
    }

    private void SetHealth(int amount)
    {
        if (gameManager == null) return;
        gameManager.currentPlayerDeck.health = amount;
        AddLog($"체력 설정: {amount}");
    }

    private void AdvanceRound(int count = 1)
    {
        if (gameManager == null) return;
        gameManager.currentPlayerDeck.round += count;
        AddLog($"라운드 +{count} (현재: {gameManager.currentPlayerDeck.round})");
    }

    private void SpawnCharacter(CharacterDataSO data, bool addToFormation)
    {
        if (gameManager == null) return;

        var instance = data.CreateInstance();
        gameManager.currentPlayerDeck.ownedCharacters.Add(instance);

        if (addToFormation && gameManager.currentPlayerDeck.currentFormation.Count < gameManager.config.maxFormationSlots)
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

        AddLog($"소환: {data.characterName}");
    }

    private void SpawnByName(string name)
    {
        var character = allCharacters.FirstOrDefault(c => c.characterName.Contains(name));
        if (character != null)
        {
            SpawnCharacter(character, true);
        }
    }

    private void RemoveFromFormation(int index)
    {
        if (gameManager == null) return;
        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (index >= 0 && index < formation.Count)
        {
            var character = formation[index];
            formation.RemoveAt(index);
            gameManager.currentPlayerDeck.ownedCharacters.Remove(character);
            AddLog($"제거: {character.name}");
        }
    }

    private void ClearFormation()
    {
        if (gameManager == null) return;
        int count = gameManager.currentPlayerDeck.currentFormation.Count;
        gameManager.currentPlayerDeck.currentFormation.Clear();
        AddLog($"편성 전체 제거: {count}개");
    }

    private void ModifyStat(StatType statType, int value)
    {
        if (gameManager == null) return;
        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (formationIndex >= 0 && formationIndex < formation.Count)
        {
            var character = formation[formationIndex];

            switch (statType)
            {
                case StatType.Attack:
                    character.currentAttack = Mathf.Max(1, character.currentAttack + value);
                    break;
                case StatType.Health:
                    character.currentHealth = Mathf.Max(1, character.currentHealth + value);
                    break;
                case StatType.Speed:
                    character.currentSpeed = Mathf.Max(1, character.currentSpeed + value);
                    break;
            }

            AddLog($"스탯 변경: {character.name} {statType} {(value > 0 ? "+" : "")}{value}");
        }
    }

    private void MaximizeStat()
    {
        if (gameManager == null) return;
        var formation = gameManager.currentPlayerDeck.currentFormation;

        if (formationIndex >= 0 && formationIndex < formation.Count)
        {
            var character = formation[formationIndex];
            character.currentAttack = 999;
            character.currentHealth = 999;
            character.currentSpeed = 999;
            AddLog($"최대치: {character.name}");
        }
    }

    private void StartBattle()
    {
        if (gameManager != null)
        {
            try
            {
                var method = gameManager.GetType().GetMethod("StartBattle");
                if (method != null)
                {
                    method.Invoke(gameManager, null);
                    AddLog("전투 시작");
                }
                else
                {
                    AddLog("⚠️ StartBattle 메서드 없음");
                }
            }
            catch (System.Exception e)
            {
                AddLog($"⚠️ 전투 시작 실패: {e.Message}");
            }
        }
    }

    private void WinBattle()
    {
        if (gameManager != null)
        {
            var result = new BattleResult { isWin = true, damageDealt = 10, goldEarned = 5 };
            gameManager.OnBattleComplete(result);
            AddLog("전투 승리");
        }
    }

    private void LoseBattle()
    {
        if (gameManager != null)
        {
            var result = new BattleResult { isWin = false, damageDealt = 0, goldEarned = 3 };
            gameManager.OnBattleComplete(result);
            AddLog("전투 패배");
        }
    }

    private void FreeRefreshShop()
    {
        if (shopSystem != null && gameManager != null)
        {
            int currentGold = gameManager.currentPlayerDeck.gold;
            gameManager.currentPlayerDeck.gold += 10;
            shopSystem.RefreshShop();
            gameManager.currentPlayerDeck.gold = currentGold;
            AddLog("무료 새로고침");
        }
    }

    private void BuyAllShop()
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
        AddLog($"전체 구매: {count}개");
    }

    private void ResetGame()
    {
        if (gameManager != null)
        {
            gameManager.currentPlayerDeck = new PlayerDeckData();
            
            try { gameManager.currentPlayerDeck.gold = gameManager.config.startGold; } 
            catch { gameManager.currentPlayerDeck.gold = 10; }
            
            try { gameManager.currentPlayerDeck.health = gameManager.config.startHealth; }
            catch { gameManager.currentPlayerDeck.health = 100; }
            
            AddLog("게임 초기화");
        }
    }

    private void LogGameState()
    {
        if (gameManager == null) return;
        var deck = gameManager.currentPlayerDeck;
        
        AddLog("━━━━━━━━━━━━━━━━━━━━━━");
        AddLog($"라운드: {deck.round} | 골드: {deck.gold} | 체력: {deck.health}");
        // AddLog($"전적: {deck.wins}승 {deck.losses}패"); // 속성이 없으면 주석
        AddLog($"보유: {deck.ownedCharacters.Count}개 | 편성: {deck.currentFormation.Count}개");
        AddLog("━━━━━━━━━━━━━━━━━━━━━━");
    }

    private void LogAllCharacters()
    {
        if (gameManager == null) return;

        AddLog("━━━━ 보유 캐릭터 ━━━━");
        foreach (var c in gameManager.currentPlayerDeck.ownedCharacters)
        {
            AddLog($"{c.name} | ATK:{c.currentAttack} HP:{c.currentHealth} SPD:{c.currentSpeed}");
        }
        AddLog("━━━━━━━━━━━━━━━━━━━━━━");
    }

    private void AddLog(string message)
    {
        string timestamp = System.DateTime.Now.ToString("HH:mm:ss");
        debugLogs.Insert(0, $"[{timestamp}] {message}");

        if (debugLogs.Count > maxLogs)
        {
            debugLogs.RemoveAt(debugLogs.Count - 1);
        }

        Repaint();
    }

    private void HandleLog(string logString, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception)
        {
            AddLog($"❌ {logString}");
        }
    }*/
}
#endif