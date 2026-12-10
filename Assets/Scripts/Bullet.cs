using UnityEditor.EditorTools;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [HideInInspector] public PlayerAgent owner;
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"Bala tocou: {other.name} | tag: {other.tag} | owner: {(owner != null ? owner.name : "NULL")}");

        if (other.CompareTag("Enemy"))
        {
            owner?.OnBulletHitEnemy();
        }
        else if (other.CompareTag("Wall"))
        {
            owner?.OnBulletHitWall();
        }
        Destroy(gameObject);
    }
}
