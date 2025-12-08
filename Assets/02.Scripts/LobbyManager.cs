using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using DG.Tweening;
using Systems.Base;

public class LobbyManager : AbstractSingleton<LobbyManager>
{
    [Header("Lobby Objects")]
    public Transform mainCamera;         // 로비에서 쓸 카메라
    public List<RectTransform> lobbyButtons; // 로비 버튼들

    protected override void Awake()
    {
        foreach (var btn in lobbyButtons)
        {
            btn.gameObject.SetActive(false);
        } 

        base.Awake();
    }

    private void Start()
    {
        // 1. 로비 인트로 실행 (페이드 + 카메라)
        // 2. 인트로가 끝나면(onComplete) -> 버튼 애니메이션 실행
        AnimManager.Instance.PlayLobbyIntro(mainCamera, () => 
        {
            AnimManager.Instance.PlaySlideUpSequence(lobbyButtons);
        });
    }
}