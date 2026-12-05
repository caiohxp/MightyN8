using UnityEngine;

public class LevelKey : InteractableCollectible
{
    [HideInInspector]
    public Gate portaoAlvo;

    protected override bool RequiresSolidCollider => true;
    protected override bool FloatsAfterLanding => true;

    protected override void OnCollect(GameObject player)
    {
        if (portaoAlvo != null)
        {
            portaoAlvo.AbrirPortao();
        }
    }
}
