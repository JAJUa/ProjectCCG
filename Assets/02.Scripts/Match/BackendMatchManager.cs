using UnityEngine;
using BackEnd;
using BackEnd.Tcp;
using LitJson;
using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;

// 레퍼런스의 MatchInfo 클래스 정의
public class MatchInfo
{
    public string title;                // 매칭 명
    public string inDate;               // 매칭 inDate (UUID)
    public MatchType matchType;         // 매치 타입
    public MatchModeType matchModeType; // 매치 모드 타입
    public string headCount;            // 매칭 인원
    public bool isSandBoxEnable;        // 샌드박스 모드 (AI매칭)
}

public class BackendMatchManager : MonoBehaviour
{
    public static BackendMatchManager Instance { get; private set; }

    [Header("Settings")]
    public float matchTimeout = 60f; 

    [Header("Status")]
    public bool isConnectMatchServer = false;
    public bool isConnectInGameServer = false;
    public bool isJoinGameRoom = false;
    
    public bool isMyTurnToHost = false; 
    public bool isAIPlay = false;       

    private Coroutine matchTimerCoroutine;
    private int currentRandomSeed;

    public List<MatchInfo> matchInfos { get; private set; } = new List<MatchInfo>();
    
    // ★ [추가] 접속한 유저들의 정보를 관리하는 딕셔너리
    public Dictionary<SessionId, MatchUserGameRecord> gameRecords = new Dictionary<SessionId, MatchUserGameRecord>();

    private string inGameRoomToken = string.Empty;
    private int _lastSelectedMatchIndex = 0;
    
    public SessionId opponentSessionId = SessionId.None;
    public bool isOpponentReady = false;
    public MatchResultData opponentResult = null;

