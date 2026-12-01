using UnityEngine;
using TMPro;

public class GeometricFruit : InteractableCollectible
{
    [Header("Fruit Value")]
    [Tooltip("Quanto este fruto soma ao Otto (aceita valores positivos ou negativos)")]
    public int fruitValue = 2;

    [Header("Visual (Optional)")]
    [Tooltip("TextMeshPro no fruto para mostrar '+2', '+3', etc.")]
    public TMP_Text fruitValueText;

    protected override void Start()
    {
        base.Start();
        UpdateVisualText();
    }

    public void SetValue(int newValue)
    {
        fruitValue = newValue;
        UpdateVisualText();
    }

    private void UpdateVisualText()
    {
        if (fruitValueText != null)
        {
            fruitValueText.text = fruitValue >= 0 ? $"+{fruitValue}" : fruitValue.ToString();
        }
    }

    protected override void OnCollect(GameObject player)
    {
        if (PlayerData.instance != null)
        {
            PlayerData.instance.AddValueBonus(fruitValue);
        }
    }
}