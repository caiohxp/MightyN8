using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Controla a sequencia do puzzle: valida a ordem, da feedback e destroi as teclas no final.
public class SequenceKeyPuzzle : MonoBehaviour
{
    [System.Serializable] public class ProgressEvent : UnityEvent<int, int> { } // (current, total)

    [Header("Puzzle")]
    [SerializeField] private List<SequenceKey> keys = new List<SequenceKey>();
    [SerializeField] private List<int> requiredSequence = new List<int>(); // numeros na ordem correta

    [Header("Rules")]
    [SerializeField] private bool ignoreRepeatOnLastKey = true; // pisar de novo na ultima tecla certa nao conta como erro
    [SerializeField] private bool damageOnWrongStep = true; // errar tira 1 de vida do Otto

    [Header("Solve")]
    [SerializeField] private float solveDelay = 0.4f;   // pausa antes de comecar a quebrar
    [SerializeField] private float cascadeDelay = 0.12f; // atraso entre uma tecla e a proxima

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip stepClip;   // som de acerto (sobe de tom a cada acerto)
    [SerializeField] private AudioClip wrongClip;
    [SerializeField] private AudioClip solvedClip;

    [Header("Events")]
    public ProgressEvent onProgress;   // ligue ao quadro negro do HUD
    public UnityEvent onWrongStep;     // ligue aqui o dano no Otto, se quiser
    public UnityEvent onSolved;        // abrir porta, soltar chave, tremer a camera etc.

    private readonly List<SequenceKey> pressedOrder = new List<SequenceKey>();
    private SequenceKey lastCorrectKey;
    private int currentIndex;
    private bool solved;

    [Header("Questão da Prova")]
    public QuestionCollectible questaoVinculada;

    // Escala maior em semitons: do, re, mi, fa, sol, la, si, do
    private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11, 12 };

    private void Awake()
    {
        // Avisa no Console se alguma tecla da sequencia nao existe
        foreach (int required in requiredSequence)
        {
            bool found = keys.Exists(k => k != null && k.Number == required);
            if (!found)
                Debug.LogWarning($"[SequenceKeyPuzzle] No key with number {required} was found.", this);
        }
    }

    private void OnEnable()
    {
        foreach (SequenceKey key in keys)
            if (key != null) key.Stepped += HandleKeyStepped;
    }

    private void OnDisable()
    {
        foreach (SequenceKey key in keys)
            if (key != null) key.Stepped -= HandleKeyStepped;
    }

    private void HandleKeyStepped(SequenceKey key, PlayerMove player)
    {
        if (solved || requiredSequence.Count == 0) return;
        if (ignoreRepeatOnLastKey && key == lastCorrectKey) return;

        if (key.Number == requiredSequence[currentIndex])
        {
            key.SetState(SequenceKey.KeyState.Pressed);
            pressedOrder.Add(key);
            lastCorrectKey = key;

            PlayStepSound(currentIndex);
            currentIndex++;
            onProgress?.Invoke(currentIndex, requiredSequence.Count);

            if (currentIndex >= requiredSequence.Count)
                StartCoroutine(SolveRoutine());
        }
        else
        {
            HandleWrongStep(key, player);
        }
    }

    private void HandleWrongStep(SequenceKey wrongKey, PlayerMove player)
    {
        // Todas as teclas ja pisadas piscam em vermelho e o progresso volta ao zero
        foreach (SequenceKey pressed in pressedOrder)
            if (pressed != null) pressed.FlashWrong();

        wrongKey.FlashWrong();

        pressedOrder.Clear();
        currentIndex = 0;
        lastCorrectKey = null;

        if (damageOnWrongStep && player != null)
        {
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health != null) health.TakeDamage(wrongKey.transform.position.x, true);
        }

        PlayClip(wrongClip);
        onWrongStep?.Invoke();
        onProgress?.Invoke(0, requiredSequence.Count);
    }

    private IEnumerator SolveRoutine()
    {
        if (questaoVinculada != null) questaoVinculada.RegistrarProgresso();
        solved = true;
        yield return new WaitForSeconds(solveDelay);

        PlayClip(solvedClip);

        // Cascata: quebra na mesma ordem em que o Otto pisou
        for (int i = 0; i < pressedOrder.Count; i++)
        {
            if (pressedOrder[i] != null)
                pressedOrder[i].Break(i * cascadeDelay);
        }

        yield return new WaitForSeconds(pressedOrder.Count * cascadeDelay);
        onSolved?.Invoke();
    }

    // Util para reiniciar o puzzle (ex: quando o Otto morre e volta ao checkpoint)
    public void ResetPuzzle()
    {
        if (solved) return;

        foreach (SequenceKey pressed in pressedOrder)
            if (pressed != null) pressed.SetState(SequenceKey.KeyState.Idle);

        pressedOrder.Clear();
        currentIndex = 0;
        lastCorrectKey = null;
        onProgress?.Invoke(0, requiredSequence.Count);
    }

    private void PlayStepSound(int index)
    {
        if (audioSource == null || stepClip == null) return;

        int semitone = MajorScale[Mathf.Min(index, MajorScale.Length - 1)];
        audioSource.pitch = Mathf.Pow(2f, semitone / 12f);
        audioSource.PlayOneShot(stepClip);
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;

        audioSource.pitch = 1f;
        audioSource.PlayOneShot(clip);
    }
}