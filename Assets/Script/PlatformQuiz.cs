using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class PlatformQuiz : MonoBehaviour
{
    [Header("Lógica do Quiz")]
    [FormerlySerializedAs("respostaCorreta")]
    public bool correctAnswer;

    [Header("Configurações do Elevador")]
    [FormerlySerializedAs("pontoProximoAndar")]
    public Transform nextFloorPoint;
    [FormerlySerializedAs("velocidadeSubida")]
    public float ascentSpeed = 3f;

    [Header("Feedback Visual")]
    [Tooltip("Cor original da plataforma. Verde só é aplicado enquanto ela se move.")]
    public Color normalColor = Color.white;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sprite;
    private bool hasBeenSteppedOn = false;
    private Coroutine movementCoroutine;

    [Header("Questão da Prova")]
    public QuestionCollectible questaoVinculada;
    private bool questionProgressRegistered = false;

    // Quando um target geométrico acerta a plataforma, ela fica congelada até
    // a máquina correspondente ser resolvida e o Otto pisar nela novamente.
    private readonly HashSet<GeometricMachine> blockingMachines = new HashSet<GeometricMachine>();
    private bool blockedByTarget = false;
    private bool blockResolved = false;
    private bool movementPausedByTarget = false;
    private Transform playerParentBeforeRide;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) normalColor = sprite.color;
        if (rb != null) rb.bodyType = RigidbodyType2D.Kinematic;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.layer == 9 || collision.gameObject.CompareTag("Player"))
        {
            ContactPoint2D contact = collision.GetContact(0);
            bool steppedFromAbove = contact.normal.y < -0.5f;

            // Enquanto a máquina ainda não foi resolvida, a plataforma não
            // aceita uma nova pisada. Depois da resolução, uma nova entrada
            // do Otto é o gatilho para continuar o elevador.
            bool canStartMovement = blockedByTarget ? blockResolved : !hasBeenSteppedOn;
            if (steppedFromAbove && canStartMovement)
            {
                hasBeenSteppedOn = true;
                blockedByTarget = false;
                blockResolved = false;
                blockingMachines.Clear();
                StartCoroutine(AttachPlayerNextFrame(collision.transform));
                
                if (correctAnswer)
                {
                    // Resposta certa: sobe lisinho; verde indica movimento ativo.
                    if (!questionProgressRegistered && questaoVinculada != null)
                    {
                        questionProgressRegistered = true;
                        questaoVinculada.RegistrarProgresso();
                    }
                    StartAscent();
                }
                else
                {
                    // Resposta errada: vermelho e se move conforme o fluxo existente.
                    if (sprite != null) sprite.color = Color.red;
                    StartAscent();
                }
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        // Desgruda o Otto quando ele pular fora da plataforma
        if (collision.gameObject.layer == 9 || collision.gameObject.CompareTag("Player"))
        {
            RestorePlayerParent(collision.transform);
        }
    }

    void StartAscent()
    {
        movementPausedByTarget = false;
        if (movementCoroutine != null) StopCoroutine(movementCoroutine);
        movementCoroutine = StartCoroutine(MovePlatformUp());
    }

    void AttachPlayer(Transform playerTransform)
    {
        if (playerTransform == null || !gameObject.activeInHierarchy || !playerTransform.gameObject.activeInHierarchy) return;
        if (playerParentBeforeRide == null) playerParentBeforeRide = playerTransform.parent;
        playerTransform.SetParent(transform, true);
    }

    IEnumerator AttachPlayerNextFrame(Transform playerTransform)
    {
        yield return null;
        if (playerTransform != null && playerTransform.gameObject.activeInHierarchy && gameObject.activeInHierarchy)
            AttachPlayer(playerTransform);
    }

    void RestorePlayerParent(Transform playerTransform)
    {
        // Unity does not allow parenting changes while this platform is being
        // activated/deactivated. Wait until both objects are active instead.
        if (!gameObject.activeInHierarchy || playerTransform == null || !playerTransform.gameObject.activeInHierarchy) return;

        Transform originalParent = playerParentBeforeRide;
        playerParentBeforeRide = null;
        playerTransform.SetParent(originalParent != null && originalParent.gameObject.activeInHierarchy ? originalParent : null, true);
    }

    /// <summary>
    /// Congela a plataforma no ponto exato em que o target geométrico a atingiu.
    /// A plataforma só poderá ser retomada após a resolução da máquina e uma
    /// nova pisada do Otto.
    /// </summary>
    public void BlockByTarget(GeometricTarget target)
    {
        if (target == null || !target.blocksQuizPlatform) return;

        if (movementCoroutine != null)
        {
            StopCoroutine(movementCoroutine);
            movementCoroutine = null;
        }

        blockedByTarget = true;
        blockResolved = false;
        movementPausedByTarget = true;
        hasBeenSteppedOn = false;

        if (sprite != null) sprite.color = normalColor;

        if (target.parentMachine != null)
        {
            if (!target.parentMachine.IsPuzzleCompleted)
            {
                blockingMachines.Add(target.parentMachine);
                target.parentMachine.RegisterBlockedPlatform(this);
            }
            else
            {
                blockResolved = true;
            }
        }
        else
        {
            // Alvos criados fora de uma GeometricMachine não têm puzzle para
            // liberar o bloqueio; nesse caso a plataforma fica pronta para a
            // próxima pisada imediatamente após o impacto.
            blockResolved = true;
        }
    }

    /// <summary>
    /// Chamado pela máquina quando seu puzzle termina. Se mais de uma máquina
    /// tiver atingido a plataforma, todas precisam ser resolvidas.
    /// </summary>
    public void ReleaseGeometricBlock(GeometricMachine machine)
    {
        if (!blockedByTarget) return;

        if (machine != null) blockingMachines.Remove(machine);
        if (blockingMachines.Count == 0) blockResolved = true;
    }

    IEnumerator MovePlatformUp()
    {
        if (sprite != null && correctAnswer) sprite.color = Color.green;

        if (nextFloorPoint != null)
        {
            while (!movementPausedByTarget && Vector2.Distance(transform.position, nextFloorPoint.position) > 0.1f)
            {
                transform.position = Vector2.MoveTowards(transform.position, nextFloorPoint.position, ascentSpeed * Time.deltaTime);
                yield return null;
            }
        }

        movementCoroutine = null;
        if (sprite != null && correctAnswer) sprite.color = normalColor;
    }
}
