using UnityEngine;
using TMPro;

public enum CorCentopeia
{
    Vermelho,
    Azul,
    Amarelo,
    Verde,
    Roxo,
    Laranja
}

[RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D))]
public class CentipedeSegment : MonoBehaviour
{
    [Header("Referências do Prefab")]
    public SpriteRenderer spriteRenderer;
    [Tooltip("Objeto filho com TextMeshPro exibindo '?' (começa desativado no prefab)")]
    public TMP_Text textoInterrogacao;

    [HideInInspector] public CorCentopeia cor;
    [HideInInspector] public bool ehOculto;

    private Color corVisualAtual;

    void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Configurar(CorCentopeia corDefinida, bool ocultar)
    {
        cor = corDefinida;
        ehOculto = ocultar;

        if (ehOculto)
        {
            corVisualAtual = Color.black;
            spriteRenderer.color = corVisualAtual;

            if (textoInterrogacao != null)
            {
                textoInterrogacao.text = "?";
                textoInterrogacao.gameObject.SetActive(true);
            }
        }
        else
        {
            corVisualAtual = ObterCorVisual(cor);
            spriteRenderer.color = corVisualAtual;

            if (textoInterrogacao != null)
            {
                textoInterrogacao.gameObject.SetActive(false);
            }
        }
    }

    // Chamado quando o jogador acerta a cor que faltava
    public void RevelarCor()
    {
        ehOculto = false;
        corVisualAtual = ObterCorVisual(cor);
        spriteRenderer.color = corVisualAtual;

        if (textoInterrogacao != null)
        {
            textoInterrogacao.gameObject.SetActive(false);
        }
    }

    public void DefinirCorTemporaria(Color corTemp)
    {
        if (spriteRenderer != null) spriteRenderer.color = corTemp;
    }

    public void RestaurarCor()
    {
        if (spriteRenderer != null) spriteRenderer.color = corVisualAtual;
    }

    public static Color ObterCorVisual(CorCentopeia c)
    {
        switch (c)
        {
            case CorCentopeia.Vermelho: return new Color(0.92f, 0.22f, 0.22f);
            case CorCentopeia.Azul:     return new Color(0.20f, 0.52f, 0.95f);
            case CorCentopeia.Amarelo:  return new Color(0.98f, 0.82f, 0.15f);
            case CorCentopeia.Verde:    return new Color(0.22f, 0.78f, 0.35f);
            case CorCentopeia.Roxo:     return new Color(0.62f, 0.30f, 0.88f);
            case CorCentopeia.Laranja:  return new Color(0.98f, 0.52f, 0.12f);
            default:                    return Color.white;
        }
    }
}