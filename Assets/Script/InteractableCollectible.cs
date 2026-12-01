using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public abstract class InteractableCollectible : MonoBehaviour
{
    [Header("Interaction [ E ]")]
    [Tooltip("GameObject filho com o texto/ícone 'Aperte E para coletar'")]
    public GameObject interactionPrompt;
    public bool destroyOnCollect = true;

    public event Action OnCollected;

    // Mantém o collider sólido intacto em itens com gravidade (que caem no chão)
    protected virtual bool RequiresSolidCollider => false;

    private bool isPlayerNearby = false;
    private bool isCollected = false;
    private GameObject currentPlayer;

    protected virtual void Start()
    {
        if (!RequiresSolidCollider)
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        if (interactionPrompt != null) interactionPrompt.SetActive(false);
    }

    protected virtual void Update()
    {
        if (isPlayerNearby && !isCollected && Input.GetKeyDown(KeyCode.E))
        {
            Collect();
        }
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

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (isCollected) return;

        if (collision.gameObject.layer == 9 || collision.CompareTag("Player"))
        {
            isPlayerNearby = true;
            currentPlayer = collision.gameObject;
            if (interactionPrompt != null) interactionPrompt.SetActive(true);
        }
    }

    protected virtual void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject.layer == 9 || collision.CompareTag("Player"))
        {
            isPlayerNearby = false;
            currentPlayer = null;
            if (interactionPrompt != null) interactionPrompt.SetActive(false);
        }
    }
}