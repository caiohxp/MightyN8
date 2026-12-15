using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CentipedeEnemy : Enemy
{
    [Header("Padrão de Cores da Centopeia")]
    [Tooltip("Defina a sequência completa da centopeia (ex: Vermelho, Azul, Vermelho, Azul, Vermelho, Azul)")]
    public CorCentopeia[] padraoDeCores = new CorCentopeia[]
    {
        CorCentopeia.Vermelho,
        CorCentopeia.Azul,
        CorCentopeia.Vermelho,
        CorCentopeia.Azul,
        CorCentopeia.Vermelho,
        CorCentopeia.Azul
    };

    [Tooltip("Índice do círculo que ficará preto com '?'. Use -1 para sortear automaticamente.")]
    public int indiceOculto = 3;

    [Header("Montagem do Corpo")]
    public GameObject segmentoPrefab;
    [Tooltip("Distância horizontal entre o centro de um círculo e o próximo")]
    public float espacamentoEntreCirculos = 0.85f;
    [Tooltip("Efeito cartunesco de pulso/onda percorrendo os círculos enquanto anda")]
    public float intensidadeOnda = 0.08f;
    public float velocidadeOnda = 6f;

    [Header("Interação do Pulo (Stomp)")]
    [Tooltip("Força com que o Otto quica para cima ao pular em um círculo")]
    public float forcaQuiquePlayer = 9f;
    public int danoAoErrarCor = 1;

    private List<CentipedeSegment> segmentos = new List<CentipedeSegment>();
    private CentipedeSegment segmentoOculto;
    private CorCentopeia corFaltante;
    private float proximoPuloValido = 0f;

    void Start()
    {
        if (rb2d != null) rb2d.freezeRotation = true;
        MontarCentopeia();
    }

    void MontarCentopeia()
    {
        if (segmentoPrefab == null || padraoDeCores == null || padraoDeCores.Length < 2) return;

        // Define qual círculo será o preto com "?"
        int indiceEscolhido = indiceOculto;
        if (indiceEscolhido < 0 || indiceEscolhido >= padraoDeCores.Length)
        {
            indiceEscolhido = Random.Range(0, padraoDeCores.Length);
        }

        corFaltante = padraoDeCores[indiceEscolhido];

        // Centraliza a centopeia no objeto pai
        float deslocamentoInicial = -((padraoDeCores.Length - 1) * espacamentoEntreCirculos) * 0.5f;

        for (int i = 0; i < padraoDeCores.Length; i++)
        {
            Vector3 posLocal = new Vector3(deslocamentoInicial + (i * espacamentoEntreCirculos), 0f, 0f);
            GameObject obj = Instantiate(segmentoPrefab, transform);
            obj.SetActive(true);
            obj.transform.localPosition = posLocal;
            obj.name = $"Segmento_{i}_{padraoDeCores[i]}";

            CentipedeSegment seg = obj.GetComponent<CentipedeSegment>();
            if (seg != null)
            {
                bool ocultarEste = (i == indiceEscolhido);
                seg.Configurar(padraoDeCores[i], ocultarEste);
                segmentos.Add(seg);

                if (ocultarEste) segmentoOculto = seg;
            }
        }
    }

    protected override void Update()
    {
        base.Update();

        if (!solved)
        {
            Move();
            AnimarOndaCorpo();
        }
        else if (rb2d != null)
        {
            rb2d.velocity = new Vector2(0f, rb2d.velocity.y);
        }
    }

    void AnimarOndaCorpo()
    {
        // Onda suave na escala (evita trepidação nos colliders com o chão)
        for (int i = 0; i < segmentos.Count; i++)
        {
            if (segmentos[i] == null) continue;
            float onda = Mathf.Sin(Time.time * velocidadeOnda - (i * 0.8f)) * intensidadeOnda;
            segmentos[i].transform.localScale = new Vector3(1f - onda * 0.5f, 1f + onda, 1f);
        }
    }

    // Este inimigo é resolvido pulando nos círculos, então ignora tiros e socos
    public override void receiveDamage(PlayerData.MathOperation operacao, int multiplicador, bool atingidoPelaEsquerda) { }
    public override void ReceivePunch(bool hitFromLeft) { }

    protected override void OnCollisionEnter2D(Collision2D collision)
    {
        base.OnCollisionEnter2D(collision);

        if (solved || Time.time < proximoPuloValido) return;

        if (collision.gameObject.layer == 9 || collision.gameObject.CompareTag("Player"))
        {
            Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
            Collider2D playerCol = collision.collider;

            // Identifica o círculo exato mais próximo do centro X do Otto
            CentipedeSegment segmentoAtingido = EncontrarSegmentoAtingido(collision, playerCol);
            if (segmentoAtingido == null) return;

            // Verifica se os pés do Otto estão acima do centro do círculo (pulo por cima)
            bool pulouPorCima = playerCol.bounds.min.y >= segmentoAtingido.transform.position.y - 0.1f;
            bool estaDescendo = playerRb == null || playerRb.velocity.y <= 0.5f;

            if (pulouPorCima && estaDescendo)
            {
                proximoPuloValido = Time.time + 0.3f;

                // Quique estilo plataforma
                if (playerRb != null)
                {
                    playerRb.velocity = new Vector2(playerRb.velocity.x, forcaQuiquePlayer);
                }

                ValidarPuloNoSegmento(segmentoAtingido);
            }
        }
    }

    CentipedeSegment EncontrarSegmentoAtingido(Collision2D collision, Collider2D playerCol)
    {
        CentipedeSegment maisProximo = null;
        float menorDistX = float.MaxValue;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D contato = collision.GetContact(i);
            CentipedeSegment seg = null;

            if (contato.otherCollider != null) seg = contato.otherCollider.GetComponent<CentipedeSegment>();
            if (seg == null && contato.collider != null) seg = contato.collider.GetComponent<CentipedeSegment>();

            if (seg != null)
            {
                float distX = Mathf.Abs(seg.transform.position.x - playerCol.bounds.center.x);
                if (distX < menorDistX)
                {
                    menorDistX = distX;
                    maisProximo = seg;
                }
            }
        }

        return maisProximo;
    }

    void ValidarPuloNoSegmento(CentipedeSegment segmento)
    {
        // Se pular no próprio círculo preto "?", apenas quica sem punir nem resolver
        if (segmento.ehOculto) return;

        if (segmento.cor == corFaltante)
        {
            Solved();
        }
        else
        {
            // Cor errada: pisca vermelho e tira vida
            StartCoroutine(PiscarErro(segmento));

            if (PlayerData.instance != null)
            {
                PlayerData.instance.health -= danoAoErrarCor;
            }
        }
    }

    IEnumerator PiscarErro(CentipedeSegment segmento)
    {
        segmento.DefinirCorTemporaria(Color.white);
        yield return new WaitForSeconds(0.1f);
        segmento.RestaurarCor();
    }

    protected override void Solved()
    {

        if (questaoVinculada != null) questaoVinculada.RegistrarProgresso();
        if (solved) return;
        solved = true;

        // Revela a cor que faltava no círculo preto e remove o "?"
        if (segmentoOculto != null)
        {
            segmentoOculto.RevelarCor();
        }

        // Muda o pai e todos os círculos para a layer EnemySolved (17)
        gameObject.layer = 17;
        foreach (CentipedeSegment seg in segmentos)
        {
            if (seg != null)
            {
                seg.gameObject.layer = 17;
                seg.transform.localScale = Vector3.one;
            }
        }

        if (PlayerData.instance != null)
        {
            PlayerData.instance.health++;
            PlayerData.instance.totalPoints++;
        }

        if (keyPrefab != null)
        {
            GameObject novaChave = Instantiate(keyPrefab, transform.position, Quaternion.identity);
            LevelKey scriptDaChave = novaChave.GetComponent<LevelKey>();
            if (scriptDaChave != null)
            {
                scriptDaChave.portaoAlvo = this.portaoQueVaiAbrir;
            }
        }
    }
}