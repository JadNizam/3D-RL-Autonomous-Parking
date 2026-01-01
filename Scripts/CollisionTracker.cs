using UnityEngine;

public class CollisionTracker : MonoBehaviour
{
    public bool HasCollided { get; private set; }

    public void TriggerCollision(GameObject other)
    {
        HasCollided = true;
        Debug.Log("Collision with " + other.name);
    }

    public void ResetCollision()
    {
        HasCollided = false;
    }
}
