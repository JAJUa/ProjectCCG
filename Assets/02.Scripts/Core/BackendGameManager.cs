using System;
using System.Collections.Generic;
using UnityEngine;
using BackEnd;
using LitJson;
using System.Collections;

public class BackendGameManager : MonoBehaviour
{
    public static BackendGameManager Instance { get; private set; }
    
    // 현재 플레이어 정보
    public PlayerDeckData currentPlayerDeck;
    public string myPlayerId;
    
    // 매칭 정보
    public MatchData currentMatch;
    public bool isMatching = false;
    
    // 상태 관리를 위한 변수
    private bool myReady = false;
    private float shopTimer = 30f;
    private Coroutine shopTimerCoroutine;
    
    // 공유된 시드를 저장할 변수
    private int _syncedSeed; // 서버용 랜덤 시드
    private System.Random _logicRandom; // 상점 및 운영용 로직 랜덤
    
    // 덱 정보가 게임 시작보다 먼저 왔을 경우 임시 저장할 변수
    private NetworkDeckData _pendingEnemyDeck = null;
    
    // 게임 설정
    public GameConfig config = new GameConfig();
    
    // 이벤트
    public Action<bool> OnMatchFound;
    public Action<BattleResult> OnBattleEnd;
    public Action OnShopPhaseStart;
    public Action OnBattleStart;
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        InitializeBackend();
        
