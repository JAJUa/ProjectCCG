using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using DG.Tweening;
using Systems.Base;
using TMPro;

public class AnimManager : AbstractSingleton<AnimManager>
{
    protected override void Awake()
    {
        InitFadeImage();
        InitPopup();
        
        base.Awake();
    }

    [Header("UI Reference")]
    public Image fadeImage;
    
    [Header("UI Reference (Popup)")]
    public RectTransform popupPanel;      // 크기가 변할 팝업 패널
    public TextMeshProUGUI popupText;     // 내용이 바뀔 텍스트

    [Header("Animation Settings")]
    public float fadeDuration = 1.5f;
    public float camMoveDuration = 2.0f;
    
    [Header("UI Sequence Settings")]
    public float uiMoveDuration = 0.5f; // UI가 올라오는 시간
    public float uiInterval = 0.1f;     // UI 간의 시차
    public float uiStartOffset = 300f;  // UI가 얼마나 아래에서 시작할지
    
    [Header("Popup Settings")]
    public float popupAnimDuration = 0.5f; // 팝업 열리는/닫히는 시간
    public float popupWidth = 1300f;       // 목표 너비
    
    [Header("Shop Intro Settings (Carriage)")]
    public Transform carriageObj;        // 마차 전체 오브젝트 (부모)
    public List<Transform> wheels;       // 바퀴 6개 (자식들)
    
    public float shopMoveDuration = 2.0f; // 이동 시간
    public float shopOffScreenX = -15f;   // 시작 위치 (왼쪽 화면 밖 X좌표)
    public float shopTargetX = 0f;        // 도착 위치 (화면 중앙 X좌표)
    public int wheelRotations = 3;        // 바퀴 회전 수 (몇 바퀴 돌릴지)

