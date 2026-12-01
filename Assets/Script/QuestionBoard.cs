using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Coloque este script no quadro (quadro negro) do HUD e arraste o texto dele.
// Preencha só o campo do tipo de texto que você usa (TextMeshPro ou Text normal).
public class QuestionBoard : MonoBehaviour
{
    public static QuestionBoard instance;

    [Header("Texto do quadro (use um dos dois)")]
    public TMP_Text textoTMP;
    public Text textoLegado;

    [TextArea(1, 4)]
    [Tooltip("O que o quadro mostra antes de pegar qualquer questão. Deixe vazio para começar em branco.")]
    public string textoInicial = "";

    void Awake()
    {
        instance = this;
        DefinirTexto(textoInicial);
    }

    // Chamada pelo coletável. Mostra só o texto da pergunta
    public void ShowQuestion(string pergunta)
    {
        DefinirTexto(pergunta);
    }

    void DefinirTexto(string texto)
    {
        if (textoTMP != null) textoTMP.text = texto;
        if (textoLegado != null) textoLegado.text = texto;
    }
}