    void Awake()
    {
        if (Instance != null) Destroy(Instance);
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void Init()
    {
        MatchMakingHandler();
        GameHandler();
        ExceptionHandler();
    }

    void Update()
    {
        // 폴링은 항상 호출 (연결 끊김 감지 등을 위해)
        Backend.Match.Poll();
    }

    // ============================================
    // 0. 매칭 리스트 가져오기
    // ============================================
    public void GetMatchList(Action<bool, string> func)
    {
        matchInfos.Clear();

        Backend.Match.GetMatchList(callback =>
        {
            if (!callback.IsSuccess())
            {
                Debug.LogError("매칭카드 리스트 불러오기 실패\n" + callback);
                func?.Invoke(false, "매칭 리스트 로드 실패");
                return;
            }

            foreach (LitJson.JsonData row in callback.Rows())
            {
                MatchInfo matchInfo = new MatchInfo();
                matchInfo.title = row["matchTitle"]["S"].ToString();
                matchInfo.inDate = row["inDate"]["S"].ToString();
                matchInfo.headCount = row["matchHeadCount"]["N"].ToString();
                matchInfo.isSandBoxEnable = row["enable_sandbox"]["BOOL"].ToString().Equals("True");

                foreach (MatchType type in Enum.GetValues(typeof(MatchType)))
                {
                    if (type.ToString().ToLower().Equals(row["matchType"]["S"].ToString().ToLower()))
                    {
                        matchInfo.matchType = type;
                    }
                }

                foreach (MatchModeType type in Enum.GetValues(typeof(MatchModeType)))
                {
                    if (type.ToString().ToLower().Equals(row["matchModeType"]["S"].ToString().ToLower()))
                    {
                        matchInfo.matchModeType = type;
                    }
                }

                matchInfos.Add(matchInfo);
            }
            Debug.Log("매칭카드 리스트 불러오기 성공 : " + matchInfos.Count);
            func?.Invoke(true, string.Empty);
        });
    }

    // ============================================
    // 1. 매칭 시작
    // ============================================
    public void RequestMatch(int index = 0)
    {
        Debug.Log("매칭 요청 중...");
        isAIPlay = false;
        _lastSelectedMatchIndex = index;
        
        if (matchInfos == null || matchInfos.Count <= index)
        {
            Debug.LogError("매칭 정보가 없습니다. GetMatchList를 먼저 호출해주세요.");
            return;
        }

        if (!isConnectMatchServer)
        {
            JoinMatchServer();
            return;
        }
        
        // [수정] 대기방 생성 요청 (이미 방에 있다면 생성하지 않고 바로 매칭 시도)
        Debug.Log("매칭 대기방 생성 요청...");
        Backend.Match.CreateMatchRoom();

        // 인게임 서버 초기화
        isConnectInGameServer = false;
        
        // 만약 인게임 서버에 접속되어 있다면 종료
        if (isConnectInGameServer)
        {
            Backend.Match.LeaveGameServer();
        }
    }

    private void JoinMatchServer()
    {
        ErrorInfo errorInfo;
        if (Backend.Match.JoinMatchMakingServer(out errorInfo))
        {
            Debug.Log("매칭 서버 접속 시도...");
        }
        else
        {
            Debug.LogError($"매칭 서버 접속 실패: {errorInfo}");
        }
    }
    
    public void CancelRegistMatchMaking()
    {
        Debug.Log("매칭 취소 프로세스 시작");
        
        // 매칭 신청 취소
        Backend.Match.CancelMatchMaking();
        // 대기방 나가기 (방장은 방을 폭파하게 됨)
        Backend.Match.LeaveMatchRoom();
        
        // 3. 매칭 서버 접속 종료
        // 이걸 호출해야 SDK 내부 상태가 'Disconnected'가 되어, 다음 접속 시도가 가능해짐
        Backend.Match.LeaveMatchMakingServer();
        
        // 4. 상태 플래그 초기화
        isConnectMatchServer = false;
        isJoinGameRoom = false;
    }

    // ============================================
    // 2. 이벤트 핸들러 설정
    // ============================================
    
    private void MatchMakingHandler()
    {
        // 1. 매칭 서버 접속 결과
        Backend.Match.OnJoinMatchMakingServer += (args) => {
            if (args.ErrInfo.Category == ErrorCode.Success)
            {
                Debug.Log("매칭 서버 접속 성공!");
                isConnectMatchServer = true;
                
                Debug.Log("접속 완료되어 매칭을 재신청합니다.");
                RequestMatch(_lastSelectedMatchIndex);
            }
            else
            {
                Debug.LogError($"매칭 서버 접속 실패: {args.ErrInfo}");
                isConnectMatchServer = false;
            }
        };
        
        // 2. 대기방 생성 결과
        Backend.Match.OnMatchMakingRoomCreate += (args) => {
            // 성공했거나, 이미 방에 들어가 있는 경우(InvalidRoom 등) 매칭 신청 진행
            if (args.ErrInfo == ErrorCode.Success)
            {
                Debug.Log("대기방 생성 성공! -> 실제 매칭을 신청합니다.");
                RealRequestMatchMaking();
            }
            else
            {
                // [수정] 에러 로그는 찍되, 특정 에러(이미 방에 있음)는 허용하여 진행
                Debug.LogWarning($"대기방 생성 결과: {args.ErrInfo} ({args.ErrInfo})");
                
                // 이미 방에 참가중인 경우 바로 매칭 신청
                if(args.ErrInfo == ErrorCode.Match_Making_InvalidRoom || 
                   args.ErrInfo == ErrorCode.InvalidOperation) 
                {
                    Debug.Log("이미 대기방에 존재하므로 바로 매칭을 신청합니다.");
                    RealRequestMatchMaking();
                }
            }
        };

        // 3. 매칭 신청 결과
        Backend.Match.OnMatchMakingResponse += (args) => {
            switch (args.ErrInfo)
            {
                case ErrorCode.Success:
                    Debug.Log($"매칭 성공: {args.Reason}");
                    ProcessMatchSuccess(args); 
                    break;
                    
                case ErrorCode.Match_InProgress:
                    // 정상적인 대기열 등록 상태
                    Debug.Log("매칭 대기열에 등록되었습니다.");
                    break;
                
                case ErrorCode.Match_MatchMakingCanceled:
                    Debug.Log("매칭 신청이 취소되었습니다.");
                    break;
                    
                default:
                    // "InvalidOperation - You are not joined room" 에러가 여기서 잡힘
                    // 하지만 위에서 CreateMatchRoom 처리를 했으므로 이 에러가 지속되면 안 됨.
                    // 만약 샌드박스 모드 등이 꼬여서 발생하면 다시 방 생성을 시도해볼 수도 있음.
                    Debug.LogError($"매칭 신청 실패: {args.ErrInfo} - {args.Reason}");
                    
                    /*
                    // [추가] 방이 없다는 에러가 명확하면 다시 방 생성 시도 (재귀 방지 주의)
                    if (args.ErrInfo("not joined room"))
                    {
                        Debug.Log("방이 없어서 재생성 시도...");
                        Backend.Match.CreateMatchRoom();
                    }*/
                    break;
            }
        };
    }
    
    private void RealRequestMatchMaking()
    {
        var info = matchInfos[_lastSelectedMatchIndex];
        Debug.Log($"서버로 매칭 신청 전송: {info.title}");
        Backend.Match.RequestMatchMaking(info.matchType, info.matchModeType, info.inDate);
    }

    private void GameHandler()
    {
        // 1. 인게임 서버 접속 결과
        Backend.Match.OnSessionJoinInServer += (args) => {
            Debug.Log($"인게임 서버 접속 결과: {args.ErrInfo.Category}");
            
            if (args.ErrInfo.Category == ErrorCode.Success)
            {
                Debug.Log("인게임 서버 접속 성공, 룸 입장 시도...");
                if (!string.IsNullOrEmpty(inGameRoomToken))
                {
                    AccessInGameRoom(inGameRoomToken);
                }
            }
            else
            {
                Debug.LogError("인게임 서버 접속 실패");
                isConnectInGameServer = false;
            }
        };
        
        // 2. 나보다 먼저 들어와 있는 유저 리스트 수신
        Backend.Match.OnSessionListInServer += (args) => {
            foreach (var record in args.GameRecords)
            {
                if (!gameRecords.ContainsKey(record.m_sessionId))
                {
                    gameRecords.Add(record.m_sessionId, record);
                }
            }
        };

        // 3. 인게임 룸 입장 결과
        Backend.Match.OnMatchInGameAccess += (args) => {
            Debug.Log($"인게임 룸 입장 완료. Err: {args.ErrInfo}");
            
            if (args.ErrInfo == ErrorCode.Success)
            {
                isJoinGameRoom = true;
                
                // 유저 정보 저장
                if (!gameRecords.ContainsKey(args.GameRecord.m_sessionId))
                {
                    gameRecords.Add(args.GameRecord.m_sessionId, args.GameRecord);
                }

                // AI전이면 바로 시작
                if (isAIPlay)
                {
                    isMyTurnToHost = true;
                    InitializeGame();
                }
            }
        };

        // 4. 데이터 수신
        Backend.Match.OnMatchRelay += (args) => {
            if (args.From.SessionId == Backend.Match.GetMySessionId()) return;
            //opponentSessionId = args.From.SessionId; 
            ProcessReceivedData(args.BinaryUserData);
        };
        
        // 5. 게임 시작
        Backend.Match.OnMatchInGameStart += () => {
             Debug.Log("서버로부터 게임 시작 신호 수신");
             
             if (!isAIPlay)
             {
                 // 방장 판별 (세션 ID 정렬 후 가장 빠른 사람이 방장)
                 isMyTurnToHost = IsSuperGamerLogic();
                 InitializeGame();
             }
        };
    }
    
    // 방장 판별 로직
    private bool IsSuperGamerLogic()
    {
        // 1. SDK 제공 함수 시도
        if (Backend.Match.IsSuperGamer()) return true;

        // 2. 수동 판별 (세션 ID가 가장 낮은(빠른) 사람이 방장)
        List<SessionId> sessions = new List<SessionId>(gameRecords.Keys);
        sessions.Sort(); // 오름차순 정렬

        if (sessions.Count > 0 && sessions[0] == Backend.Match.GetMySessionId())
        {
            return true;
        }
        return false;
    }
    
    private void ExceptionHandler()
    {
        Backend.Match.OnException += (e) => {
            Debug.LogError($"매칭 시스템 예외 발생: {e}");
        };
    }

    // ============================================
    // 3. 인게임 접속 프로세스
    // ============================================

    private void ProcessMatchSuccess(MatchMakingResponseEventArgs args)
    {
        ErrorInfo errorInfo;
        
        inGameRoomToken = args.RoomInfo.m_inGameRoomToken;
        isAIPlay = args.RoomInfo.m_enableSandbox;

        Debug.Log($"인게임 서버 접속 시도: {args.RoomInfo.m_inGameServerEndPoint.m_address}:{args.RoomInfo.m_inGameServerEndPoint.m_port}");

        if (!Backend.Match.JoinGameServer(args.RoomInfo.m_inGameServerEndPoint.m_address, args.RoomInfo.m_inGameServerEndPoint.m_port, false, out errorInfo))
        {
            Debug.LogError($"인게임 서버 접속 요청 실패: {errorInfo}");
        }
        else
        {
            isConnectInGameServer = true;
            isJoinGameRoom = false;
        }
    }

    private void AccessInGameRoom(string roomToken)
    {
        Backend.Match.JoinGameRoom(roomToken);
    }

    // ============================================
    // 4. 게임 초기화 및 시드 공유
    // ============================================
    private void InitializeGame()
    {
        if (isMyTurnToHost)
        {
            currentRandomSeed = System.Environment.TickCount;
            
            string myName = Backend.UserNickName;
            string opponentName = "AI_Player";
            
            if (!isAIPlay)
            {
                foreach (var record in gameRecords.Values)
                {
                    // 내 세션이 아니면 상대방임
                    if (record.m_sessionId != Backend.Match.GetMySessionId())
                    {
                        opponentName = record.m_nickname;
                        break;
                    }
                }
            }

            GameStartData startData = new GameStartData
            {
                randomSeed = currentRandomSeed,
                p1Name = myName,
                p2Name = opponentName
            };

            Debug.Log($"[Host] 게임 초기화. 나: {myName}, 상대: {opponentName}, 시드: {currentRandomSeed}");

            if (!isAIPlay)
            {
                SendData(PacketType.GameStart, JsonUtility.ToJson(startData));
            }
            
            StartCoroutine(StartGameRoutine(startData));
        }
    }

    // ============================================
    // 5. 데이터 송수신 처리
    // ============================================
    
    public void SendData(PacketType type, string jsonString)
    {
        MatchPacket packet = new MatchPacket { type = type, jsonData = jsonString };
        string wrapperJson = JsonUtility.ToJson(packet);
        byte[] data = System.Text.Encoding.UTF8.GetBytes(wrapperJson);

        if (isAIPlay)
        {
            StartCoroutine(SimulateAIResponse(type, jsonString));
        }
        else
        {
            Backend.Match.SendDataToInGameRoom(data);
        }
    }

    private void ProcessReceivedData(byte[] data)
    {
        string jsonStr = System.Text.Encoding.UTF8.GetString(data);
        MatchPacket packet = JsonUtility.FromJson<MatchPacket>(jsonStr);

        switch (packet.type)
        {
            case PacketType.GameStart:
                var startData = JsonUtility.FromJson<GameStartData>(packet.jsonData);
                StartCoroutine(StartGameRoutine(startData));
                break;

            case PacketType.Ready:
                isOpponentReady = true;
                BackendGameManager.Instance.CheckAllPlayersReady();
                break;

            case PacketType.DeckInfo:
                var deckData = JsonUtility.FromJson<NetworkDeckData>(packet.jsonData);
                BackendGameManager.Instance.OnOpponentDeckReceived(deckData);
                break;

            case PacketType.BattleResult:
                var resultData = JsonUtility.FromJson<MatchResultData>(packet.jsonData);
                BackendGameManager.Instance.OnOpponentResultReceived(resultData);
                break;
        }
    }

    private IEnumerator StartGameRoutine(GameStartData data)
    {
        Debug.Log($"게임 시작! Seed: {data.randomSeed}");
        yield return null; // 1프레임만 대기 (안전장치)
        BackendGameManager.Instance.StartGame(data.p1Name, data.p2Name, data.randomSeed);
    }

    // ============================================
    // 6. AI 시뮬레이션
    // ============================================
    private IEnumerator SimulateAIResponse(PacketType type, string myJsonData)
    {
        yield return new WaitForSeconds(0.5f);

        switch (type)
        {
            case PacketType.Ready:
                isOpponentReady = true;
                BackendGameManager.Instance.CheckAllPlayersReady();
                break;

            case PacketType.DeckInfo:
                var aiDeck = BackendGameManager.Instance.CreateAIDeckNetworkData();
                BackendGameManager.Instance.OnOpponentDeckReceived(aiDeck);
                break;

            case PacketType.BattleResult:
                var myResult = JsonUtility.FromJson<MatchResultData>(myJsonData);
                var aiResult = new MatchResultData
                {
                    isWin = !myResult.isWin,
                    damageDealt = myResult.isWin ? 0 : 10
                };
                BackendGameManager.Instance.OnOpponentResultReceived(aiResult);
                break;
        }
    }
}