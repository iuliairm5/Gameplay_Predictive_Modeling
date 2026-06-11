using UnityEngine;

public class PlayerMetrics : MonoBehaviour
{
    private int totalHits = 0;
    private float survivalTime = 0f;

    // NEW METRIC
    private bool hasBeenHit = false; 
    private float timeToFirstHit = 0f;

    void Update()
    {
        // Keep track of how many seconds the test has been running
        survivalTime += Time.deltaTime;
    }

    // This triggers automatically when Unity Physics detects a crash
    void OnCollisionEnter(Collision collision)
    {
        // Did a bullet hit us? (Checking if the object name contains "Bullet")
        if (collision.gameObject.name.Contains("Bullet"))
        {
            totalHits++;

            // RECORD TIME TO FIRST HIT
            if (!hasBeenHit)
            {
                hasBeenHit = true;
                timeToFirstHit = survivalTime;
                Debug.Log($"⏱️ [METRICS] FIRST HIT at {timeToFirstHit:F2} seconds!");
            }

            Debug.Log($"[METRICS] Hit by Sniper! | Total Hits: {totalHits}");
            
            // Destroy the bullet so it doesn't push the player across the room
            //Destroy(collision.gameObject);
        }
    }
    void OnDestroy()
    {
        Debug.Log($"[FINAL STATS] Total Hits Taken: {totalHits}");
    }
}