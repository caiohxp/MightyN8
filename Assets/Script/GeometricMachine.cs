using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class GeometricMachine : MonoBehaviour
{
    public QuestionCollectible questaoVinculada;

    public const int MaxShapes = 16; // 4 shapes x 4 colors

    [System.Serializable]
    public class MachineShape
    {
        [Tooltip("Só para organizar no Inspector (ex: Círculo Vermelho). Aparece como título do elemento.")]
        [FormerlySerializedAs("nome")]
        public string displayName;

        [Tooltip("Prefab da figura que a máquina atira (precisa de GeometricTarget, Rigidbody2D e Collider2D)")]
        public GameObject prefab;

        [Tooltip("Imagem padrão que aparece no outdoor ANTES de acertar (silhouette ou texto)")]
        [FormerlySerializedAs("silhueta")]
        public Sprite silhouette;

        [Tooltip("Imagem da figura que substitui a silhouette quando o Otto acerta")]
        [FormerlySerializedAs("formaRevelada")]
        public Sprite revealedShape;
    }

    [Header("Figuras desta máquina (máximo 16)")]
    [Tooltip("Coloque só as shapes que ESTA máquina vai soltar. O ID de cada figura é a posição dela nesta lista (Element 0 = ID 0, Element 1 = ID 1...).")]
    [FormerlySerializedAs("figuras")]
    public List<MachineShape> shapes = new List<MachineShape>();

    [Header("Configuração de Tiro")]
    [FormerlySerializedAs("pontoDeTiro")]
    public Transform shotPoint;
    [FormerlySerializedAs("forcaDoTiro")]
    public float shotForce = 5f;
    [Range(0f, 1f)]
    [Tooltip("Chance de, em cada tiro, sair a figura que o outdoor está pedindo agora. 0 = totalmente aleatório. Ajuda quando a máquina tem muitas shapes.")]
    [FormerlySerializedAs("chanceDaFiguraEsperada")]
    public float expectedShapeChance = 0f;

    [Header("Máquina (Animação)")]
    [Tooltip("Se vazio, pega o Animator do próprio objeto. O Animation Event 'AtirarFormaAleatoria' precisa estar na animação da máquina.")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    [Tooltip("Opcional: sprite da máquina depois que o puzzle for resolvido")]
    [FormerlySerializedAs("spriteDesativada")]
    public Sprite disabledSprite;

    [Header("A Sequência do Outdoor")]
    [Tooltip("IDs (posição na lista 'Figuras') na ordem que o Otto precisa acertar. Ex: 0, 1, 0, 1")]
    [FormerlySerializedAs("sequenciaCorreta")]
    public List<int> correctSequence;

    [Tooltip("Um SpriteRenderer por posição da sequência, na mesma ordem (slot 0 = primeira figura). Têm que ser objetos da cena, não prefabs.")]
    [FormerlySerializedAs("slotsDoOutdoor")]
    public List<SpriteRenderer> billboardSlots;

    [Tooltip("Opcional: substitui a silhueta padrão de slots específicos (ex: coloque '?' no Element 3). Deixe vazio (None) nos slots que usam a silhueta normal.")]
    public List<Sprite> slotSilhouetteOverrides = new List<Sprite>();

    [Header("Quando o puzzle for resolvido")]
    [Tooltip("Ligue aqui a abertura do portão, por exemplo")]
    [FormerlySerializedAs("aoConcluir")]
    public UnityEvent onComplete;

    private int currentSequenceIndex = 0;
    private bool puzzleCompleted = false;
    private bool configurationValid = false;
    private readonly HashSet<PlatformQuiz> blockedPlatforms = new HashSet<PlatformQuiz>();

    public bool IsPuzzleCompleted => puzzleCompleted;

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        configurationValid = ValidateConfiguration();
        if (configurationValid) ShowSilhouettesOnBillboard();
    }

    bool ValidateConfiguration()
    {
        if (shapes == null || shapes.Count == 0)
        {
            Debug.LogError("GeometricMachine: a lista 'shapes' está vazia. Adicione as shapes que esta máquina vai soltar.", this);
            return false;
        }

        if (shapes.Count > MaxShapes)
        {
            Debug.LogError("GeometricMachine: no máximo " + MaxShapes + " shapes por máquina (há " + shapes.Count + ").", this);
            return false;
        }

        if (correctSequence == null || correctSequence.Count == 0)
        {
            Debug.LogError("GeometricMachine: 'correctSequence' está vazia. Preencha no Inspector.", this);
            return false;
        }

        foreach (int id in correctSequence)
        {
            if (id < 0 || id >= shapes.Count)
            {
                Debug.LogError("GeometricMachine: a sequência tem o ID " + id + ", mas a lista 'shapes' só vai de 0 a " + (shapes.Count - 1) + ".", this);
                return false;
            }
        }

        for (int i = 0; i < shapes.Count; i++)
        {
            if (shapes[i].prefab == null)
            {
                Debug.LogError("GeometricMachine: a figura " + i + " (" + shapes[i].displayName + ") está sem prefab.", this);
                return false;
            }

            if (shapes[i].prefab.GetComponent<GeometricTarget>() == null)
            {
                Debug.LogError("GeometricMachine: o prefab da figura " + i + " (" + shapes[i].displayName + ") não tem o script GeometricTarget.", this);
                return false;
            }
        }

        if (billboardSlots == null || billboardSlots.Count < correctSequence.Count)
        {
            Debug.LogWarning("GeometricMachine: há menos slots no outdoor do que shapes na sequência.", this);
        }

        // Slots precisam ser objetos da cena (Hierarchy). Se for um prefab do Project,
        // o script trocaria o sprite do próprio prefab.
        if (billboardSlots != null)
        {
            for (int i = 0; i < billboardSlots.Count; i++)
            {
                SpriteRenderer slot = billboardSlots[i];
                if (slot != null && !slot.gameObject.scene.IsValid())
                {
                    Debug.LogError("GeometricMachine: o slot " + i + " do outdoor aponta para um PREFAB do Project (" + slot.name + "). Arraste um objeto da Hierarchy.", this);
                    return false;
                }
            }
        }

        return true;
    }

    void ShowSilhouettesOnBillboard()
    {
        for (int i = 0; i < correctSequence.Count; i++)
        {
            if (i >= billboardSlots.Count || billboardSlots[i] == null) continue;

            Sprite overrideSprite = (slotSilhouetteOverrides != null && i < slotSilhouetteOverrides.Count)
                ? slotSilhouetteOverrides[i]
                : null;

            billboardSlots[i].sprite = overrideSprite != null
                ? overrideSprite
                : shapes[correctSequence[i]].silhouette;
        }
    }

    // ==========================================
    // ANIMATION EVENT
    // Coloque "AtirarFormaAleatoria" no frame da animação da máquina em que ela dispara.
    // Cada vez que a animação toca, uma figura sai.
    // ==========================================
    // Kept as a compatibility callback for existing Unity Animation Events.
    public void AtirarFormaAleatoria()
    {
        if (puzzleCompleted || !configurationValid) return;
        if (shotPoint == null) return;

        int selectedShapeId = SelectShapeId();
        GameObject spawnedShape = Instantiate(shapes[selectedShapeId].prefab, shotPoint.position, Quaternion.identity);

        // A máquina define o ID, então não há como o ID do prefab destoar da lista
        GeometricTarget shapeScript = spawnedShape.GetComponent<GeometricTarget>();
        if (shapeScript != null)
        {
            shapeScript.parentMachine = this;
            shapeScript.shapeId = selectedShapeId;
        }

        Rigidbody2D rb = spawnedShape.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = new Vector2(shotForce, rb.velocity.y);
        }
    }

    int SelectShapeId()
    {
        if (expectedShapeChance > 0f && Random.value < expectedShapeChance)
        {
            return correctSequence[currentSequenceIndex];
        }

        return Random.Range(0, shapes.Count);
    }

    // Chamada pela figura quando o Otto soca ela
    public void RegisterHit(int hitShapeId, PlayerHealth player, float hitPositionX)
    {
        if (puzzleCompleted || !configurationValid) return;

        if (hitShapeId == correctSequence[currentSequenceIndex])
        {
            RevealSlot(currentSequenceIndex);
            currentSequenceIndex++;

            if (currentSequenceIndex >= correctSequence.Count)
            {
                CompletePuzzle();
            }
        }
        else
        {
            // Errou: o progresso é mantido, mas o Otto perde 1 de vida
            if (player != null) player.TakeDamage(hitPositionX, true);
        }
    }

    // Chamado por um GeometricTarget quando ele congela uma platform.
    public void RegisterBlockedPlatform(PlatformQuiz platform)
    {
        if (platform != null) blockedPlatforms.Add(platform);
    }

    // Troca a silhouette/texto pela imagem da figura
    void RevealSlot(int index)
    {
        if (index >= billboardSlots.Count || billboardSlots[index] == null) return;
        billboardSlots[index].sprite = shapes[correctSequence[index]].revealedShape;
    }

    void CompletePuzzle()
    {
        puzzleCompleted = true;

        if (questaoVinculada != null) questaoVinculada.RegistrarProgresso();

        // Para a animação (e com ela, os tiros)
        if (animator != null) animator.enabled = false;
        if (spriteRenderer != null && disabledSprite != null) spriteRenderer.sprite = disabledSprite;

        // Retira o efeito de cancelamento dos tiros desta máquina. A
        // platform continua parada até o Otto voltar a pisar nela.
        foreach (PlatformQuiz platform in blockedPlatforms)
        {
            if (platform != null) platform.ReleaseGeometricBlock(this);
        }
        blockedPlatforms.Clear();

        onComplete?.Invoke();
    }
}