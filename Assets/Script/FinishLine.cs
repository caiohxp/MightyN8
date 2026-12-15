using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FinishLine : MonoBehaviour
{
    [Header("Finish Line Settings")]
    [Tooltip("Atraso em segundos antes de abrir a tela de nota (0 = abre imediatamente ao cruzar)")]
    public float delayBeforeResult = 0f;

    [Tooltip("Se marcado, trava o movimento e ataques do Otto ao cruzar a linha")]
    public bool lockPlayerMovement = true;

    private bool hasFinished = false;

    void Start()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasFinished) return;

        if (collision.CompareTag("Player") || collision.gameObject.layer == 9)
        {
            hasFinished = true;

            if (lockPlayerMovement)
            {
                LockPlayer(collision.gameObject);
            }

            if (delayBeforeResult > 0f)
            {
                StartCoroutine(FinishRoutine());
            }
            else
            {
                ShowResult();
            }
        }
    }

    private void LockPlayer(GameObject player)
    {
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health != null) health.onFinalPlatform = true;

        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        if (combat != null) combat.CancelAttacks();

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);

        Animator anim = player.GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetBool("walk", false);
            anim.SetBool("push", false);
        }
    }

    private IEnumerator FinishRoutine()
    {
        yield return new WaitForSeconds(delayBeforeResult);
        ShowResult();
    }

    private void ShowResult()
    {
        if (GameController.instance != null)
        {
            GameController.instance.CalcNota();
        }
        else
        {
            Debug.LogWarning("FinishLine: GameController.instance não encontrado na cena!", this);
        }
    }
}