using System;
using UnityEngine;

public class PlayerData : MonoBehaviour
{
    public static PlayerData instance;
    public int totalPoints;
    public int health = 10;

    [Header("Player Numeric Value")]
    public int basePlayerValue = 8;
    public int playerValueBonus = 0;

    [Header("Bonus Timer")]
    [Tooltip("Duração total do bônus dos frutos em segundos")]
    public float bonusDuration = 8f;
    [Tooltip("Quantos segundos finais o indicador deve piscar avisando que vai acabar")]
    public float bonusWarningTime = 3f;

    public float BonusTimeRemaining { get; private set; } = 0f;
    public bool IsBonusExpiring => playerValueBonus != 0 && BonusTimeRemaining > 0f && BonusTimeRemaining <= bonusWarningTime;

    // Valor final usado pela gangorra, blocos, etc. (Ex: 8 + 5 = 13)
    public int CurrentPlayerValue => basePlayerValue + playerValueBonus;

    // Dispara (bonusAtual, valorTotalAtual) sempre que o valor mudar
    public event Action<int, int> OnPlayerValueChanged;

    // A ordem do enum é a ordem em que a tecla Q percorre os modos
    public enum MathOperation { Sum, Sub, Multi, Div }

    [Header("Ammo & Multiplier")]
    public int universalAmmo = 15;
    public int currentMultiplier = 1;

    [Header("Unlocked Operations")]
    public bool unlockedSum = true;
    public bool unlockedSub = false;
    public bool unlockedMulti = false;
    public bool unlockedDiv = false;

    [Header("Current Active Mode")]
    public MathOperation currentMode = MathOperation.Sum;

    void Awake()
    {
        instance = this;
    }

    void Update()
    {
        SwitchWeaponWithKeyboard();
        UpdateBonusTimer();
    }

    private void UpdateBonusTimer()
    {
        if (playerValueBonus == 0 || BonusTimeRemaining <= 0f) return;

        BonusTimeRemaining -= Time.deltaTime;
        if (BonusTimeRemaining <= 0f)
        {
            ResetValueBonus();
        }
    }

    public void AddValueBonus(int amount)
    {
        playerValueBonus += amount;

        // Renova o tempo se houver bônus ativo; zera o timer se a soma resultar em 0
        BonusTimeRemaining = playerValueBonus != 0 ? bonusDuration : 0f;

        OnPlayerValueChanged?.Invoke(playerValueBonus, CurrentPlayerValue);
    }

    public void ResetValueBonus()
    {
        playerValueBonus = 0;
        BonusTimeRemaining = 0f;
        OnPlayerValueChanged?.Invoke(playerValueBonus, CurrentPlayerValue);
    }

    public bool IsUnlocked(MathOperation operation)
    {
        switch (operation)
        {
            case MathOperation.Sum: return unlockedSum;
            case MathOperation.Sub: return unlockedSub;
            case MathOperation.Multi: return unlockedMulti;
            case MathOperation.Div: return unlockedDiv;
        }
        return false;
    }

    // Troca de operação apenas com Q, deixando o E livre para interagir/coletar
    private void SwitchWeaponWithKeyboard()
    {
        if (!Input.GetKeyDown(KeyCode.Q)) return;

        int total = Enum.GetValues(typeof(MathOperation)).Length;

        for (int i = 1; i <= total; i++)
        {
            MathOperation candidate = (MathOperation)(((int)currentMode + i) % total);
            if (IsUnlocked(candidate))
            {
                currentMode = candidate;
                return;
            }
        }
    }

    // Funções para os botões OnClick() na Unity
    public void SelectSum() { if (unlockedSum) currentMode = MathOperation.Sum; }
    public void SelectSub() { if (unlockedSub) currentMode = MathOperation.Sub; }
    public void SelectMulti() { if (unlockedMulti) currentMode = MathOperation.Multi; }
    public void SelectDiv() { if (unlockedDiv) currentMode = MathOperation.Div; }
}