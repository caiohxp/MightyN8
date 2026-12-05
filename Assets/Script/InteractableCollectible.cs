using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public abstract class InteractableCollectible : MonoBehaviour
{
    [Header("Interaction [ E ]")]
    [Tooltip("GameObject filho com o texto/ícone 'Aperte E para coletar'")]
    public GameObject interactionPrompt;
    public bool destroyOnCollect = true;

    [Header("Flutuação após cair")]
    [Tooltip("Quando habilitado, o item pousa no cenário e passa a flutuar sem colidir com o Otto.")]
    [SerializeField] private bool floatAfterLanding = false;
    [SerializeField] private float floatAmplitude = 0.15f;
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private bool randomizeFloatPhase = true;

    public event Action OnCollected;

    // Mantém o collider sólido intacto em itens com gravidade (que caem no chão)
    protected virtual bool RequiresSolidCollider => false;

    // Subclasses que são soltas no cenário podem habilitar o comportamento
    // sem exigir alterações manuais em cada prefab.
    protected virtual bool FloatsAfterLanding => floatAfterLanding;

    private bool isPlayerNearby = false;
    private bool isCollected = false;
    private GameObject currentPlayer;
    private bool isFloating = false;
    private float floatPhase;
    private Vector2 floatBasePosition;
    private Rigidbody2D body;
    private Collider2D[] colliders;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        colliders = GetComponents<Collider2D>();

        // Fazer isso em Awake garante que a primeira simulação de física após
        // o spawn já ignore o Player.
        if (FloatsAfterLanding)
        {
            IgnorePlayerCollisions();
        }
    }

    protected virtual void Start()
    {
        if (colliders == null) colliders = GetComponents<Collider2D>();

        if (RequiresSolidCollider)
        {
            bool hasSolidCollider = false;
            foreach (Collider2D col in colliders)
            {
                if (col != null && !col.isTrigger)
                {
                    hasSolidCollider = true;
                    break;
                }
            }

            // Garante que chaves e itens com gravidade possam pousar mesmo
            // quando o prefab só tinha um collider marcado como trigger.
            if (!hasSolidCollider)
            {
                foreach (Collider2D col in colliders)
                {
                    if (col == null) continue;
                    col.isTrigger = false;
                    break;
                }
            }
        }
        else
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        // Itens que caem continuam colidindo com o cenário, mas nunca devem
        // ser empurrados pelo personagem. A chamada de fallback em
        // OnCollisionEnter2D também cobre jogadores instanciados depois.
        if (FloatsAfterLanding) IgnorePlayerCollisions();

        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    protected virtual void Update()
    {
        if (isPlayerNearby && !isCollected && Input.GetKeyDown(KeyCode.E))
        {
            Collect();
        }
    }

    protected virtual void FixedUpdate()
    {
        if (!isFloating || isCollected) return;

        float displacement = Mathf.Sin(Time.fixedTime * floatSpeed + floatPhase) * floatAmplitude;
        Vector2 position = floatBasePosition + Vector2.up * displacement;
        if (body != null)
            body.MovePosition(position);
        else
            transform.position = position;
    }

    private void Collect()
    {
        isCollected = true;

        if (interactionPrompt != null) interactionPrompt.SetActive(false);

        OnCollect(currentPlayer);
        OnCollected?.Invoke();

        if (destroyOnCollect)
        {
            Destroy(gameObject);
        }
    }

    protected abstract void OnCollect(GameObject player);

    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        TryBeginFloating(collision);
    }

    protected virtual void OnCollisionStay2D(Collision2D collision)
    {
        // Também cobre itens que já começam a cena apoiados no chão.
        TryBeginFloating(collision);
    }

    private void TryBeginFloating(Collision2D collision)
    {
        if (!FloatsAfterLanding || isFloating || isCollected)
            return;

        // O personagem não pode empurrar o item nem ser tratado como chão.
        if (IsPlayer(collision.gameObject))
        {
            IgnorePlayerCollision(collision.collider);
            return;
        }

        // Só pousa quando o contato veio de baixo. Colisões laterais não
        // devem transformar o item em flutuante no meio da queda.
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                BeginFloating();
                break;
            }
        }
    }

    private void BeginFloating()
    {
        isFloating = true;
        // A amplitude eleva o centro da oscilação para que o ponto mais baixo
        // continue na altura em que o item pousou, sem atravessar o chão.
        floatBasePosition = (Vector2)transform.position + Vector2.up * floatAmplitude;
        floatPhase = randomizeFloatPhase ? UnityEngine.Random.Range(0f, Mathf.PI * 2f) : 0f;

        if (body != null)
        {
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.gravityScale = 0f;
            body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        // Mantém o collider sólido para continuar apoiado no cenário. Se o
        // prefab ainda não tiver trigger (caso do item de arsenal), cria um
        // para continuar detectando a proximidade do Player.
        bool hasTrigger = false;
        bool hasSolidBounds = false;
        Bounds solidBounds = new Bounds(transform.position, Vector3.zero);
        foreach (Collider2D col in colliders)
        {
            if (col == null) continue;
            if (col.isTrigger)
            {
                hasTrigger = true;
                continue;
            }

            if (!hasSolidBounds)
            {
                solidBounds = col.bounds;
                hasSolidBounds = true;
            }
            else
            {
                solidBounds.Encapsulate(col.bounds);
            }

        }

        if (!hasTrigger)
        {
            CircleCollider2D trigger = gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;

            Vector3 scale = transform.lossyScale;
            float scaleX = Mathf.Max(Mathf.Abs(scale.x), 0.0001f);
            float scaleY = Mathf.Max(Mathf.Abs(scale.y), 0.0001f);
            float radiusLocal = hasSolidBounds
                ? Mathf.Max(solidBounds.extents.x / scaleX, solidBounds.extents.y / scaleY)
                : 0.5f;
            trigger.radius = radiusLocal;
            Vector3 localOffset = hasSolidBounds
                ? transform.InverseTransformPoint(solidBounds.center)
                : Vector3.zero;
            trigger.offset = new Vector2(localOffset.x, localOffset.y);

            colliders = GetComponents<Collider2D>();
        }
    }

    private void IgnorePlayerCollisions()
    {
        GameObject[] players;
        try
        {
            players = GameObject.FindGameObjectsWithTag("Player");
        }
        catch (UnityException)
        {
            players = Array.Empty<GameObject>();
        }

        foreach (GameObject player in players)
        {
            if (player == null) continue;
            foreach (Collider2D playerCollider in player.GetComponentsInChildren<Collider2D>(true))
            {
                IgnorePlayerCollision(playerCollider);
            }
        }
    }

    private void IgnorePlayerCollision(Collider2D playerCollider)
    {
        if (playerCollider == null || colliders == null) return;

        foreach (Collider2D ownCollider in colliders)
        {
            if (ownCollider != null && !ownCollider.isTrigger && !playerCollider.isTrigger)
            {
                Physics2D.IgnoreCollision(ownCollider, playerCollider, true);
            }
        }
    }

    private static bool IsPlayer(GameObject obj)
    {
        return obj != null && (obj.CompareTag("Player") || obj.layer == 7 || obj.layer == 9);
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (isCollected) return;

        if (IsPlayer(collision.gameObject))
        {
            isPlayerNearby = true;
            currentPlayer = collision.gameObject;
            if (interactionPrompt != null) interactionPrompt.SetActive(true);
        }
    }

    protected virtual void OnTriggerExit2D(Collider2D collision)
    {
        if (IsPlayer(collision.gameObject))
        {
            isPlayerNearby = false;
            currentPlayer = null;
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
        }
    }
}
