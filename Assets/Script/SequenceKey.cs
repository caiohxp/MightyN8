using System.Collections;
using TMPro;
using UnityEngine;

// Tecla numerada que flutua, quica o Otto quando pisada por cima e se quebra no final do puzzle.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class SequenceKey : MonoBehaviour
{
    public enum KeyState { Idle, Pressed, Wrong }

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer; // sprite da tecla (filho "Visual")
    [SerializeField] private Transform visual;              // filho que sofre o squash (normalmente o mesmo do sprite)
    [SerializeField] private TMP_Text numberText;           // TextMeshPro 3D (nao o de UI), filho do Visual

    [Header("Number")]
    [SerializeField] private int number = 1;

    [Header("Floating")]
    [SerializeField] private float bobAmplitude = 0.12f;
    [SerializeField] private float bobSpeed = 1.5f;

    [Header("Bounce")]
    [SerializeField] private float bounceForce = 14f;   // forca fixa para o salto sempre alcancar a proxima tecla
    [SerializeField] private float stepCooldown = 0.2f; // evita contar dois pisos no mesmo toque

    [Header("Press Animation")]
    [SerializeField] private float pressDuration = 0.35f;
    [SerializeField] private float pressDepth = 0.15f;
    [SerializeField] private float squashAmount = 0.25f;
    [SerializeField] private AnimationCurve pressCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.15f, 1f),
        new Keyframe(0.4f, -0.25f),
        new Keyframe(0.7f, 0.08f),
        new Keyframe(1f, 0f));

    [Header("State Colors")]
    [SerializeField] private Color idleColor = Color.white;
    [SerializeField] private Color pressedColor = new Color(0.6f, 1f, 0.6f);
    [SerializeField] private Color wrongColor = new Color(1f, 0.5f, 0.5f);
    [SerializeField] private Color textIdleColor = new Color(0.1f, 0.15f, 0.35f);
    [SerializeField] private Color textPressedColor = new Color(0.1f, 0.5f, 0.1f);
    [SerializeField] private Color textWrongColor = new Color(0.7f, 0.1f, 0.1f);

    [Header("Break")]
    [SerializeField] private GameObject breakEffectPrefab; // prefab com um ParticleSystem
    [SerializeField] private bool useSpriteAsParticle = true; // usa o sprite da tecla como particula
    [SerializeField] private float breakShrinkTime = 0.15f;

    public int Number => number;
    public KeyState State { get; private set; }

    // O puzzle escuta este evento para saber quando o Otto pisou na tecla
    public event System.Action<SequenceKey> Stepped;

    private Rigidbody2D rb;
    private Collider2D keyCollider;
    private Vector2 startPosition;
    private float bobPhase;
    private float lastStepTime = -10f;
    private bool breaking;
    private Vector3 visualBaseScale;
    private Vector3 visualBaseLocalPosition;
    private Coroutine pressRoutine;
    private Coroutine flashRoutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        keyCollider = GetComponent<Collider2D>();

        // Kinematic: nao cai, mas empurra e carrega o Otto normalmente
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        startPosition = rb.position;
        bobPhase = Random.Range(0f, Mathf.PI * 2f); // cada tecla balanca em uma fase diferente

        if (visual == null && spriteRenderer != null)
            visual = spriteRenderer.transform;

        if (visual != null)
        {
            visualBaseScale = visual.localScale;
            visualBaseLocalPosition = visual.localPosition;
        }

        SetNumber(number);
        SetState(KeyState.Idle);
    }

    private void FixedUpdate()
    {
        // Flutuacao suave em Y (o collider acompanha o movimento)
        float offset = Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobAmplitude;
        rb.MovePosition(startPosition + Vector2.up * offset);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (breaking || Time.time < lastStepTime + stepCooldown) return;

        // So conta se quem pisou foi o Otto
        PlayerMove player = collision.collider.GetComponentInParent<PlayerMove>();
        if (player == null) return;

        // A normal do contato aponta do Otto para a tecla: para baixo (y < 0) = pisou por cima
        bool fromAbove = false;
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y < -0.5f)
            {
                fromAbove = true;
                break;
            }
        }
        if (!fromAbove) return;

        lastStepTime = Time.time;

        // Quique: mantem a velocidade horizontal e define a vertical
        Rigidbody2D playerRb = collision.rigidbody;
        if (playerRb != null)
            playerRb.velocity = new Vector2(playerRb.velocity.x, bounceForce);

        PlayPressAnimation();
        Stepped?.Invoke(this);
    }

    public void SetNumber(int newNumber)
    {
        number = newNumber;
        if (numberText != null)
            numberText.text = number.ToString();
    }

    public void SetState(KeyState newState)
    {
        State = newState;

        Color spriteColor = idleColor;
        Color textColor = textIdleColor;

        if (newState == KeyState.Pressed)
        {
            spriteColor = pressedColor;
            textColor = textPressedColor;
        }
        else if (newState == KeyState.Wrong)
        {
            spriteColor = wrongColor;
            textColor = textWrongColor;
        }

        if (spriteRenderer != null) spriteRenderer.color = spriteColor;
        if (numberText != null) numberText.color = textColor;
    }

    // Pisca em vermelho e volta ao normal
    public void FlashWrong(float duration = 0.35f)
    {
        if (breaking) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashWrongRoutine(duration));
    }

    // Quebra a tecla (delay serve para fazer a cascata)
    public void Break(float delay = 0f)
    {
        if (breaking) return;
        breaking = true;
        StartCoroutine(BreakRoutine(delay));
    }

    private void PlayPressAnimation()
    {
        if (pressRoutine != null) StopCoroutine(pressRoutine);
        pressRoutine = StartCoroutine(PressRoutine());
    }

    private IEnumerator PressRoutine()
    {
        float time = 0f;
        while (time < pressDuration)
        {
            time += Time.deltaTime;
            ApplyPress(pressCurve.Evaluate(time / pressDuration));
            yield return null;
        }

        ApplyPress(0f);
        pressRoutine = null;
    }

    // press > 0 afunda e achata; press < 0 estica (efeito de mola)
    private void ApplyPress(float press)
    {
        if (visual == null) return;

        visual.localScale = new Vector3(
            visualBaseScale.x * (1f + press * squashAmount * 0.5f),
            visualBaseScale.y * (1f - press * squashAmount),
            visualBaseScale.z);

        visual.localPosition = visualBaseLocalPosition + Vector3.down * (press * pressDepth);
    }

    private IEnumerator FlashWrongRoutine(float duration)
    {
        SetState(KeyState.Wrong);
        yield return new WaitForSeconds(duration);
        SetState(KeyState.Idle);
        flashRoutine = null;
    }

    private IEnumerator BreakRoutine(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        keyCollider.enabled = false; // a partir daqui o Otto cai para o chao
        SpawnBreakEffect();

        if (numberText != null)
            numberText.gameObject.SetActive(false);

        // Cresce um pouquinho e some (pop)
        if (visual != null)
        {
            Vector3 startScale = visual.localScale;
            float time = 0f;
            while (time < breakShrinkTime)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / breakShrinkTime);
                visual.localScale = startScale * ((1f + 0.2f * Mathf.Sin(k * Mathf.PI)) * (1f - k));
                yield return null;
            }
        }

        Destroy(gameObject);
    }

    private void SpawnBreakEffect()
    {
        if (breakEffectPrefab == null) return;

        GameObject effect = Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);

        // Usa a propria imagem da tecla como particula (pedacos da tecla caindo)
        if (useSpriteAsParticle && spriteRenderer != null)
        {
            ParticleSystem ps = effect.GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.mode = ParticleSystemAnimationMode.Sprites;
                sheet.AddSprite(spriteRenderer.sprite);
            }
        }

        Destroy(effect, 3f);
    }
}