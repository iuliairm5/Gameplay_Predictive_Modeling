using UnityEngine;
using System.IO; // Required for writing files

public class PlayerLogger : MonoBehaviour
{
    private Rigidbody rb;
    private StreamWriter dataWriter;
    private string logFilePath;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // 1. Create the CSV file inside your Unity project folder
        logFilePath = Application.dataPath + "/PlayerTrainingData.csv";
        
        // 2. Open the file to write (the 'false' means it overwrites old data each time you press play)
        dataWriter = new StreamWriter(logFilePath, false);
        
        // 3. Write the Header row so Python knows what the columns are
        dataWriter.WriteLine("PosX,PosZ,VelX,VelZ");
        dataWriter.Flush();

        Debug.Log("Recording started! Saving data to: " + logFilePath);
    }

    // We use FixedUpdate because it runs exactly 50 times per second, perfectly matching Unity's physics engine
    void FixedUpdate()
    {
        // 4. Capture the exact state of the player right now
        float posX = transform.position.x;
        float posZ = transform.position.z;
        float velX = rb.velocity.x;
        float velZ = rb.velocity.z;

        // 5. Format it as a comma-separated line
        string line = $"{posX},{posZ},{velX},{velZ}";

        // 6. Save it to the file
        dataWriter.WriteLine(line);
    }

    // This runs automatically when you stop pressing Play in Unity
    void OnApplicationQuit()
    {
        if (dataWriter != null)
        {
            dataWriter.Close();
            Debug.Log("Recording saved successfully!");
        }
    }
}