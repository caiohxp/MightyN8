using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class MathBlock : MonoBehaviour
{
    [Header("Box Mode (Atravessável + Só Empurrar com E)")]
    [Tooltip("Se ativado, o Otto atravessa o bloco na horizontal, pode subir por cima e só empurra ao lado segurando E")]
    public bool boxMode = false;
    [Tooltip("Opcional: objeto visual do botão [ E ] que aparece ao lado do bloco no Box Mode")]
    public GameObject avisoInteracao;
    [Tooltip("Distância máxima nas laterais externas para aparecer [ E ] e iniciar o empurrão")]
    public float margemAlcanceE = 0.45f;
    [Tooltip("Pequena folga na borda externa (evita ativar quando o Otto já entrou dentro do collider do bloco)")]
    public float folgaEncoste = 0.05f;
    [Tooltip("Margem no topo do bloco para o Otto pousar em cima dele")]
    public float toleranciaTopo = 0.18f;

    [Header("Símbolos (Modo Normal)")]
    public MathEvaluator.Simbolo sinalEsquerdo;
    public MathEvaluator.Simbolo sinalDireito;

    [Header("Matemática do Bloco")]
    public int valorDoBloco;

    [Header("Status do Jogador")]
    public int valorDoPlayer = 8;

    [Header("Visual do Bloco")]
    public TextMeshPro textoDoBloco;

    private Rigidbody2D rb;
    private Collider2D blockCollider;

    // Controle do Box Mode
    private PlayerMove playerMove;
    private Rigidbody2D playerRb;
    private Collider2D[] playerColliders;
    private bool colisaoIgnorada = false;
    private bool estaEmpurrando = false;
    private int ladoEmpurrao = 0; // -1 = Otto na esquerda, +1 = Otto na direita

    // Garante que o Otto empurre apenas um bloco por vez
    private static MathBlock blocoSendoMovido;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        blockCollider = GetComponent<Collider2D>();

        // O bloco começa com o Eixo X e a Rotação travados. A gravidade (Y) continua funcionando!
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

        if (boxMode)
        {
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            CachearPlayer();
            SetIgnorarColisaoPlayer(true);
        }

        if (avisoInteracao != null) avisoInteracao.SetActive(false);

        AtualizarTextoVisual();
    }

    void Update()
    {
        if (!boxMode) return;

        if (playerMove == null) CachearPlayer();
        if (playerMove == null || blockCollider == null || !TryGetPlayerBounds(out Bounds playerBounds)) return;

        Bounds blockBounds = blockCollider.bounds;

        // O Otto precisa estar na mesma faixa vertical da caixa (não em cima nem abaixo dela)
        bool naAlturaDoBloco = playerBounds.max.y > blockBounds.min.y
                            && playerBounds.min.y < blockBounds.max.y - toleranciaTopo;

        bool segurandoE = Input.GetKey(KeyCode.E);

        if (estaEmpurrando)
        {
            // Mantém o empurrão apenas enquanto continuar no chão, na altura do bloco, do mesmo lado e segurando E
            float folgaAtiva = folgaEncoste + 0.08f;
            float alcanceAtivo = margemAlcanceE + 0.15f;

            bool continuaNoMesmoLado = ladoEmpurrao == -1
                ? (playerBounds.max.x <= blockBounds.min.x + folgaAtiva && playerBounds.max.x >= blockBounds.min.x - alcanceAtivo)
                : (playerBounds.min.x >= blockBounds.max.x - folgaAtiva && playerBounds.min.x <= blockBounds.max.x + alcanceAtivo);

            if (!segurandoE || !playerMove.isGrounded || !naAlturaDoBloco || !continuaNoMesmoLado)
            {
                SoltarBloco();
            }
        }
        else
        {
            // Só considera válido se o Otto estiver FORA do collider do bloco (ao lado esquerdo ou direito)
            bool aoLadoEsquerdo = playerBounds.max.x <= blockBounds.min.x + folgaEncoste
                               && playerBounds.max.x >= blockBounds.min.x - margemAlcanceE;

            bool aoLadoDireito = playerBounds.min.x >= blockBounds.max.x - folgaEncoste
                              && playerBounds.min.x <= blockBounds.max.x + margemAlcanceE;

            int ladoDetectado = 0;
            if (aoLadoEsquerdo) ladoDetectado = -1;
            else if (aoLadoDireito) ladoDetectado = 1;

            bool podeIniciarEmpurrao = ladoDetectado != 0
                                    && naAlturaDoBloco
                                    && playerMove.isGrounded
                                    && (blocoSendoMovido == null || blocoSendoMovido == this);

            if (podeIniciarEmpurrao && segurandoE)
            {
                estaEmpurrando = true;
                ladoEmpurrao = ladoDetectado;
                blocoSendoMovido = this;

                if (avisoInteracao != null) avisoInteracao.SetActive(false);
                // Liga a colisão sólida imediatamente porque o Otto está limpo do lado de fora
                SetIgnorarColisaoPlayer(false);
            }
            else
            {
                if (avisoInteracao != null) avisoInteracao.SetActive(podeIniciarEmpurrao);
            }
        }
    }

    void FixedUpdate()
    {
        if (!boxMode) return;

        if (playerMove == null) CachearPlayer();
        if (playerMove == null || blockCollider == null || !TryGetPlayerBounds(out Bounds playerBounds)) return;

        Bounds blockBounds = blockCollider.bounds;

        if (estaEmpurrando)
        {
            SetIgnorarColisaoPlayer(false);

            float horizontal = Input.GetAxisRaw("Horizontal");

            // Só permite empurrar NA DIREÇÃO DO BLOCO (nunca puxar para o lado contrário)
            bool movendoParaOBloco = (ladoEmpurrao == -1 && horizontal > 0.05f)
                                  || (ladoEmpurrao == 1 && horizontal < -0.05f);

            float distanciaBorda = ladoEmpurrao == -1
                ? (blockBounds.min.x - playerBounds.max.x)
                : (playerBounds.min.x - blockBounds.max.x);

            bool encostadoNaLateral = distanciaBorda <= 0.08f;

            if (movendoParaOBloco && encostadoNaLateral)
            {
                // Destrava o X para a colisão física do Otto empurrar o bloco
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                playerMove.SetPushing(true);
            }
            else
            {
                // Se soltar a tecla ou andar no sentido contrário, trava o bloco (impede de puxar)
                TravarMovimentoHorizontal();
                playerMove.SetPushing(false);
            }

            return;
        }

        // Fora do modo empurrão: colisão One-Way apenas no topo para poder pular em cima
        bool pesNoTopo = playerBounds.min.y >= blockBounds.max.y - toleranciaTopo;
        float velRelativaY = playerRb != null ? (playerRb.velocity.y - rb.velocity.y) : 0f;
        bool podePousarEmCima = pesNoTopo && velRelativaY <= 0.15f;

        SetIgnorarColisaoPlayer(!podePousarEmCima);
    }

    public void receiveDamage(PlayerData.MathOperation operacao, int multiplicador)
    {
        switch (operacao)
        {
            case PlayerData.MathOperation.Sum:
                valorDoBloco += multiplicador;
                break;
            case PlayerData.MathOperation.Sub:
                valorDoBloco -= multiplicador;
                break;
            case PlayerData.MathOperation.Multi:
                valorDoBloco *= multiplicador;
                break;
            case PlayerData.MathOperation.Div:
                if (multiplicador != 0) valorDoBloco /= multiplicador;
                break;
        }
        AtualizarTextoVisual();
    }

    private void AtualizarTextoVisual()
    {
        if (textoDoBloco != null)
        {
            textoDoBloco.text = valorDoBloco.ToString();
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        // No Box Mode toda a interação é controlada em Update/FixedUpdate
        if (boxMode) return;

        if (collision.gameObject.CompareTag("Player") || collision.gameObject.layer == 9)
        {
            ContactPoint2D contato = collision.GetContact(0);
            bool bateuNaLateral = Mathf.Abs(contato.normal.x) > 0.5f;
            PlayerMove move = collision.gameObject.GetComponent<PlayerMove>();

            if (bateuNaLateral)
            {
                if (move != null) move.SetPushing(true);

                bool ottoEstaNaEsquerda = collision.transform.position.x < transform.position.x;
                int currentPlayerValue = PlayerData.instance != null ? PlayerData.instance.CurrentPlayerValue : valorDoPlayer;

                bool expressaoCorreta = ottoEstaNaEsquerda
                    ? MathEvaluator.Validar(currentPlayerValue, sinalEsquerdo, valorDoBloco)
                    : MathEvaluator.Validar(valorDoBloco, sinalDireito, currentPlayerValue);

                if (expressaoCorreta)
                {
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                }
                else
                {
                    TravarMovimentoHorizontal();
                }
            }
            else
            {
                if (move != null) move.SetPushing(false);
                rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (boxMode) return;

        if (collision.gameObject.CompareTag("Player") || collision.gameObject.layer == 9)
        {
            TravarMovimentoHorizontal();

            PlayerMove move = collision.gameObject.GetComponent<PlayerMove>();
            if (move != null) move.SetPushing(false);
        }
    }

    void OnDisable()
    {
        if (estaEmpurrando) SoltarBloco();
    }

    private void SoltarBloco()
    {
        estaEmpurrando = false;
        ladoEmpurrao = 0;

        if (blocoSendoMovido == this) blocoSendoMovido = null;

        if (rb != null) TravarMovimentoHorizontal();
        if (playerMove != null) playerMove.SetPushing(false);
    }

    private void TravarMovimentoHorizontal()
    {
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        rb.velocity = new Vector2(0, rb.velocity.y);
    }

    private void CachearPlayer()
    {
        if (playerMove != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerMove = playerObj.GetComponent<PlayerMove>();
        if (playerMove == null) playerMove = FindObjectOfType<PlayerMove>();

        if (playerMove != null)
        {
            playerRb = playerMove.GetComponent<Rigidbody2D>();

            Collider2D[] todos = playerMove.GetComponentsInChildren<Collider2D>();
            List<Collider2D> solidos = new List<Collider2D>();
            foreach (Collider2D c in todos)
            {
                if (c != null && !c.isTrigger) solidos.Add(c);
            }
            playerColliders = solidos.ToArray();
        }
    }

    private bool TryGetPlayerBounds(out Bounds bounds)
    {
        bounds = new Bounds();
        if (playerColliders == null || playerColliders.Length == 0) return false;

        bool inicializado = false;
        foreach (Collider2D c in playerColliders)
        {
            if (c == null || !c.enabled) continue;

            if (!inicializado)
            {
                bounds = c.bounds;
                inicializado = true;
            }
            else
            {
                bounds.Encapsulate(c.bounds);
            }
        }
        return inicializado;
    }

    private void SetIgnorarColisaoPlayer(bool ignorar)
    {
        if (colisaoIgnorada == ignorar || blockCollider == null || playerColliders == null) return;

        foreach (Collider2D pCol in playerColliders)
        {
            if (pCol != null)
            {
                Physics2D.IgnoreCollision(blockCollider, pCol, ignorar);
            }
        }
        colisaoIgnorada = ignorar;
    }
}