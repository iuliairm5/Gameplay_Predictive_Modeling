using UnityEngine;
using Unity.Barracuda;
using System.Diagnostics; // NEEDED FOR MILLISECOND TRACKING
using Debug = UnityEngine.Debug; // Resolves naming conflicts

[RequireComponent(typeof(LineRenderer))]
public class TurretAI : MonoBehaviour
{
    [Header("Target & Brain")]
    public Rigidbody playerRb;
    public NNModel onnxModel;
    
    [Header("AI Settings")]
    public bool usePredictiveAiming = true; 

    [Header("Combat Settings")]
    public GameObject bulletPrefab; // The bullet we just made
    public float fireRate = 0.5f;   // Shoot every 0.5 seconds
    public float bulletSpeed = 25f; // How fast the bullet flies

    [Header("Metrics")]
    public int totalShotsFired = 0;
    private double totalInferenceTimeMs = 0;
    private int inferenceCount = 0;
    
    private float fireTimer = 0f;
    private IWorker worker;
    private LineRenderer laser;

    void Start()
    {
        Model model = ModelLoader.Load(onnxModel);
        worker = WorkerFactory.CreateWorker(WorkerFactory.Type.ComputePrecompiled, model);
        
        laser = GetComponent<LineRenderer>();
        laser.startWidth = 0.1f;
        laser.endWidth = 0.1f;
        laser.material = new Material(Shader.Find("Sprites/Default")); 
    }

    void Update()
    {
        if (playerRb == null) return;

        Vector3 currentPos = playerRb.transform.position;
        Vector3 aimPoint = currentPos; 

        if (usePredictiveAiming)
        {
            //float[] currentState = new float[] {
            //    currentPos.x, currentPos.z,
            //    playerRb.velocity.x, playerRb.velocity.z
            //};
            // 1. SHRINK THE INPUTS (Divide by 20)
            float[] currentState = new float[] {
                currentPos.x / 20f, 
                currentPos.z / 20f,
                playerRb.velocity.x / 20f, 
                playerRb.velocity.z / 20f
            };

            Tensor inputTensor = new Tensor(1, 4, currentState);

            // --- METRIC: START STOPWATCH ---
            Stopwatch sw = new Stopwatch();
            sw.Start();

            worker.Execute(inputTensor);
            Tensor outputTensor = worker.PeekOutput();

            // --- METRIC: STOP STOPWATCH ---
            sw.Stop();
            totalInferenceTimeMs += sw.Elapsed.TotalMilliseconds;
            inferenceCount++;


            //worker.Execute(inputTensor);
            //sTensor outputTensor = worker.PeekOutput();

            // 2. EXPAND THE OUTPUTS (Multiply by 20)
            float predictedX = outputTensor[0] * 20f;
            float predictedZ = outputTensor[1] * 20f;

            //aimPoint = new Vector3(outputTensor[0], currentPos.y, outputTensor[1]);
            //aimPoint = new Vector3(predictedX, currentPos.y, predictedZ);
            // CHANGE THIS LINE: Use transform.position.y so it shoots level, not at the floor!
            aimPoint = new Vector3(predictedX, transform.position.y, predictedZ);

            inputTensor.Dispose();
            outputTensor.Dispose();
        }

        // AIM THE TURRET
        transform.LookAt(aimPoint);

        // DRAW LASER
        laser.SetPosition(0, transform.position);
        laser.SetPosition(1, aimPoint);
        laser.startColor = usePredictiveAiming ? Color.red : Color.blue;
        laser.endColor = laser.startColor;

        // --- NEW: COMBAT LOGIC ---
        fireTimer += Time.deltaTime;
        if (fireTimer >= fireRate)
        {
            Shoot();
            fireTimer = 0f; // Reset timer
        }
    }

    void Shoot()
    {
        if (bulletPrefab == null) return;

        totalShotsFired++; // METRIC: COUNT SHOTS

        // THE FIX: Move the spawn point 1.5 units FORWARD so it spawns outside the Turret's body!
        Vector3 spawnPosition = transform.position + (transform.forward * 1.5f);

        // 1. Create a bullet exactly where the turret is
        //GameObject bullet = Instantiate(bulletPrefab, transform.position, transform.rotation);
        // Spawn the bullet at the new safe location
        GameObject bullet = Instantiate(bulletPrefab, spawnPosition, transform.rotation);
        
        // 2. Grab its physics component and shove it FORWARD
        Rigidbody bulletRb = bullet.GetComponent<Rigidbody>();
        if (bulletRb != null)
        {
            bulletRb.velocity = transform.forward * bulletSpeed;
        }
    }

    void OnDisable()
    {
        worker?.Dispose(); 
        
        // 1. ALWAYS print the shots fired, whether it's Dumb AI or Smart AI!
        Debug.Log($"[TURRET] Total Shots Fired: {totalShotsFired}");

        // 2. ONLY print the AI Latency if we actually used the Smart AI
        if (inferenceCount > 0)
        {
            double avgLatency = totalInferenceTimeMs / inferenceCount;
            Debug.Log($"[AI LATENCY] Average time to predict future: {avgLatency:F4} ms per frame.");
            //Debug.Log($"[TURRET] Total Shots Fired: {totalShotsFired}");
        }
    }
}