using UnityEngine;

namespace BreakOut08.Player
{
    /// <summary>
    /// Records a checkpoint when the player steps out of a stairwell onto a floor (§2.9: checkpoints are tied to
    /// entering a floor). The respawn point is this object's position and facing (into the room). Placed by
    /// Build Building in front of every stair arrival, real and dead-end alike.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CheckpointTrigger : MonoBehaviour
    {
        private const string PlayerTag = "Player";

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(PlayerTag))
                RespawnController.Record(transform.position + Vector3.up * 0.05f, transform.rotation);
        }
    }
}
