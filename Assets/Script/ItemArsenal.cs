using UnityEngine;

public class ItemArsenal : InteractableCollectible
{
    public enum TipoItem { Municao, UnlockSoma, UnlockSubtracao, UnlockMultiplicacao, UnlockDivisao }

    [Header("Arsenal Settings")]
    public TipoItem tipoDoItem;
    public int quantidadeMunicao = 5;

    protected override bool RequiresSolidCollider => true;
    protected override bool FloatsAfterLanding => true;

    protected override void OnCollect(GameObject player)
    {
        if (PlayerData.instance == null) return;

        switch (tipoDoItem)
        {
            case TipoItem.Municao:
                PlayerData.instance.universalAmmo += quantidadeMunicao;
                break;
            case TipoItem.UnlockSoma:
                PlayerData.instance.unlockedSum = true;
                break;
            case TipoItem.UnlockSubtracao:
                PlayerData.instance.unlockedSub = true;
                break;
            case TipoItem.UnlockMultiplicacao:
                PlayerData.instance.unlockedMulti = true;
                break;
            case TipoItem.UnlockDivisao:
                PlayerData.instance.unlockedDiv = true;
                break;
        }
    }
}
