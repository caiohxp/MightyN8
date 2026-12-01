using UnityEngine;
using TMPro;

public class PlayerBonusIndicator : MonoBehaviour
{
    [Tooltip("TextMeshPro posicionado acima ou ao lado da cabeça do Otto")]
    public TMP_Text bonusText;

    [Header("Blink Settings (Last Seconds)")]
    [Tooltip("Intervalo em segundos entre cada piscada nos últimos 3 segundos (menor = mais rápido)")]
    public float blinkInterval = 0.15f;

    private Vector3 initialScale;
    private int lastDisplayedBonus = int.MinValue;
    private float blinkTimer = 0f;

    void Awake()
    {
        if (bonusText == null)
        {
            bonusText = GetComponentInChildren<TMP_Text>(true);
        }

        if (bonusText == null)
        {
            Debug.LogWarning("PlayerBonusIndicator: Nenhum TMP_Text encontrado neste objeto ou nos filhos!", this);
        }

        initialScale = transform.localScale;
    }

    void Update()
    {
        if (bonusText == null || PlayerData.instance == null) return;

        int currentBonus = PlayerData.instance.playerValueBonus;

        // Atualiza o texto apenas quando o valor muda
        if (currentBonus != lastDisplayedBonus)
        {
            lastDisplayedBonus = currentBonus;
            UpdateVisual(currentBonus);
        }

        // Controla o piscar nos últimos segundos
        if (currentBonus == 0)
        {
            bonusText.enabled = false;
            blinkTimer = 0f;
            return;
        }

        if (PlayerData.instance.IsBonusExpiring)
        {
            blinkTimer += Time.deltaTime;
            if (blinkTimer >= blinkInterval)
            {
                blinkTimer = 0f;
                bonusText.enabled = !bonusText.enabled;
            }
        }
        else
        {
            blinkTimer = 0f;
            bonusText.enabled = true;
        }
    }

    void LateUpdate()
    {
        // Impede o texto de ficar espelhado quando o Otto vira para a esquerda
        transform.rotation = Quaternion.identity;

        if (transform.parent != null)
        {
            float parentSignX = Mathf.Sign(transform.parent.lossyScale.x);
            transform.localScale = new Vector3(
                Mathf.Abs(initialScale.x) * parentSignX,
                initialScale.y,
                initialScale.z
            );
        }
    }

    void UpdateVisual(int bonus)
    {
        if (bonus == 0)
        {
            bonusText.enabled = false;
        }
        else
        {
            bonusText.gameObject.SetActive(true);
            bonusText.enabled = true;
            // Ex: bonus 5 -> "5 +" (simbolizando 5 + 8)
            bonusText.text = bonus > 0 ? $"{bonus} +" : $"{bonus}";
        }
    }
}