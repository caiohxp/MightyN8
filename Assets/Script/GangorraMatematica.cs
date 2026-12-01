using UnityEngine;
using UnityEngine.Events;

public class GangorraMatematica : MonoBehaviour
{
    [Header("Componentes da Gangorra")]
    public PlataformaGangorra plataformaEsquerda;
    public PlataformaGangorra plataformaDireita;
    [Tooltip("O objeto do sinal de igual '=' gigante (precisa de um Rigidbody2D Kinematic)")]
    public Rigidbody2D rbBarraIgual;

    [Header("Recompensa (Portão)")]
    [Tooltip("Arraste o portão específico (Gate) da cena que será aberto ao equilibrar a gangorra")]
    public Gate portaoQueVaiAbrir;
    [Tooltip("Tempo em segundos que a gangorra precisa ficar igualada para abrir (0 = abre na hora)")]
    public float tempoParaConfirmar = 0f;

    [Header("Movimento e Inclinação")]
    [Tooltip("Ângulo máximo de inclinação em graus")]
    public float anguloMaximo = 20f;
    [Tooltip("Quantos graus inclina para cada 1 ponto de diferença entre os lados")]
    public float grausPorPonto = 8f;
    [Tooltip("Velocidade de transição da gangorra")]
    public float velocidadeInclinacao = 5f;

    [Header("Feedback de Equilíbrio")]
    [Tooltip("Se marcado, só abre o portão / fica verde quando igualar com peso maior que 0")]
    public bool exigirPesoParaResolver = true;
    public SpriteRenderer[] spritesDoIgual;
    public Color corDesequilibrada = Color.white;
    public Color corEquilibrada = Color.green;

    [Header("Eventos Extras (Opcional)")]
    public UnityEvent aoEquilibrar;
    public UnityEvent aoDesequilibrar;

    public bool EstaEquilibrada { get; private set; }

    private float anguloAtual = 0f;
    private float raioEsquerda;
    private float raioDireita;
    private float yInicialEsquerda;
    private float yInicialDireita;

    private bool portaoJaAberto = false;
    private float timerEquilibrio = 0f;

    void Start()
    {
        if (rbBarraIgual != null)
        {
            rbBarraIgual.bodyType = RigidbodyType2D.Kinematic;
        }

        // Calcula automaticamente a distância das plataformas em relação ao pivô do '='
        float centroX = rbBarraIgual != null ? rbBarraIgual.position.x : transform.position.x;

        if (plataformaEsquerda != null)
        {
            raioEsquerda = Mathf.Abs(plataformaEsquerda.transform.position.x - centroX);
            yInicialEsquerda = plataformaEsquerda.transform.position.y;
        }

        if (plataformaDireita != null)
        {
            raioDireita = Mathf.Abs(plataformaDireita.transform.position.x - centroX);
            yInicialDireita = plataformaDireita.transform.position.y;
        }

        AtualizarCorVisual(false);
    }

    void FixedUpdate()
    {
        if (plataformaEsquerda == null || plataformaDireita == null || rbBarraIgual == null) return;

        // 1. Lê os valores atualizados de cada lado
        plataformaEsquerda.AtualizarPeso();
        plataformaDireita.AtualizarPeso();

        int valorEsq = plataformaEsquerda.ValorAtual;
        int valorDir = plataformaDireita.ValorAtual;

        // 2. Calcula a inclinação:
        // No 2D da Unity, rotação Z positiva desce a esquerda e sobe a direita.
        int diferenca = valorEsq - valorDir;
        float anguloAlvo = Mathf.Clamp(diferenca * grausPorPonto, -anguloMaximo, anguloMaximo);

        anguloAtual = Mathf.Lerp(anguloAtual, anguloAlvo, Time.fixedDeltaTime * velocidadeInclinacao);
        if (Mathf.Abs(anguloAtual - anguloAlvo) < 0.05f) anguloAtual = anguloAlvo;

        // 3. Gira o sinal de '=' e move as duas plataformas acompanhando as pontas
        rbBarraIgual.MoveRotation(anguloAtual);

        float seno = Mathf.Sin(anguloAtual * Mathf.Deg2Rad);
        plataformaEsquerda.MoverParaAltura(yInicialEsquerda - (raioEsquerda * seno));
        plataformaDireita.MoverParaAltura(yInicialDireita + (raioDireita * seno));

        // 4. Verifica se o puzzle foi equilibrado
        bool equilibradaAgora = (valorEsq == valorDir) && (!exigirPesoParaResolver || valorEsq > 0);
        if (equilibradaAgora != EstaEquilibrada)
        {
            EstaEquilibrada = equilibradaAgora;
            AtualizarCorVisual(EstaEquilibrada);

            if (EstaEquilibrada) aoEquilibrar?.Invoke();
            else aoDesequilibrar?.Invoke();
        }

        // 5. Abre o portão específico diretamente (sem chave)
        if (!portaoJaAberto)
        {
            if (EstaEquilibrada)
            {
                timerEquilibrio += Time.fixedDeltaTime;
                if (timerEquilibrio >= tempoParaConfirmar)
                {
                    AbrirPortaoAlvo();
                }
            }
            else
            {
                timerEquilibrio = 0f;
            }
        }
    }

    void AbrirPortaoAlvo()
    {
        portaoJaAberto = true;

        if (portaoQueVaiAbrir != null)
        {
            portaoQueVaiAbrir.AbrirPortao();
        }
    }

    void AtualizarCorVisual(bool equilibrada)
    {
        if (spritesDoIgual == null) return;
        Color cor = equilibrada ? corEquilibrada : corDesequilibrada;
        foreach (SpriteRenderer sr in spritesDoIgual)
        {
            if (sr != null) sr.color = cor;
        }
    }
}