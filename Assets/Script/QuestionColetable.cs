using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class QuestionCollectible : MonoBehaviour
{
    [Header("Pergunta")]
    [TextArea(2, 6)]
    [Tooltip("Texto que vai aparecer no quadro quando o Otto pegar o coletável")]
    public string pergunta;

    [Header("Pontuação da Prova")]
    [Tooltip("Quanto esta questão vale na nota da fase (ex: 2, 2.5, 3)")]
    public float valorDaQuestao = 2f;

    [Tooltip("Quantos inimigos/puzzles compõem esta questão (ex: 1 para A/B/C ou Gangorra; 3 para 'resolva 3 Chasers')")]
    [Min(1)]
    public int totalObjetivos = 1;

    [Header("Feedback Visual (Opcional)")]
    [Tooltip("Se quiser mudar a cor do coletável quando a questão for 100% concluída")]
    public SpriteRenderer spriteQuestao;
    public Color corConcluida = Color.green;
    public UnityEvent aoCompletarQuestao;

    [Header("Flutuação")]
    [Tooltip("Quanto ele sobe e desce (em unidades da Unity)")]
    public float amplitude = 0.15f;
    [Tooltip("Velocidade do sobe e desce. Quanto menor, mais devagar")]
    public float velocidade = 2f;
    [Tooltip("Cada coletável começa num ponto diferente do movimento, para não ficarem todos sincronizados")]
    public bool faseAleatoria = true;

    public int ObjetivosConcluidos { get; private set; } = 0;
    public bool EstaCompleta => totalObjetivos > 0 && ObjetivosConcluidos >= totalObjetivos;

    // Calcula automaticamente a nota proporcional (ex: 2 de 3 Chasers numa questão de 3 pts = 2.0 pts)
    public float PontuacaoObtida => totalObjetivos > 0
        ? valorDaQuestao * ((float)ObjetivosConcluidos / totalObjetivos)
        : 0f;

    private Vector3 posicaoInicialLocal;
    private float fase;
    private bool coletado = false;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;

        if (spriteQuestao == null) spriteQuestao = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        posicaoInicialLocal = transform.localPosition;
        fase = faseAleatoria ? Random.Range(0f, Mathf.PI * 2f) : 0f;
    }

    void Update()
    {
        if (coletado) return;

        float deslocamento = Mathf.Sin(Time.time * velocidade + fase) * amplitude;
        transform.localPosition = posicaoInicialLocal + Vector3.up * deslocamento;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (coletado) return;

        if (other.GetComponent<PlayerHealth>() == null) return;

        coletado = true;

        if (QuestionBoard.instance != null)
        {
            QuestionBoard.instance.ShowQuestion(pergunta);
        }
        else
        {
            Debug.LogWarning("QuestionCollectible: não há nenhum QuestionBoard na cena. Coloque o script no quadro do HUD.", this);
        }
    }

    // Chame este método ao resolver cada parte da questão (ex: cada Chaser resolvido)
    public void RegistrarProgresso()
    {
        RegistrarProgresso(1);
    }

    public void RegistrarProgresso(int quantidade)
    {
        if (EstaCompleta || quantidade <= 0) return;

        ObjetivosConcluidos = Mathf.Clamp(ObjetivosConcluidos + quantidade, 0, totalObjetivos);

        if (EstaCompleta)
        {
            FinalizarQuestao();
        }
    }

    // Chame este método para puzzles únicos (ex: acertou A/B/C ou equilibrou a gangorra)
    public void CompletarQuestao()
    {
        if (EstaCompleta) return;

        ObjetivosConcluidos = totalObjetivos;
        FinalizarQuestao();
    }

    private void FinalizarQuestao()
    {
        if (spriteQuestao != null)
        {
            spriteQuestao.color = corConcluida;
        }

        aoCompletarQuestao?.Invoke();
    }
}