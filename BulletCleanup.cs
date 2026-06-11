using UnityEngine;

public class BulletCleanup : MonoBehaviour
{
    void Start()
    {
        // Destroy this object exactly 5 seconds after it spawns
        Destroy(gameObject, 5f);
    }
}