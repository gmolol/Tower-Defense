using UnityEngine;

// =====================================================
//  FaceMovement
//  Turns the enemy to face the direction it is walking.
//  Enemy.cs only moves the position, so without this
//  a real model would walk sideways.
// =====================================================

public class FaceMovement : MonoBehaviour
{
    public float turnSpeed = 10f;   // how fast it turns (higher = snappier)

    Vector3 lastPosition;
    bool firstMove = true;         //  face the path on first move

    void Start()
    {
        lastPosition = transform.position;
    }

    // runs after every Update, so Enemy.cs has already moved us this frame
    void LateUpdate()
    {
        // current way we moved since last frame
        Vector3 direction = transform.position - lastPosition;
        direction.y = 0f;   // ignore up/down so it doesn't tip over

        // only turn if we actually moved (standing still has no direction)
        if (direction.sqrMagnitude > 0.00000001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);

            if (firstMove)
            {
                // when enemies spawn, they face the path instantly
                transform.rotation = targetRotation;
                firstMove = false;
            }
            else
            {
                // already walking: turn smoothly around corners
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }
            
        }

        lastPosition = transform.position;
    }
}