        // 나중에 따로 함수 만들기
        BackendMatchManager.Instance.Init();
    }

    // ============================================
    // 뒤끝 초기화
    // ============================================
    
    private void InitializeBackend()
    {
        var bro = Backend.Initialize();
        
        #if UNITY_EDITOR
        Test("User1", "1234", "이름11");
        #else
        Test("User2", "4321", "이름22");
        #endif
        
        if(bro.IsSuccess())
        {
            Debug.Log("뒤끝 초기화 성공");
            
            // 로그인 후 플레이어 데이터 로드
            if(Backend.IsLogin)
            {
                myPlayerId = Backend.UserInDate;
                LoadPlayerDeck(); // 덱 정보 로드
                
                // 로그인 성공 직후 매칭 리스트를 미리 받아옵니다.
                BackendMatchManager.Instance.GetMatchList((success, msg) => {
                    if(success) Debug.Log("매칭 리스트 로드 완료");
                    else Debug.LogError($"매칭 리스트 로드 실패: {msg}");
                });
            }
        }
        else
        {
            Debug.LogError("뒤끝 초기화 실패: " + bro);
        }
    }

    void Test(string id, string password, string nickname)
    {
        {
            var bro2 = Backend.BMember.CustomSignUp(id, password);

            if (bro2.IsSuccess())
            {
                Debug.Log("회원가입에 성공했습니다. : " + bro2);
            }
            else
            {
                Debug.LogError("회원가입에 실패했습니다. : " + bro2);
            }
            
            var bro3 = Backend.BMember.CustomLogin(id, password);

            if (bro3.IsSuccess())
            {
                Debug.Log("로그인이 성공했습니다. : " + bro3);
            }
            else
            {
                Debug.LogError("로그인이 실패했습니다. : " + bro3);
            }
            
            var bro4 = Backend.BMember.UpdateNickname(nickname);

            if (bro4.IsSuccess())
            {
                Debug.Log("닉네임 변경에 성공했습니다 : " + bro4);
            }
            else
            {
                Debug.LogError("닉네임 변경에 실패했습니다 : " + bro4);
            }
        }
    }

    // ============================================
    // 플레이어 덱 데이터 관리
    // ============================================
    
    public void LoadPlayerDeck()
    {
        // 뒤끝 게임정보에서 덱 데이터 불러오기
        var bro = Backend.GameData.GetMyData("PlayerDeck", new Where());

        if (bro.IsSuccess())
        {
            Debug.Log("덱 데이터 로드 성공");
            
            if(bro.GetReturnValuetoJSON()["rows"].Count > 0)
            {
                JsonData data = bro.GetReturnValuetoJSON()["rows"][0];
                string deckJson = data["deckData"]["S"].ToString();
                currentPlayerDeck = JsonUtility.FromJson<PlayerDeckData>(deckJson);
            }
            else
            {
                // 새 플레이어 - 기본 덱 생성
                CreateNewPlayerDeck();
            }
        }
        else
        {
            Debug.Log("덱 데이터 없음 - 새로 생성");
            CreateNewPlayerDeck();
        }
    }
    
    private void CreateNewPlayerDeck()
    {
        currentPlayerDeck = new PlayerDeckData
        {
            playerId = myPlayerId,
            gold = config.startGold,
            health = config.startHealth,
            round = 1,
            ownedCharacters = new List<CharacterInstance>()
            // currentFormation 제거 (생성자에서 자동 초기화)
        };

        // 시작 캐릭터 지급 (예시 - CharacterDataSO를 로드해야 함)
        CharacterDataSO startCharacterData = Resources.Load<CharacterDataSO>("Characters/Character_Swordsman");
        if (startCharacterData != null)
        {
            var startCharacter = startCharacterData.CreateInstance();
            currentPlayerDeck.ownedCharacters.Add(startCharacter);
        }

        SavePlayerDeck();
    }
    
    public void SavePlayerDeck()
    {
        Param param = new Param();
        param.Add("deckData", JsonUtility.ToJson(currentPlayerDeck));

        var bro = Backend.GameData.Insert("Ranking", param);

        if (bro.IsSuccess())
        {
            Debug.Log("덱 저장 성공");
        }
        else
        {
            Debug.LogError("덱 저장 실패: " + bro);
        }
    }
    
    public void UpdatePlayerDeck()
    {
        Where where = new Where();
        where.Equal("playerId", myPlayerId);
        
        Param param = new Param();
        param.Add("deckData", JsonUtility.ToJson(currentPlayerDeck));
        /*
        var bro = Backend.URank.User.GetRankList(count);

        if (bro.IsSuccess())
        {
            Debug.Log("덱 업데이트 성공");
        }
        else
        {
            Debug.LogError("덱 업데이트 실패: " + bro);
        }*/
    }

    // ============================================
    // PVP 매칭 시스템 (뒤끝 매치 사용)
    // ============================================
    
    public void StartMatchmaking()
    {
        if(isMatching)
        {
            Debug.Log("이미 매칭 중입니다");
            return;
        }
        
        isMatching = true;
        Debug.Log("매칭 시작...");
        
        BackendMatchManager.Instance.RequestMatch();
        
        // 임시: 랜덤 매칭 시뮬레이션
        //StartCoroutine(SimulateMatching());
    }
    
    private IEnumerator SimulateMatching()
    {
        yield return new UnityEngine.WaitForSeconds(2f);
        
        // 매칭 성공 (임시 AI 상대)
        CreateMatchWithAI();
        
        isMatching = false;
        OnMatchFound?.Invoke(true);
    }
    
    private void CreateMatchWithAI()
    {
        currentMatch = new MatchData
        {
            matchId = System.Guid.NewGuid().ToString(),
            player1Id = myPlayerId,
            player2Id = "AI_Player",
            player1Deck = currentPlayerDeck,
            player2Deck = CreateAIDeck(),
            currentRound = 1,
            currentPhase = "Shop"
        };
        
        Debug.Log("매칭 성공! 게임 시작");
    }
    
    private PlayerDeckData CreateAIDeck()
    {
        PlayerDeckData aiDeck = new PlayerDeckData
        {
            playerId = "AI_Player",
            gold = config.startGold,
            health = config.startHealth,
            round = 1
        };
    
        // AI 기본 캐릭터 추가
        CharacterDataSO[] allCharacters = Resources.LoadAll<CharacterDataSO>("Characters");
        for(int i = 0; i < 3 && i < allCharacters.Length; i++)
        {
            var randomChar = allCharacters[GetLogicRandom(0, allCharacters.Length)].CreateInstance();
            aiDeck.currentFormation[i] = randomChar; // ? Dictionary 방식
        }

        return aiDeck;
    }
    
    public void CancelMatchmaking()
    {
        isMatching = false;
        Debug.Log("매칭 취소");
        
        BackendMatchManager.Instance.CancelRegistMatchMaking();
    }
    
    // 매칭 성사 후 게임 시작
    // TODO: START 너무 많음. 나중에 통합
    public void StartGame(string p1Name, string p2Name, int seed)
    {
        // Random 시스템이 서로 클라이언트와 시드가 동일해야함 (최적화용)
        _syncedSeed = seed; // 원본 시드 저장 (이 변수는 절대 변경되지 않음)
        _logicRandom = new System.Random(seed); // 상점용 랜덤 (새로고침 시 상태 변함)
        
        // 데이터 초기화
        currentMatch = new MatchData
        {
            player1Id = p1Name,
            player2Id = p2Name,
            currentRound = 1,
            
            // 내 덱 정보를 currentMatch에 연결. (불확실)
            player1Deck = currentPlayerDeck, 
            // 상대 덱(player2Deck)은 StartBattlePhase에서 채워짐
            player2Deck = new PlayerDeckData()
        };
        
        Debug.Log("<color=green>게임 데이터 초기화 완료</color>");

        // [추가] 혹시 미리 도착한 적 덱 정보가 있다면 지금 처리
        if (_pendingEnemyDeck != null)
        {
            Debug.Log("대기 중이던 적 덱 정보를 처리합니다.");
            OnOpponentDeckReceived(_pendingEnemyDeck);
            _pendingEnemyDeck = null;
        }

        StartShopPhase();
    }

    // ============================================
    // 게임 진행 관리
    // ============================================
    
    public void StartShopPhase()
    {
        if(currentMatch == null) return;
        
        currentMatch.currentPhase = "Shop";
        Debug.Log($"라운드 {currentMatch.currentRound} - 상점 단계 시작");
        myReady = false;
        BackendMatchManager.Instance.isOpponentReady = false;
        
        OnShopPhaseStart?.Invoke();

        if (shopTimerCoroutine != null) StopCoroutine(shopTimerCoroutine);
        shopTimerCoroutine = StartCoroutine(ShopTimer());
    }
    
    // TODO: UI추가 근데 굳이 코루틴 써야하나.
    private IEnumerator ShopTimer()
    {
        float timeLeft = 999f;
        while (timeLeft > 0)
        {
            timeLeft -= Time.deltaTime;
            // UI에 시간 업데이트 필요
            
            // 둘 다 준비되면 조기 종료 (CheckAllPlayersReady에서 처리)
            yield return null;
        }
        
        // 시간 초과 시 강제 전투 진입
        ProceedToBattlePrep();
    }
    
    public void ToggleReadyState()
    {
        myReady = !myReady;
        
        // 준비 상태 전송
        if (myReady)
        {
            BackendMatchManager.Instance.SendData(PacketType.Ready, "Ready");
        }
        // 취소는 패킷 설계상 복잡해지므로, 일단 준비 누르면 취소 불가 혹은 별도 패킷 필요
        // 기획서에는 "재클릭시 취소"가 있으므로, Ready 패킷에 bool값을 담아 보내는 게 좋음.
        // 여기서는 단순화를 위해 Ready만 구현.
        
        CheckAllPlayersReady();
    }
    
    public void CheckAllPlayersReady()
    {
        // 나도 준비되고 상대도 준비되었는가?
        if (myReady && BackendMatchManager.Instance.isOpponentReady)
        {
            if (shopTimerCoroutine != null) StopCoroutine(shopTimerCoroutine);
            ProceedToBattlePrep();
        }
    }
    
    // ============================================
    // 전투 준비 (덱 교환)
    // ============================================
    private void ProceedToBattlePrep()
    {
        currentMatch.currentPhase = "Sync";
        Debug.Log("전투 준비: 덱 데이터 전송 중...");

        NetworkDeckData myNetDeck = new NetworkDeckData();
    
        // ? Dictionary 순회 수정
        foreach(var kvp in currentPlayerDeck.currentFormation)
        {
            int slotIndex = kvp.Key;
            CharacterInstance unit = kvp.Value;
        
            myNetDeck.units.Add(new NetworkUnitData { 
                characterID = unit.id, // dataSource.name → id
                positionIndex = slotIndex // 실제 슬롯 인덱스
            });
        }
        myNetDeck.currentHealth = currentPlayerDeck.health;

        // 전송
        BackendMatchManager.Instance.SendData(PacketType.DeckInfo, JsonUtility.ToJson(myNetDeck));
    }
    
    // 상대 덱 수신 시 (콜백)
    public void OnOpponentDeckReceived(NetworkDeckData enemyNetDeck)
    {
        // [추가] 아직 게임 초기화(StartGame)가 안 끝났는데 덱 정보가 왔다면?
        if (currentMatch == null || _logicRandom == null)
        {
            Debug.LogWarning("게임 초기화 전 덱 정보 수신! 대기열에 저장합니다.");
            _pendingEnemyDeck = enemyNetDeck;
            return;
        }
        
        Debug.Log("상대 덱 수신 완료. 전투 시작.");
        
        // 네트워크 데이터를 실제 객체로 변환
        Dictionary<int, CharacterInstance> enemyFormation = new Dictionary<int, CharacterInstance>();
        foreach(var netUnit in enemyNetDeck.units)
        {
            CharacterDataSO data = Resources.Load<CharacterDataSO>($"Characters/Character_{netUnit.characterID}");
            Debug.Log($"리이소스: {netUnit.characterID} / Characters/Character_{netUnit.characterID} / 이거뜨면 성공: {data.characterID}");
            
            if(data != null)
            {
                CharacterInstance instance = data.CreateInstance();
        
                // ? null 체크 추가
                if (instance != null)
                {
                    enemyFormation[netUnit.positionIndex] = instance;
                    Debug.Log($"? {netUnit.characterID} → Slot {netUnit.positionIndex}");
                }
                else
                {
                    Debug.LogError($"? CreateInstance() null: {netUnit.characterID}");
                }
            }
            else
            {
                Debug.LogError($"? Resources.Load 실패: {netUnit.characterID}");
            }
            /*if(data != null)
            {
                enemyFormation[netUnit.positionIndex] = data.CreateInstance();
            }*/
        }

        // 전투 시작
        StartBattlePhase(enemyFormation);
    }
    
    private void StartBattlePhase(Dictionary<int, CharacterInstance> enemyFormation)
    {
        if(currentMatch == null) 
        {
            Debug.LogError("StartBattlePhase 실패: currentMatch가 null입니다.");
            return;
        }
        
        Debug.Log("에너미포메션~: " + enemyFormation);
    
        currentMatch.currentPhase = "Battle";
        
        // 적군 데이터를 currentMatch에 넣어줘야 UI에서 표시됨
        if (currentMatch.player2Deck == null) currentMatch.player2Deck = new PlayerDeckData();
        currentMatch.player2Deck.currentFormation = enemyFormation;

        Debug.Log($"라운드 {currentMatch.currentRound} - 전투 단계 시작");
    
        // 공유된 기본 시드 + 현재 라운드 번호를 더해서 파생 시드 생성
        int roundSeed = GenerateRoundSeed(_syncedSeed, currentMatch.currentRound);

        // 1. 전투 시스템 시작
        //GetComponent<BattleSystem>().StartBattle(currentPlayerDeck.currentFormation, enemyFormation, roundSeed);
        GetComponent<BattleSystem>().StartBattle(
            ConvertFormationToList(currentPlayerDeck.currentFormation),
            ConvertFormationToList(enemyFormation),
            roundSeed
        );
        
        // 2. UI 갱신 알림
        OnBattleStart?.Invoke();
    }
    
    private int GenerateRoundSeed(int baseSeed, int round)
    {
        unchecked // 오버플로우 발생 시 에러 없이 순환
        {
            // 라운드마다 시드가 겹치지 않게 소수를 곱해서 더함
            return baseSeed + (round * 7919); 
        }
    }
    
    // Helper 메서드 추가??
    private List<CharacterInstance> ConvertFormationToList(Dictionary<int, CharacterInstance> formation)
    {
        List<CharacterInstance> list = new List<CharacterInstance>();
        for (int i = 0; i < 6; i++)
        {
            if (formation.ContainsKey(i))
            {
                list.Add(formation[i]);
            }
        }
        return list;
    }
    
    // BattleSystem에서 전투 종료 시 호출 (기존 코드 OnBattleComplete 수정)
    public void OnBattleComplete(BattleResult localResult)
    {
        if(currentMatch == null) return;
        
        Debug.Log("로컬 전투 종료. 결과 서버 전송 대기.");
        
        // 내 결과 전송
        MatchResultData myResultData = new MatchResultData
        {
            isWin = localResult.isWin,
            damageDealt = localResult.damageDealt
        };
        
        BackendMatchManager.Instance.SendData(PacketType.BattleResult, JsonUtility.ToJson(myResultData));
        
        StartCoroutine(WaitOpponentResultRoutine(localResult));
    }
    
    private IEnumerator WaitOpponentResultRoutine(BattleResult myResult)
    {
        float timer = 0f;
        // 상대 결과가 올 때까지 대기 (검증 로직이 완료되면 currentMatch.currentPhase가 바뀜을 이용하거나 별도 플래그 사용)
        while(timer < 10f) 
        {
            timer += Time.deltaTime;
            // 이미 다음 라운드로 넘어갔다면 종료
            if(currentMatch == null || currentMatch.currentPhase == "Shop") yield break; 
            yield return null;
        }

        Debug.LogWarning("상대방 결과 응답 시간 초과! 오류!");
        // 타임아웃 시 내 결과가 맞다고 가정하고 진행 (혹은 무승부 처리)
        ProcessRoundResult(myResult.isWin, myResult.damageDealt);
    }
    
    // 상대 결과 수신 시 검증 (Q2 상호 검증)
    public void OnOpponentResultReceived(MatchResultData enemyResult)
    {
        // TODO:내 로컬 결과가 아직 안 나왔으면 대기해야 함 (여기서는 생략, 실제론 상태 체크 필요)
        // 편의상 BattleSystem의 결과가 battleResult 변수에 있다고 가정
        var myResult = GetComponent<BattleSystem>().GetLastResult(); // BattleSystem에 Getter 추가 필요

        if (myResult == null) return; // 아직 내 전투 안끝남

        ValidateMatchResult(myResult, enemyResult);
    }

    private void ValidateMatchResult(BattleResult myLocal, MatchResultData enemyRemote)
    {
        bool isValid = false;

        // 승패가 엇갈려야 정상
        if (myLocal.isWin && !enemyRemote.isWin) isValid = true;
        else if (!myLocal.isWin && enemyRemote.isWin) isValid = true;

        if (isValid)
        {
            Debug.Log("결과 검증 성공!");
            // 결과 반영 및 다음 라운드
            ProcessRoundResult(myLocal.isWin, myLocal.damageDealt);
        }
        else
        {
            Debug.LogError("결과 불일치! (해킹 의심 혹은 동기화 오류)");
            // 무효 처리 or 강제 종료
            // Backend.Match.LeaveMatchRoom();
        }
    }
    
    // 테스트용 AI
    public NetworkDeckData CreateAIDeckNetworkData()
    {
        // 간단한 AI 덱 생성 로직
        NetworkDeckData aiData = new NetworkDeckData();
        aiData.units.Add(new NetworkUnitData { characterID = "Character_Swordsman" });
        return aiData;
    }
    
    public void ProcessRoundResult(bool isWin, int damageDealt)
    {
        Debug.Log($"라운드 정산: {(isWin ? "승리" : "패배")}");

        // 1. 골드 지급 및 체력 정산
        int earnedGold = isWin ? config.winGold : config.loseGold;
        currentPlayerDeck.gold += earnedGold;

        if (isWin)
        {
            // 내가 이겼으면 상대 체력 감소
            currentMatch.player2Deck.health -= damageDealt;
            Debug.Log($"적에게 {damageDealt} 데미지! (적 남은 체력: {currentMatch.player2Deck.health})");
        }
        else
        {
            // 내가 졌으면 내 체력 감소
            // (상대가 준 데미지는 패킷에 포함하지 않았으므로 설정된 패배 데미지 사용하거나, 
            //  정확히 하려면 상대에게서 받은 damageDealt를 사용해야 함. 
            //  여기서는 기획서의 '패배 시 플레이어 체력 감소' 규칙인 damagePerLoss 사용)
            currentPlayerDeck.health -= config.damagePerLoss;
            Debug.Log($"패배하여 {config.damagePerLoss} 데미지 입음! (내 남은 체력: {currentPlayerDeck.health})");
        }

        // 변경된 내 덱 정보(골드, 체력) 저장 (랭킹이나 로컬 저장용)
        SavePlayerDeck();

        // 2. 게임 종료 체크
        if (currentPlayerDeck.health <= 0)
        {
            EndGame(false); // 패배 처리
        }
        else if (currentMatch.player2Deck.health <= 0)
        {
            EndGame(true); // 승리 처리
        }
        else
        {
            // 3. 다음 라운드 진행
            currentMatch.currentRound++;
            currentPlayerDeck.round++;
        
            Debug.Log($"=== 라운드 {currentMatch.currentRound} 시작 ===");
        
            // 다시 상점 페이즈로 돌아감
            StartShopPhase(); 
        }
    }
    
    private void EndGame(bool isWin)
    {
        Debug.Log($"게임 종료: {(isWin ? "승리!" : "패배...")}");
        
        // UI 결과창 띄우기 호출
        // UIManager.Instance.ShowGameResult(isWin); 

        // 매칭 룸 퇴장 및 초기화
        if(BackendMatchManager.Instance.isConnectInGameServer)
        {
            Backend.Match.LeaveMatchRoom();
            
            // 매니저 상태 업데이트 (선택 사항, 매니저가 이벤트로 처리하면 생략 가능)
            //TODO: 필요한지 테스트
            //BackendMatchManager.Instance.isConnectInGameServer = false;
            //BackendMatchManager.Instance.isJoinGameRoom = false;
        }
    
        currentMatch = null;
        isMatching = false;
        
        // TODO:승리/패배에 따른 보상 처리...
    }
    
    // 로컬용 확률 (상점 리롤용)
    public int GetLogicRandom(int min, int max)
    {
        if (_logicRandom == null) return UnityEngine.Random.Range(min, max);
        return _logicRandom.Next(min, max);
    }
    
    // 시드용 랜덤 플로트 (배틀 전용) Getter
    public float GetRandomFloat()
    {
        var battleSystem = GetComponent<BattleSystem>(); //TODO: 비용 비쌈 GetComponent
        return battleSystem.GetRandomFloat();
    }
    
    // 시드용 랜덤 인트 (배틀 전용) Getter
    public int GetRandomInt(int min, int max)
    {
        var battleSystem = GetComponent<BattleSystem>(); //TODO: 비용 비쌈 GetComponent
        return battleSystem.GetRandomInt(min, max);
    }
    
    // 시드용 랜덤 인트... 시드용 랜덤 셔플...

    // ============================================
    // 랭킹 시스템
    // ============================================
    
    public void UpdateRanking(int score)
    {
        Param param = new Param();
        param.Add("score", score);
        param.Add("wins", 1); // 승리 횟수 등
        
        /*var bro = Backend.GameInfo.InsertOrUpdate("Ranking", param);
        
        if(bro.IsSuccess())
        {
            Debug.Log("랭킹 업데이트 성공");
        }*/
    }
    
    public void GetTopRankings(int count = 10)
    {
        /*var bro = Backend.GameInfo.GetRankList("Ranking", count);
        
        if(bro.IsSuccess())
        {
            Debug.Log("랭킹 조회 성공");
            // 랭킹 데이터 파싱 및 표시
        }*/
    }

    // ============================================
    // 유틸리티
    // ============================================
    
    public void AddGold(int amount)
    {
        currentPlayerDeck.gold += amount;
        UpdatePlayerDeck();
    }
    
    public bool SpendGold(int amount)
    {
        if(currentPlayerDeck.gold >= amount)
        {
            currentPlayerDeck.gold -= amount;
            UpdatePlayerDeck();
            return true;
        }
        return false;
    }
    
    public bool CanAddToFormation()
    {
        // ? Dictionary 버전: GetFormationCount() 사용
        return currentPlayerDeck.GetFormationCount() < config.maxFormationSlots;
    }
    
    public void AddToFormation(CharacterInstance character)
    {
        if(CanAddToFormation())
        {
            // 신령 중복 체크
            if(character.type == CharacterType.Spirit)
            {
                // Dictionary 버전: RemoveCharactersByType 사용
                currentPlayerDeck.RemoveCharactersByType(CharacterType.Spirit);
            }

            // 첫 번째 빈 슬롯에 추가
            int emptySlot = currentPlayerDeck.FindEmptySlot();
            if (emptySlot >= 0)
            {
                currentPlayerDeck.currentFormation[emptySlot] = character;
            }
        
            UpdatePlayerDeck();
        }
    }
    
    public void RemoveFromFormation(int index)
    {
        if(currentPlayerDeck.currentFormation.ContainsKey(index))
        {
            currentPlayerDeck.currentFormation.Remove(index);
            UpdatePlayerDeck();
        }
    }
}