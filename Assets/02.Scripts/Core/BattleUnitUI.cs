using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// ============================================
// 전투 유닛 UI
// ============================================

/*public class BattleUnitUI : MonoBehaviour
{
    [Header("UI References")]
    public Image unitIcon;
    public Text nameText;
    public Slider healthBar;
    public Text healthText;
    public Transform buffContainer;
    public GameObject buffIconPrefab;

    [Header("Effects")]
    public GameObject damageTextPrefab;
    public GameObject healEffectPrefab;
    public GameObject deathEffectPrefab;
    public Animator animator;

    private CharacterInstance characterData;
    private int maxHealth;

    public void Initialize(CharacterInstance data)
    {
        characterData = data;
        maxHealth = data.currentHealth;

        UpdateDisplay();
    }

    public void UpdateDisplay()
    {
        if (characterData == null) return;

        // 이름
        if (nameText != null)
            nameText.text = characterData.name;

        // 체력 바
        if (healthBar != null)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = characterData.currentHealth;
        }

        if (healthText != null)
            healthText.text = $"{characterData.currentHealth}/{maxHealth}";

        // 버프 아이콘
        UpdateBuffIcons();

        // 사망 체크
        if (characterData.currentHealth <= 0)
        {
            PlayDeathAnimation();
        }
    }

    private void UpdateBuffIcons()
    {
        if (buffContainer == null) return;

        // 기존 버프 아이콘 제거
        foreach (Transform child in buffContainer)
        {
            Destroy(child.gameObject);
        }

        // 버프 아이콘 생성
        foreach (var buff in characterData.buffs)
        {
            GameObject icon = Instantiate(buffIconPrefab, buffContainer);
            Image iconImage = icon.GetComponent<Image>();

            if (iconImage != null)
            {
                iconImage.color = GetBuffColor(buff.type);
            }

            Text stackText = icon.GetComponentInChildren<Text>();
            if (stackText != null && buff.stack > 1)
            {
                stackText.text = buff.stack.ToString();
            }
        }
    }

    private Color GetBuffColor(BuffType type)
    {
        switch (type)
        {
            case BuffType.Freeze: return new Color(0.5f, 0.8f, 1f);
            case BuffType.Burn: return new Color(1f, 0.4f, 0.2f);
            case BuffType.Lightning: return new Color(1f, 1f, 0.3f);
            case BuffType.Soul: return new Color(0.7f, 0.5f, 0.9f);
            case BuffType.Madness: return new Color(1f, 0.2f, 0.2f);
            case BuffType.Stun: return new Color(0.5f, 0.5f, 0.5f);
            default: return Color.white;
        }
    }

    public void PlayAttackAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }
    }

    public void PlayDamageAnimation(int damage)
    {
        if (animator != null)
        {
            animator.SetTrigger("Hit");
        }

        ShowDamageText(damage);
    }

    private void ShowDamageText(int damage)
    {
        if (damageTextPrefab != null)
        {
            GameObject damageObj = Instantiate(damageTextPrefab, transform.position, Quaternion.identity);
            Text damageText = damageObj.GetComponentInChildren<Text>();
            if (damageText != null)
            {
                damageText.text = "-" + damage;
            }

            Destroy(damageObj, 1f);
        }
    }

    public void PlayHealAnimation(int healAmount)
    {
        if (healEffectPrefab != null)
        {
            GameObject healObj = Instantiate(healEffectPrefab, transform.position, Quaternion.identity);
            Destroy(healObj, 2f);
        }

        ShowHealText(healAmount);
    }

    private void ShowHealText(int heal)
    {
        if (damageTextPrefab != null)
        {
            GameObject healObj = Instantiate(damageTextPrefab, transform.position, Quaternion.identity);
            Text healText = healObj.GetComponentInChildren<Text>();
            if (healText != null)
            {
                healText.text = "+" + heal;
                healText.color = Color.green;
            }

            Destroy(healObj, 1f);
        }
    }

    private void PlayDeathAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger("Death");
        }

        if (deathEffectPrefab != null)
        {
            GameObject deathObj = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(deathObj, 2f);
        }

        // 페이드 아웃
        StartCoroutine(FadeOut());
    }

    private IEnumerator FadeOut()
    {
        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        float duration = 1f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = 1f - (elapsed / duration);
            yield return null;
        }

        gameObject.SetActive(false);
    }
}*/