using UnityEngine;

public class Bullet : MonoBehaviour
{
    [HideInInspector] public EnvController envController;
    [HideInInspector] public PlayerAgent owner;

    private void OnCollisionEnter(Collision col)
    {
        PlayerAgent victim = col.gameObject.GetComponentInParent<PlayerAgent>();

        if (victim!=null && owner!=null && envController!=null && victim.team!=owner.team)
        {
            envController.PlayerKilled(victim.team);
        }
        Destroy(gameObject);
    }
}
