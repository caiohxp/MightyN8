using UnityEngine;
using UnityEngine.Serialization;

public class GeometricTarget : MonoBehaviour
{
    [Header("Identificação")]
    [Tooltip("Define qual é esta forma (0 = Círculo, 1 = Quadrado, 2 = Triângulo)")]
    [FormerlySerializedAs("idDaForma")]
    public int shapeId;

    [Header("Comportamento Base")]
    [FormerlySerializedAs("tempoDeVida")]
    public float lifetime = 6f; // Destrói se o Otto ignorar

    [Header("Interação com Plataforma Quiz")]
    [Tooltip("Se ativo, este alvo congela uma Plataforma Quiz ao atingi-la.")]
    [FormerlySerializedAs("bloqueiaPlataformaQuiz")]
    public bool blocksQuizPlatform = true;

    // Máquina que atirou esta forma
    [HideInInspector] public GeometricMachine parentMachine;

    private bool wasPunched = false;
    private bool hitPlatform = false;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TentarBloquearPlataforma(collision.collider);
    }

    // Os prefabs das formas usam Collider2D como trigger, por isso o impacto
    // precisa ser tratado também neste callback.
    void OnTriggerEnter2D(Collider2D outro)
    {
        TentarBloquearPlataforma(outro);
    }

    void TentarBloquearPlataforma(Collider2D hitCollider)
    {
        if (!blocksQuizPlatform || hitPlatform || hitCollider == null) return;

        // Um tiro que ainda estava em trânsito quando a máquina foi resolvida
        // não pode mais cancelar uma plataforma.
        if (parentMachine != null && parentMachine.IsPuzzleCompleted)
        {
            Destroy(gameObject);
            return;
        }

        // Use the collider's actual physics body, not its transform ancestry.
        // The Player is parented to the platform while riding it, so a target
        // hitting the Player must not be mistaken for a hit on that platform.
        PlatformQuiz platform = hitCollider.GetComponent<PlatformQuiz>();
        if (platform == null && hitCollider.attachedRigidbody != null)
            platform = hitCollider.attachedRigidbody.GetComponent<PlatformQuiz>();

        if (platform != null)
        {
            hitPlatform = true;
            platform.BlockByTarget(this);
            Destroy(gameObject);
        }
    }

    // Chamada pelo PlayerCombat quando o soco acerta a forma
    public void ReceberSoco(PlayerHealth player)
    {
        if (wasPunched) return; // evita contar o mesmo soco duas vezes
        wasPunched = true;

        if (parentMachine != null)
        {
            parentMachine.RegisterHit(shapeId, player, transform.position.x);
        }

        // Efeito visual de quebra aqui

        Destroy(gameObject);
    }
}
