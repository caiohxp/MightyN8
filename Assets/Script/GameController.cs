using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameController : MonoBehaviour
{
    private bool jogoPausado = false;
    private bool telaFinalAberta = false;

    public static GameController instance;
    public GameObject gameOver;
    public GameObject aprovacao;
    public Transform notaAprovacao;
    public GameObject reprovacao;
    public GameObject pause;
    public Transform notaReprovacao;
    private TextMeshProUGUI notaText;

    void Awake()
    {
        instance = this;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (!telaFinalAberta && Input.GetKeyDown(KeyCode.Escape))
        {
            AlternarPausa();
        }
    }

    public void FecharJogo()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    public void AlternarPausa()
    {
        if (telaFinalAberta) return;

        jogoPausado = !jogoPausado;
        Time.timeScale = jogoPausado ? 0f : 1f;

        if (pause != null)
        {
            pause.SetActive(jogoPausado);
        }
    }

    public void ShowGameOver()
    {
        if (telaFinalAberta) return;

        telaFinalAberta = true;
        Time.timeScale = 0f;

        if (gameOver != null)
        {
            gameOver.SetActive(true);
        }
    }

    public void ChangeScene(string lvlgame)
    {
        Time.timeScale = 1f;

        if (lvlgame.Equals("fase2") && PlayerData.instance != null)
        {
            PlayerData.instance.totalPoints = 0;
            DontDestroyOnLoad(PlayerData.instance.gameObject);
        }

        SceneManager.LoadScene(lvlgame);
    }

    public void CalcNota()
    {
        if (telaFinalAberta) return;

        telaFinalAberta = true;
        Time.timeScale = 0f;

        // Pega todas as questões da fase (o 'true' inclui objetos desativados)
        QuestionCollectible[] questoesDaFase = FindObjectsOfType<QuestionCollectible>(true);

        float pontosObtidos = 0f;
        float pontosTotais = 0f;

        foreach (QuestionCollectible questao in questoesDaFase)
        {
            pontosObtidos += questao.PontuacaoObtida;
            pontosTotais += questao.valorDaQuestao;

            Debug.Log($"[Prova] {questao.name}: {questao.ObjetivosConcluidos}/{questao.totalObjetivos} -> {questao.PontuacaoObtida:0.00}/{questao.valorDaQuestao:0.00}");
        }

        // Normaliza sempre para escala 0 a 10 (se a soma das questões já for 10, o valor é exato)
        float nota = pontosTotais > 0f ? (pontosObtidos / pontosTotais) * 10f : 0f;
        nota = Mathf.Clamp(nota, 0f, 10f);

        if (nota >= 7f)
        {
            if (aprovacao != null) aprovacao.SetActive(true);
            if (notaAprovacao != null)
            {
                notaText = notaAprovacao.GetComponentInChildren<TextMeshProUGUI>();
                if (notaText != null) notaText.text = nota.ToString("0.00");
            }
        }
        else
        {
            if (reprovacao != null) reprovacao.SetActive(true);
            if (notaReprovacao != null)
            {
                notaText = notaReprovacao.GetComponentInChildren<TextMeshProUGUI>();
                if (notaText != null) notaText.text = nota.ToString("0.00");
            }
        }
    }
}