using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 10f;
    private Rigidbody rb;

    void Start()
    {
        // Grab the physics component we added earlier
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        // Listen to the WASD or Arrow Keys
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");

        // Apply movement velocity
        Vector3 movement = new Vector3(moveX, 0f, moveZ).normalized * speed;
        
        // Keep the current Y velocity (falling/gravity) but change X and Z
        rb.velocity = new Vector3(movement.x, rb.velocity.y, movement.z);
    }
}