    private void InitFadeImage()
    {
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            Color c = fadeImage.color; c.a = 1f; fadeImage.color = c;
        }
    }
    
    private void InitPopup()
    {
        // 시작 시 팝업 끄고 초기화
        if (popupPanel != null)
        {
            popupPanel.sizeDelta = new Vector2(0, popupPanel.sizeDelta.y); // 너비 0
            popupPanel.gameObject.SetActive(false);
        }
        if (popupText != null)
        {
            popupText.alpha = 0f; // 텍스트 투명
        }
    }

    // =========================================================
    // [연출 1] 로비 입장 시퀀스 (카메라 + 페이드)
    // =========================================================
    public void PlayLobbyIntro(Transform cameraT, System.Action onComplete)
    {
        FadeIn(fadeDuration, () => 
        {
            if (cameraT != null)
            {
                cameraT.DOMoveY(0, camMoveDuration)
                    .SetEase(Ease.InOutQuad)
                    .OnComplete(() => onComplete?.Invoke());
            }
            else onComplete?.Invoke();
        });
    }
    
    // =========================================================
    // [연출 2] 상점 마차 등장 연출
    // =========================================================

    public void PlayShopIntro(System.Action onComplete = null)
    {
        if (carriageObj == null) return;

        // 1. 시작 전 초기화 (위치 및 회전 리셋)
        carriageObj.gameObject.SetActive(true);
        
        // 마차를 왼쪽 화면 밖으로 이동
        Vector3 startPos = carriageObj.localPosition;
        startPos.x = shopOffScreenX;
        carriageObj.localPosition = startPos;

        // 바퀴 회전값 0으로 초기화
        foreach (var wheel in wheels)
        {
            wheel.localRotation = Quaternion.identity;
        }

        // 2. 시퀀스 생성
        Sequence seq = DOTween.Sequence();

        // 3. 마차 이동 애니메이션 (왼쪽 -> 오른쪽)
        // SetEase(Ease.OutQuad) : 도착할 때쯤 천천히 멈춤
        seq.Append(carriageObj.DOLocalMoveX(shopTargetX, shopMoveDuration)
                              .SetEase(Ease.OutQuad));

        // 4. 바퀴 회전 애니메이션 (이동과 동시에 실행 - Join)
        // 오른쪽으로 가니까 바퀴는 시계방향(Z축 음수)으로 회전해야 함
        Vector3 rotEnd = new Vector3(0, 0, -360f * wheelRotations); 

        foreach (var wheel in wheels)
        {
            // Join을 사용하여 마차 이동(Append)과 동시에 실행되게 함
            // RotateMode.FastBeyond360 : 360도 이상 회전할 때 필수 옵션
            seq.Join(wheel.DOLocalRotate(rotEnd, shopMoveDuration, RotateMode.FastBeyond360)
                          .SetEase(Ease.OutQuad)); // 마차 속도와 똑같은 Ease를 써야 자연스러움
        }

        // 5. 완료 콜백
        seq.OnComplete(() => 
        {
            onComplete?.Invoke();
        });
    }

    // =========================================================
    // [연출 2] 범용 UI 슬라이드 업 시퀀스
    // =========================================================
    
    /// <summary>
    /// UI 리스트를 받아 아래에서 위로 순차적으로 등장시키는 함수
    /// </summary>
    /// <param name="uiList">움직일 UI들의 리스트</param>
    public void PlaySlideUpSequence(List<RectTransform> uiList)
    {
        Sequence seq = DOTween.Sequence();

        for (int i = 0; i < uiList.Count; i++)
        {
            int index = i;
            RectTransform ui = uiList[index];

            // 1. 안전장치: 혹시 꺼져있다면 켜기
            ui.gameObject.SetActive(true);

            // 2. 현재 위치(목표 위치) 저장
            // 주의: 이미 아래로 내려가 있는 상태라면 로직이 꼬일 수 있으므로,
            // 이 함수는 '제자리(완성된 위치)'에 있는 UI를 대상으로 실행한다고 가정합니다.
            Vector2 targetPos = ui.anchoredPosition;

            // 3. 시작 위치로 순간이동 (아래로 내리기)
            Vector2 startPos = new Vector2(targetPos.x, targetPos.y - uiStartOffset);
            ui.anchoredPosition = startPos;

            // 4. 시퀀스에 애니메이션 추가 (원래 위치로 복귀)
            seq.Insert(index * uiInterval, 
                ui.DOAnchorPos(targetPos, uiMoveDuration).SetEase(Ease.OutQuad)
            );
        }
    }

    // =========================================================
    // [공용] Fade 함수들 (기존 동일)
    // =========================================================
    public void FadeIn(float duration = 1.0f, System.Action onComplete = null)
    {
        if (fadeImage == null) return;
        fadeImage.gameObject.SetActive(true);
        fadeImage.DOFade(0f, duration).OnComplete(() => {
            fadeImage.gameObject.SetActive(false);
            onComplete?.Invoke();
        });
    }

    public void FadeOut(float duration = 1.0f, System.Action onComplete = null)
    {
        if (fadeImage == null) return;
        fadeImage.gameObject.SetActive(true);
        fadeImage.DOFade(1f, duration).OnComplete(() => {
            onComplete?.Invoke();
        });
    }

    public void FadeInOut(float fadeTime, float waitTime, System.Action onMiddle, System.Action onComplete)
    {
        if (fadeImage == null) return;
        Sequence seq = DOTween.Sequence();
        seq.AppendCallback(() => { fadeImage.gameObject.SetActive(true); Color c = fadeImage.color; c.a = 0f; fadeImage.color = c; });
        seq.Append(fadeImage.DOFade(1f, fadeTime));
        seq.AppendCallback(() => { onMiddle?.Invoke(); });
        seq.AppendInterval(waitTime);
        seq.Append(fadeImage.DOFade(0f, fadeTime));
        seq.OnComplete(() => { fadeImage.gameObject.SetActive(false); onComplete?.Invoke(); });
    }
    
    // =========================================================
    // 팝업 시스템
    // =========================================================

    /// <summary>
    /// 팝업 열기: 패널 확장(0->1300) -> 텍스트 변경 및 페이드 인
    /// </summary>
    public void OpenPopup(string message)
    {
        if (popupPanel == null || popupText == null) return;

        // 1. 초기 상태 설정
        popupPanel.gameObject.SetActive(true);
        popupPanel.sizeDelta = new Vector2(0, popupPanel.sizeDelta.y); // 너비 0에서 시작
        
        popupText.text = message; // 텍스트 변경
        popupText.alpha = 0f;     // 텍스트는 아직 안 보이게

        // 2. 시퀀스 생성
        Sequence seq = DOTween.Sequence();

        // 3. 패널 너비 확장 (0 -> 1300)
        // SetEase(Ease.OutBack)을 쓰면 띠용~ 하고 열리는 느낌, 원치 않으면 OutQuad 추천
        seq.Append(popupPanel.DOSizeDelta(new Vector2(popupWidth, popupPanel.sizeDelta.y), popupAnimDuration)
                             .SetEase(Ease.OutBack)); 

        // 4. 텍스트 페이드 인 (패널 확장이 끝난 뒤 혹은 동시에)
        // Append를 쓰면 패널이 다 커진 뒤 텍스트가 나옴. 
        // Join을 쓰면 패널 커지는 동안 텍스트도 같이 나옴.
        // 요청하신 "변경 후, 페이드 인" 느낌을 살리기 위해 70%쯤 열렸을 때 텍스트 등장 시작
        seq.Insert(popupAnimDuration * 0.7f, popupText.DOFade(1f, 0.3f));
    }

    /// <summary>
    /// 팝업 닫기: 텍스트 페이드 아웃 -> 패널 축소(1300->0)
    /// </summary>
    public void ClosePopup()
    {
        if (popupPanel == null) return;

        Sequence seq = DOTween.Sequence();

        // 1. 텍스트 페이드 아웃 먼저
        if(popupText != null)
        {
            seq.Append(popupText.DOFade(0f, 0.2f));
        }

        // 2. 패널 너비 축소 (현재 크기 -> 0)
        seq.Append(popupPanel.DOSizeDelta(new Vector2(0, popupPanel.sizeDelta.y), popupAnimDuration)
                             .SetEase(Ease.InBack)); // 닫힐 때는 안쪽으로 빨려들어가는 느낌

        // 3. 다 끝나면 비활성화
        seq.OnComplete(() => 
        {
            popupPanel.gameObject.SetActive(false);
        });
    }
}