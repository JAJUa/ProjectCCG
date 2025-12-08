using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class GameUIManager : MonoBehaviour
{
    [Header("로비 UI")]
    public GameObject lobbyPanel;
    public Button startMatchButton;
    public TextMeshProUGUI startMatchButtonText;
    public Text playerGoldText;
    public Text playerHealthText;
    public Text playerRoundText;

    [Header("상점 UI")]
    public ShopVisualManager shopVisualManager; // TODO: 밑에들 싹 다 지우기.
    public GameObject shopPanel;
    public GameObject shopWorld;
    public Button refreshShopButton;
    public Button startBattleButton;
    public Text shopGoldText;

    [Header("전투 UI")]
    public GameObject battlePanel;
    public GameObject battleWorld;
    public Text battleLogText;
    public ScrollRect battleLogScrollRect;

    [Header("결과 UI")]
    public GameObject resultPanel;
    public Text resultText;
    public Button nextRoundButton;
    public Button returnToLobbyButton;
    
    [Header("그래픽 배경")]
    public GameObject LobbyGraphic;
    public GameObject BattleGraphic;

    // 매니저 참조
    private BackendGameManager gameManager;
    private ShopSystem shopSystem;
    
    // 매칭 타이머 코루틴
    private Coroutine matchingTimerCoroutine;

    void Start()
    {
        // 매니저 참조 (나중에 최적화)
        gameManager = BackendGameManager.Instance;
        shopSystem = GetComponent<ShopSystem>();

        // 버튼 이벤트 연결
        startMatchButton.onClick.AddListener(OnStartMatchClicked);
        refreshShopButton.onClick.AddListener(OnRefreshShopClicked);
        startBattleButton.onClick.AddListener(OnStartBattleClicked);
        nextRoundButton.onClick.AddListener(OnNextRoundClicked);
        returnToLobbyButton.onClick.AddListener(OnReturnToLobbyClicked);

        // 게임 이벤트 구독
        if (gameManager != null)
        {
            gameManager.OnMatchFound += OnMatchFound;
            gameManager.OnShopPhaseStart += OnShopPhaseStartWithFade;
            gameManager.OnBattleStart += OnBattleStartWithFade;
            gameManager.OnBattleEnd += OnBattleEnd;
        }

        // 초기 화면 설정
        ShowLobby();
        
        if (startMatchButtonText != null) startMatchButtonText.text = "<bounce>전투</bounce>";
    }

    void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.OnMatchFound -= OnMatchFound;
            gameManager.OnShopPhaseStart -= OnShopPhaseStart;
            gameManager.OnBattleEnd -= OnBattleEnd;
        }
    }

    void Update()
    {
        // 실시간 정보 업데이트
        UpdatePlayerInfo(); // 나중에 무조건 최적화 필요.
    }

    // ============================================
    // 화면 전환
    // ============================================

    private void ShowLobby()
    {
        lobbyPanel.SetActive(true);
        shopPanel.SetActive(false);
        battlePanel.SetActive(false);
        resultPanel.SetActive(false);
        
        shopWorld.SetActive(false);
        battleWorld.SetActive(false);
    }

    private void ShowShop()
    {
        lobbyPanel.SetActive(false);
        shopPanel.SetActive(true);
        battlePanel.SetActive(false);
        resultPanel.SetActive(false);
        
        shopWorld.SetActive(true);
        battleWorld.SetActive(false);
        
        AnimManager.Instance.PlayShopIntro(); // 여기서 관리하는 게 맞을까?
    }

    private void ShowBattle()
    {
        lobbyPanel.SetActive(false);
        shopPanel.SetActive(false);
        battlePanel.SetActive(true);
        resultPanel.SetActive(false);
        
        battleWorld.SetActive(true);
        shopWorld.SetActive(false);
    }

    private void ShowResult(BattleResult result)
    {
        resultPanel.SetActive(true);

        string resultMessage = result.isWin ? "승리!" : "패배...";
        resultMessage += $"\n데미지: {result.damageDealt}";
        resultMessage += $"\n획득 골드: {result.goldEarned}";
        resultMessage += $"\n\n현재 체력: {gameManager.currentPlayerDeck.health}";

        resultText.text = resultMessage;
    }

    // ============================================
    // 플레이어 정보 업데이트
    // ============================================

    private void UpdatePlayerInfo()
    {
        if (gameManager == null || gameManager.currentPlayerDeck == null) return;

        playerGoldText.text = $"골드: {gameManager.currentPlayerDeck.gold}";
        playerHealthText.text = $"체력: {gameManager.currentPlayerDeck.health}";
        playerRoundText.text = $"라운드: {gameManager.currentPlayerDeck.round}";

        shopGoldText.text = $"골드: {gameManager.currentPlayerDeck.gold}";
    }

    // ============================================
    // 로비 UI
    // ============================================

    private void OnStartMatchClicked()
    {
        // 매칭 중이면 취소, 아니면 시작
        if (gameManager.isMatching)
        {
            // [취소 로직]
            Debug.Log("매칭 취소 요청");
            gameManager.CancelMatchmaking(); // 매니저에 취소 함수 필요 (혹은 BackendMatchManager 호출)
            
            // UI 원복
            StopMatchingUI();
        }
        else
        {
            // [시작 로직]
            Debug.Log("매칭 시작!");
            gameManager.StartMatchmaking();
            
            // UI 변경 (취소 버튼으로)
            if (startMatchButtonText != null) startMatchButtonText.text = "<bounce>취소</bounce>";
            
            // 팝업 열기 및 타이머 시작
            AnimManager.Instance.OpenPopup("게임 찾는 중...");
            if (matchingTimerCoroutine != null) StopCoroutine(matchingTimerCoroutine);
            matchingTimerCoroutine = StartCoroutine(MatchingTimerRoutine());
        }
    }
    
    private IEnumerator MatchingTimerRoutine()
    {
        float timer = 0f;
        while (true)
        {
            timer += Time.deltaTime;
            // 텍스트 업데이트 (소수점 버림, 노란색 강조)
            string timeStr = $"{(int)timer}";
            string msg = $"게임 찾는 중 <color=yellow>{timeStr}초</color>";
            
            // TODO: AnimManager에 UpdatePopupText 함수를 추가 나중에
            if (AnimManager.Instance.popupText != null)
            {
                AnimManager.Instance.popupText.text = msg;
            }
            
            yield return null;
        }
    }

    private void StopMatchingUI()
    {
        if (matchingTimerCoroutine != null) StopCoroutine(matchingTimerCoroutine);
        AnimManager.Instance.ClosePopup();
        if (startMatchButtonText != null) startMatchButtonText.text = "<bounce>전투</bounce>";
    }

    private void OnMatchFound(bool success)
    {
        if (success)
        {
            Debug.Log("매칭 성공!");
            
            // 1. 타이머 중지 및 텍스트 변경
            if (matchingTimerCoroutine != null) StopCoroutine(matchingTimerCoroutine);
            if (AnimManager.Instance.popupText != null)
            {
                AnimManager.Instance.popupText.text = "<color=green>매칭 완료!</color>";
            }
            
            gameManager.StartShopPhase();
        }
        else
        {
            Debug.Log("매칭 실패");
            StopMatchingUI(); // 실패 시 UI 초기화
        }
    }
    
    private IEnumerator MatchFoundSequence()
    {
        // "매칭 완료!" 메시지를 1초간 보여줌
        yield return new WaitForSeconds(1f);
        
        // 팝업 닫기
        AnimManager.Instance.ClosePopup();
        
        if (startMatchButtonText != null) startMatchButtonText.text = "<bounce>전투</bounce>";
    }
    
    // 상점 단계 시작 시 페이드 효과 적용
    private void OnShopPhaseStartWithFade()
    {
        // 팝업이 켜져있다면 닫기 (매칭 성공 직후 상황)
        if(AnimManager.Instance.popupPanel.gameObject.activeSelf)
            AnimManager.Instance.ClosePopup();

        AnimManager.Instance.FadeInOut(0.5f, 0.2f, 
            () => {
                if (LobbyGraphic.activeSelf)
                {
                    LobbyGraphic.SetActive(false);
                    BattleGraphic.SetActive(true);
                }
                // 페이드가 완전히 어두워졌을 때(Middle) 화면 전환
                ShowShop();
            }, 
            null // 완료 시 할 일 없음
        );
    }

    // 배틀 단계 시작 시 페이드 효과 적용
    private void OnBattleStartWithFade()
    {
        AnimManager.Instance.FadeInOut(0.5f, 0.2f, 
            () => {
                // 게임 시작 시, 배틀 배경으로 전환
                // 페이드가 완전히 어두워졌을 때(Middle) 화면 전환
                ShowBattle();
            }, 
            null
        );
    }

    // ============================================
    // 상점 UI
    // ============================================

    private void OnShopPhaseStart()
    {
        ShowShop();
    }

    /*private void UpdateShopUI()
    {
        // 기존 카드 UI 제거
        foreach (var card in currentShopCards)
        {
            Destroy(card);
        }
        currentShopCards.Clear();

        ShopData shop = shopSystem.GetCurrentShop();
        if (shop == null) return;

        // 상점 카드 생성
        for (int i = 0; i < shop.availableCharacters.Count; i++)
        {
            CharacterInstance character = shop.availableCharacters[i];
            GameObject cardObj = Instantiate(cardPrefab, shopCardContainer);

            // 카드 정보 표시
            Text cardText = cardObj.GetComponentInChildren<Text>();
            if (cardText != null)
            {
                cardText.text = $"{character.name}\n" +
                              $"공격: {character.baseAttack} 체력: {character.baseHealth} 속도: {character.baseSpeed}\n" +
                              $"비용: {character.buyCost}G";
            }

            // 구매 버튼
            Button buyButton = cardObj.GetComponentInChildren<Button>();
            if (buyButton != null)
            {
                int index = i; // 클로저 문제 방지
                buyButton.onClick.AddListener(() => OnBuyCharacterClicked(index));
            }

            currentShopCards.Add(cardObj);
        }

        // 신령 카드 (2라운드 이후)
        if (shop.availableSpirit != null)
        {
            // TODO:신령 카드 UI 생성 (별도 위치에)
            // ...
        }
    }

    private void OnBuyCharacterClicked(int slotIndex)
    {
        if (shopSystem.BuyCharacter(slotIndex))
        {
            Debug.Log("캐릭터 구매 성공!");
            UpdateShopUI();
            UpdateFormationUI();
        }
    }*/

    private void OnRefreshShopClicked()
    {
        if (shopSystem.RefreshShop())
        {
            //UpdateShopUI();
            shopVisualManager?.Initialize();
        }
    }

    // ============================================
    // 덱 편성 UI
    // ============================================

    /*
    private void UpdateFormationUI()
    {
        // 기존 슬롯 제거
        foreach (var slot in currentFormationSlots)
        {
            Destroy(slot);
        }
        currentFormationSlots.Clear();

        // 편성 슬롯 생성 (최대 6개)
        for (int i = 0; i < gameManager.config.maxFormationSlots; i++)
        {
            GameObject slotObj = Instantiate(formationSlotPrefab, formationContainer);

            if (i < gameManager.currentPlayerDeck.currentFormation.Count)
            {
                CharacterInstance character = gameManager.currentPlayerDeck.currentFormation[i];

                Text slotText = slotObj.GetComponentInChildren<Text>();
                if (slotText != null)
                {
                    slotText.text = $"{character.name}\n" +
                                   $"ATK: {character.currentAttack} HP: {character.currentHealth} SPD: {character.currentSpeed}";
                }

                // 제거 버튼
                Button removeButton = slotObj.GetComponentInChildren<Button>();
                if (removeButton != null)
                {
                    int index = i;
                    removeButton.onClick.AddListener(() => OnRemoveFromFormationClicked(index));
                }
            }
            else
            {
                // 빈 슬롯
                Text slotText = slotObj.GetComponentInChildren<Text>();
                if (slotText != null)
                {
                    slotText.text = "빈 슬롯";
                }
            }

            currentFormationSlots.Add(slotObj);
        }

        // 소유 캐릭터 목록 (간단 버전)
        int formationCount = gameManager.currentPlayerDeck.currentFormation.Count;
        int ownedCount = gameManager.currentPlayerDeck.ownedCharacters.Count;
        formationInfoText.text = $"편성: {formationCount}/{gameManager.config.maxFormationSlots}\n보유: {ownedCount}";
    }

    private void OnRemoveFromFormationClicked(int index)
    {
        gameManager.RemoveFromFormation(index);
        UpdateFormationUI();
    }*/

    private void OnStartBattleClicked()
    {
        if (gameManager.currentPlayerDeck.currentFormation.Count == 0)
        {
            Debug.Log("캐릭터를 배치해주세요!");
            return;
        }

        BackendGameManager.Instance.ToggleReadyState();
        //ShowBattle();
    }

    // ============================================
    // 전투 UI
    // ============================================

    private void UpdateBattleUI()
    {
        /*
        // [추가] 데이터 유효성 검사 (Null 체크)
        if (gameManager == null || gameManager.currentMatch == null) return;
        
        if (gameManager.currentMatch.player1Deck == null || 
            gameManager.currentMatch.player1Deck.currentFormation == null)
        {
            Debug.LogWarning("Player 1 덱 정보가 없어 UI를 갱신할 수 없습니다.");
            return;
        }

        if (gameManager.currentMatch.player2Deck == null || 
            gameManager.currentMatch.player2Deck.currentFormation == null)
        {
            Debug.LogWarning("Player 2 덱 정보가 없어 UI를 갱신할 수 없습니다.");
            return;
        }
        
        // 기존 유닛 제거
        foreach (var unit in currentBattleUnits)
        {
            Destroy(unit);
        }
        currentBattleUnits.Clear();

        // 플레이어 팀
        foreach (var character in gameManager.currentMatch.player1Deck.currentFormation)
        {
            GameObject unitObj = Instantiate(battleUnitPrefab, playerBattleContainer);

            Text unitText = unitObj.GetComponentInChildren<Text>();
            if (unitText != null)
            {
                unitText.text = $"{character.name}\nHP: {character.currentHealth}";
            }

            currentBattleUnits.Add(unitObj);
        }

        // 적 팀
        foreach (var character in gameManager.currentMatch.player2Deck.currentFormation)
        {
            GameObject unitObj = Instantiate(battleUnitPrefab, enemyBattleContainer);

            Text unitText = unitObj.GetComponentInChildren<Text>();
            if (unitText != null)
            {
                unitText.text = $"{character.name}\nHP: {character.currentHealth}";
            }

            currentBattleUnits.Add(unitObj);
        }

        battleLogText.text = "전투 시작!";*/
    }

    public void AddBattleLog(string message)
    {
        battleLogText.text += "\n" + message;

        // 스크롤을 아래로
        Canvas.ForceUpdateCanvases();
        battleLogScrollRect.verticalNormalizedPosition = 0f;
    }

    // ============================================
    // 결과 UI
    // ============================================

    private void OnBattleEnd(BattleResult result)
    {
        ShowResult(result);
    }

    private void OnNextRoundClicked()
    {
        resultPanel.SetActive(false);
        ShowShop();
    }

    private void OnReturnToLobbyClicked()
    {
        gameManager.currentMatch = null;
        ShowLobby();
        startMatchButton.interactable = true;
    }

    // ============================================
    // 카드 상세 정보 (추가 기능)
    // ============================================

    public void ShowCharacterDetail(CharacterInstance character)
    {
        // 캐릭터 상세 정보 팝업 표시
        string detail = $"이름: {character.name}\n" +
                       $"타입: {character.type}\n" +
                       $"진화: {character.evolutionType}\n" +
                       $"공격력: {character.currentAttack}\n" +
                       $"체력: {character.currentHealth}\n" +
                       $"속도: {character.currentSpeed}\n" +
                       $"스킬: {character.skillDescription}\n";

        if (character.elements.Count > 0)
        {
            detail += $"속성: {string.Join(", ", character.elements)}";
        }

        Debug.Log(detail);
        // 실제로는 팝업 UI에 표시
    }
}