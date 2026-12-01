using UnityEngine;
using TMPro;

public class MathBlock : MonoBehaviour
{
    [Header("Box Mode (Empurrar com E)")]
    [Tooltip("Se ativado, ignora os símbolos matemáticos e só permite empurrar segurando E encostado na lateral")]
    public bool boxMode = false;
    [Tooltip("Opcional: objeto visual do botão [ E ] que aparece ao encostar na lateral no Box Mode")]
    public GameObject avisoInteracao;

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

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        // O bloco começa com o Eixo X e a Rotação travados. A gravidade (Y) continua funcionando!
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

        // Evita que o Rigidbody durma enquanto o Otto está parado encostado nele esperando apertar E
        if (boxMode) rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        if (avisoInteracao != null) avisoInteracao.SetActive(false);

        AtualizarTextoVisual();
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
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.layer == 9)
        {
            ContactPoint2D contato = collision.GetContact(0);
            bool bateuNaLateral = Mathf.Abs(contato.normal.x) > 0.5f;
            PlayerMove playerMove = collision.gameObject.GetComponent<PlayerMove>();

            if (bateuNaLateral)
            {
                if (boxMode)
                {
                    // No Box Mode, ignora os símbolos e verifica apenas se a tecla E está pressionada
                    bool apertandoE = Input.GetKey(KeyCode.E);

                    if (avisoInteracao != null) avisoInteracao.SetActive(!apertandoE);

                    if (apertandoE)
                    {
                        if (playerMove != null) playerMove.SetPushing(true);
                        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                    }
                    else
                    {
                        if (playerMove != null) playerMove.SetPushing(false);
                        TravarMovimentoHorizontal();
                    }
                }
                else
                {
                    if (playerMove != null) playerMove.SetPushing(true);

                    bool ottoEstaNaEsquerda = collision.transform.position.x < transform.position.x;
                    int currentPlayerValue = PlayerData.instance != null ? PlayerData.instance.CurrentPlayerValue : valorDoPlayer;

                    bool expressaoCorreta = ottoEstaNaEsquerda
                        ? MathEvaluator.Validar(currentPlayerValue, sinalEsquerdo, valorDoBloco)
                        : MathEvaluator.Validar(valorDoBloco, sinalDireito, currentPlayerValue);

                    if (expressaoCorreta)
                    {
                        // Matemática verdadeira! Destrava o eixo X para ser empurrado, mas não deixa rolar
                        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                    }
                    else
                    {
                        // Matemática falsa! Trava o Eixo X como uma parede
                        TravarMovimentoHorizontal();
                    }
                }
            }
            else
            {
                if (avisoInteracao != null) avisoInteracao.SetActive(false);
                if (playerMove != null) playerMove.SetPushing(false);
                rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.layer == 9)
        {
            TravarMovimentoHorizontal();

            PlayerMove playerMove = collision.gameObject.GetComponent<PlayerMove>();
            if (playerMove != null) playerMove.SetPushing(false);

            if (avisoInteracao != null) avisoInteracao.SetActive(false);
        }
    }

    private void TravarMovimentoHorizontal()
    {
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        rb.velocity = new Vector2(0, rb.velocity.y);
    }
}