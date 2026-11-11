using UnityEngine;

namespace CookWorld
{
    /// <summary>Invisible trigger: after a fall, Kleja respawns at the last checkpoint passed.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        public Vector2 spawnPoint;

        void Awake() => GetComponent<Collider2D>().isTrigger = true;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (GameManager.Instance && other.GetComponentInParent<PlayerController>() != null)
                GameManager.Instance.RespawnPoint = spawnPoint;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.8f);
            Gizmos.DrawWireSphere(spawnPoint, 0.25f);
        }
    }
}
