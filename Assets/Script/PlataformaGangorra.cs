using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlataformaGangorra : MonoBehaviour
{
    [Header("Configuração de Peso")]
    [Tooltip("Valor fixo opcional caso queira um lado já começando com peso (deixe 0 para começar vazio)")]
    public int valorBaseFixo = 0;
    public int valorDoPlayer = 8;

    [Header("Área de Detecção (Acima da Plataforma)")]
    [Tooltip("Altura da caixa invisível acima da plataforma que detecta o Otto e os blocos")]
    public float alturaDeteccao = 1.5f;

    [Header("Visual (Opcional)")]
    [Tooltip("Texto para mostrar a soma atual deste lado da gangorra")]
    public TextMeshPro textoValor;

    public int ValorAtual { get; private set; }

    private Rigidbody2D rb;
    private BoxCollider2D coll;
    private float xInicial;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        coll = GetComponent<BoxCollider2D>();

        // Kinematic permite mover a plataforma carregando o Otto e os blocos sem tombar
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.freezeRotation = true;

        xInicial = transform.position.x;
    }

    public void AtualizarPeso()
    {
        Vector2 centroBusca = new Vector2(
            coll.bounds.center.x,
            coll.bounds.max.y + (alturaDeteccao * 0.5f)
        );
        Vector2 tamanhoBusca = new Vector2(
            coll.bounds.size.x * 0.95f,
            alturaDeteccao
        );

        Collider2D[] hits = Physics2D.OverlapBoxAll(centroBusca, tamanhoBusca, 0f);

        int soma = valorBaseFixo;
        bool ottoContado = false;
        HashSet<MathBlock> blocosContados = new HashSet<MathBlock>();

        foreach (Collider2D hit in hits)
        {
            if (hit.gameObject == gameObject) continue;

            // Detecta o Otto (conta apenas uma vez mesmo se tiver múltiplos colliders)
            if (!ottoContado && (hit.CompareTag("Player") || hit.gameObject.layer == 9))
            {
                int currentPlayerValue = PlayerData.instance != null ? PlayerData.instance.CurrentPlayerValue : valorDoPlayer;
                soma += currentPlayerValue;
                ottoContado = true;
            }

            // Detecta MathBlocks em cima da plataforma (lê valorDoBloco ao vivo)
            MathBlock bloco = hit.GetComponentInParent<MathBlock>();
            if (bloco != null && blocosContados.Add(bloco))
            {
                soma += bloco.valorDoBloco;
            }
        }

        ValorAtual = soma;

        if (textoValor != null)
        {
            textoValor.text = ValorAtual.ToString();
        }
    }

    public void MoverParaAltura(float novaAlturaY)
    {
        // Mantém o X fixo para não conflitar com o FreezePositionX do MathBlock
        rb.MovePosition(new Vector2(xInicial, novaAlturaY));
    }

    void OnDrawGizmosSelected()
    {
        BoxCollider2D c = coll != null ? coll : GetComponent<BoxCollider2D>();
        if (c == null) return;

        Vector2 centroBusca = new Vector2(
            c.bounds.center.x,
            c.bounds.max.y + (alturaDeteccao * 0.5f)
        );
        Vector2 tamanhoBusca = new Vector2(
            c.bounds.size.x * 0.95f,
            alturaDeteccao
        );

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(centroBusca, tamanhoBusca);
    }
}