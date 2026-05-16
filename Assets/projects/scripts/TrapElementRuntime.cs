using UnityEngine;

public class TrapElementRuntime : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        NotifyPlayer(other);
    }

    private void OnTriggerStay(Collider other)
    {
        NotifyPlayer(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        NotifyPlayer(collision.collider);
    }

    private void OnCollisionStay(Collision collision)
    {
        NotifyPlayer(collision.collider);
    }

    private void NotifyPlayer(Collider other)
    {
        if (other == null)
            return;

        GridMovement gridMovement = other.GetComponent<GridMovement>();
        if (gridMovement == null)
            gridMovement = other.GetComponentInParent<GridMovement>();

        if (gridMovement != null)
            gridMovement.HandleTrapCollision(this);
    }
}
