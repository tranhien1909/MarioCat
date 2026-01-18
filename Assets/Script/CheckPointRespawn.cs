using UnityEngine;

public class CheckpointRespawn : MonoBehaviour
{
    public int respawnIndex;

    private void OnTriggerEnter2D(Collider2D other)
    {
        var health                 = other.GetComponent<PlayerHealth>();
        if (health == null) health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        health.SetRespawnIndex(respawnIndex);


    }
}