using UnityEngine;
using DG.Tweening;
using Systems.Managers;

/// <summary>
/// 배틀 캐릭터 Sprite (Pooling 사용)
/// </summary>
public class BattleCharacterSprite : MonoBehaviour, IPoolable
{
    [Header("Components")]
    public SpriteRenderer spriteRenderer;
    public Animator animator; // ✅ 추가: 애니메이터 참조
    
    [Header("Settings")]
    public bool isPlayerSide = true;
    
    // 데이터
    private CharacterInstance characterData;
    private int gridPosition = 0;
    private string poolTag;

    // 애니메이션 해시 (최적화)
    private static readonly int HashAttack = Animator.StringToHash("Attack");
    private static readonly int HashHit = Animator.StringToHash("Hit");
    private static readonly int HashDie = Animator.StringToHash("Die");

    void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }
    }
    
    // ============================================
    // 초기화
    // ============================================

    public void OnObjectSpawn()
    {
        spriteRenderer.color = Color.white;
        spriteRenderer.DOKill();
        transform.DOKill();
        transform.localScale = Vector3.one;
        gameObject.SetActive(true);
        
        // 애니메이터 초기화
        if(animator != null) animator.enabled = false;
    }

    public void Initialize(CharacterInstance data, bool isPlayer, int position, string tag)
    {
        characterData = data;
        isPlayerSide = isPlayer;
        gridPosition = position;
        poolTag = tag;
        
        // 1. 기본 스프라이트 설정 (애니메이션 없는 경우 대비)
        if (characterData.dataSource != null && characterData.dataSource.resources.characterSprite != null)
        {
            spriteRenderer.sprite = characterData.dataSource.resources.characterSprite;
        }
        
        // 2. 애니메이터 컨트롤러 연동
        if (characterData.dataSource != null && characterData.dataSource.resources.animatorController != null)
        {
            animator.runtimeAnimatorController = characterData.dataSource.resources.animatorController;
            animator.enabled = true;
        }
        else
        {
            // 애니메이터가 없으면 컴포넌트 끄기 (성능 절약 및 스프라이트 고정)
            animator.enabled = false;
        }
        
        spriteRenderer.flipX = !isPlayerSide;
        spriteRenderer.color = Color.white;
        
        Debug.Log($"[BattleSprite] {characterData.name} 초기화 (Anim: {animator.enabled})");
    }

    // ============================================
    // 위치 업데이트
    // ============================================
    
    public void SetGridPosition(int position)
    {
        gridPosition = position;
    }
    
    public void MoveTo(Vector3 targetPosition, float duration = 0.3f)
    {
        transform.DOMove(targetPosition, duration).SetEase(Ease.OutQuad);
    }
    
    public void MoveToImmediate(Vector3 targetPosition)
    {
        transform.position = targetPosition;
    }

    // ============================================
    // 애니메이션
    // ============================================
    
    public void PlayAttackAnimation()
    {
        // 1. Animator 기반 공격 (있다면 실행)
        if (animator.enabled)
        {
            //animator.SetTrigger(HashAttack);
        }

        // 2. DOTween 기반 이동 (기존 로직 유지 - 타격감 보완)
        Vector3 originalPos = transform.position;
        Vector3 attackPos = originalPos + (isPlayerSide ? Vector3.left : Vector3.right) * 0.5f;
        
        Sequence attackSeq = DOTween.Sequence();
        attackSeq.Append(transform.DOMove(attackPos, 0.1f));
        attackSeq.Append(transform.DOMove(originalPos, 0.1f));
    }
    
    public void PlayHitAnimation()
    {
        // 1. Animator 피격
        if (animator.enabled)
        {
            //animator.SetTrigger(HashHit);
        }

        // 2. DOTween 흔들림 (기존 로직 유지)
        transform.DOShakePosition(0.3f, strength: 0.3f, vibrato: 10);
    }
    
    public void PlayDeathAnimation(System.Action onComplete = null)
    {
        // 1. Animator 사망
        if (animator.enabled)
        {
            //animator.SetTrigger(HashDie);
            // 애니메이터에 Die 모션이 있다면 여기서 멈추지 않고 계속 재생되거나 마지막 프레임 고정
        }

        // 2. DOTween 페이드 아웃 (기존 로직 유지)
        Sequence deathSeq = DOTween.Sequence();
        
        // 페이드 아웃
        deathSeq.Append(spriteRenderer.DOFade(0f, 0.5f));
        
        // 크기 축소
        deathSeq.Join(transform.DOScale(Vector3.zero, 0.5f));
        
        // 완료 후 콜백
        deathSeq.OnComplete(() =>
        {
            onComplete?.Invoke();
            gameObject.SetActive(false);
        });
    }

    // ============================================
    // 상태 표시
    // ============================================
    
    public void SetAlpha(float alpha)
    {
        Color c = spriteRenderer.color;
        c.a = alpha;
        spriteRenderer.color = c;
    }
    
    public void SetColor(Color color)
    {
        spriteRenderer.color = color;
    }
    
    public void FlashColor(Color color, float duration = 0.2f)
    {
        // 색상 플래시 효과
        Color originalColor = spriteRenderer.color;
        
        Sequence flashSeq = DOTween.Sequence();
        flashSeq.Append(spriteRenderer.DOColor(color, duration * 0.5f));
        flashSeq.Append(spriteRenderer.DOColor(originalColor, duration * 0.5f));
    }

    public void ReturnToPool()
    {
        DOTween.Kill(transform);
        DOTween.Kill(spriteRenderer);
        
        if (!string.IsNullOrEmpty(poolTag))
        {
            PoolingManager.Instance.ReturnToPool(poolTag, gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public CharacterInstance GetCharacterData() => characterData;
    public int GetGridPosition() => gridPosition;
    public bool IsPlayerSide() => isPlayerSide;

    void OnDestroy()
    {
        DOTween.Kill(transform);
        DOTween.Kill(spriteRenderer);
    }
}