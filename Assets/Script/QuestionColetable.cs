using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class QuestionCollectible : MonoBehaviour
{
    [Header("Pergunta")]
    [TextArea(2, 6)]
    [Tooltip("Texto que vai aparecer no quadro quando o Otto pegar o coletável")]
    public string pergunta;

    [Header("Flutuação")]
    [Tooltip("Quanto ele sobe e desce (em unidades da Unity)")]
    public float amplitude = 0.15f;
    [Tooltip("Velocidade do sobe e desce. Quanto menor, mais devagar")]
    public float velocidade = 2f;
    [Tooltip("Cada coletável começa num ponto diferente do movimento, para não ficarem todos sincronizados")]
    public bool faseAleatoria = true;

    private Vector3 posicaoInicialLocal;
    private float fase;
    private bool coletado = false;

    void Awake()
    {
        // O coletável precisa ser trigger para o Otto atravessar e pegar
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    void Start()
    {
        posicaoInicialLocal = transform.localPosition;
        fase = faseAleatoria ? Random.Range(0f, Mathf.PI * 2f) : 0f;
    }

    void Update()
    {
        if (coletado) return;

        // Seno dá um movimento suave, que desacelera nas pontas
        float deslocamento = Mathf.Sin(Time.time * velocidade + fase) * amplitude;
        transform.localPosition = posicaoInicialLocal + Vector3.up * deslocamento;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (coletado) return;

        // Só o Otto pega (não precisa de tag)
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

        Destroy(gameObject);
    }
}