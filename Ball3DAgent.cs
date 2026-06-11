using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Random = UnityEngine.Random;
using System.IO;

public class Ball3DAgent : Agent
{
    [Header("Specific to Ball3D")]
    public GameObject ball;
    public ImaginationBrain worldModel;
	private StreamWriter dataWriter; 
    private string logFilePath; 
    private float[] lastObservation; 
    private const int OBS_SIZE = 8;
    [Tooltip("Whether to use vector observation. This option should be checked " +
        "in 3DBall scene, and unchecked in Visual3DBall scene. ")]
    public bool useVecObs;
    Rigidbody m_BallRb;
    // Track rotation manually to prevent Unity Gimbal Lock
    private float currentRotX = 0f;
    private float currentRotZ = 0f;
    EnvironmentParameters m_ResetParams;

    public override void Initialize()
    {
		m_BallRb = ball.GetComponent<Rigidbody>();
        m_ResetParams = Academy.Instance.EnvironmentParameters;
        
        // This tells the agent to automatically look on itself and find the Imagination Brain!
        worldModel = GetComponent<ImaginationBrain>();

        // Use GetInstanceID to ensure NO TWO BALLS use the same filename
		string uniqueID = gameObject.name + "_" + gameObject.GetInstanceID();
		logFilePath = Application.dataPath + "/" + uniqueID + "_Data.csv";
		dataWriter = new StreamWriter(logFilePath, false);
        
        dataWriter.WriteLine("S0,S1,S2,S3,S4,S5,S6,S7,A0,A1,Reward,NS0,NS1,NS2,NS3,NS4,NS5,NS6,NS7");
        dataWriter.Flush();
        
        SetResetParameters();
    }

    // This runs every single frame to listen for your keyboard
    void Update()
    {
        // When you press the Spacebar...
        if (Input.GetKeyDown(KeyCode.Space))
        {
            // ...apply a random, violent shove to the ball!
            float randomWindX = Random.Range(-5f, 5f);
            float randomWindZ = Random.Range(-5f, 5f);
            
            m_BallRb.AddForce(new Vector3(randomWindX, 0f, randomWindZ), ForceMode.VelocityChange);
            Debug.Log("Whoosh! Applied Wind Disturbance.");
        }
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        if (useVecObs)
        {
            sensor.AddObservation(gameObject.transform.rotation.z);
            sensor.AddObservation(gameObject.transform.rotation.x);
            sensor.AddObservation(ball.transform.position - gameObject.transform.position);
            sensor.AddObservation(m_BallRb.velocity);
        }
    }

    public override void OnActionReceived(ActionBuffers actionBuffers)
    {
		
		//Debug.Log("Action Received: " + actionBuffers.ContinuousActions[0]);
        // 1. CAPTURE STATE BEFORE (S_t)
    // We store this in an array to write it later
    float s0 = gameObject.transform.localRotation.z; // Platform Rot Z
    float s1 = gameObject.transform.localRotation.x; // Platform Rot X
    float s2 = ball.transform.localPosition.x;       // Ball Pos X
    float s3 = ball.transform.localPosition.y;       // Ball Pos Y
    float s4 = ball.transform.localPosition.z;       // Ball Pos Z
    float s5 = m_BallRb.velocity.x;                  // Ball Vel X
    float s6 = m_BallRb.velocity.y;                  // Ball Vel Y
    float s7 = m_BallRb.velocity.z;                  // Ball Vel Z

    // 2. APPLY THE ACTION (A_t)
    var actionZ = 5f * Mathf.Clamp(actionBuffers.ContinuousActions[0], -1f, 1f);
    var actionX = 5f * Mathf.Clamp(actionBuffers.ContinuousActions[1], -1f, 1f);
    
    //gameObject.transform.Rotate(new Vector3(0, 0, 1), actionZ);
    //gameObject.transform.Rotate(new Vector3(1, 0, 0), actionX);

    // 3. MANUAL TRACKING & CLAMPING (No more Gimbal Lock!)
    currentRotZ += actionZ;
    currentRotX += actionX;

    currentRotZ = Mathf.Clamp(currentRotZ, -15f, 15f);
    currentRotX = Mathf.Clamp(currentRotX, -15f, 15f);

    // 4. APPLY FLAWLESSLY
    gameObject.transform.localRotation = Quaternion.Euler(currentRotX, 0f, currentRotZ);

    // --- THE PHYSICAL LIMITER ---
    // Prevent the platform from catapulting the ball by hard-capping the tilt at 15 degrees
    //Vector3 currentRot = gameObject.transform.localEulerAngles;

    // Convert Unity's 360-degree angles to normal -180 to 180 angles
    //float rotX = (currentRot.x > 180) ? currentRot.x - 360 : currentRot.x;
    //float rotZ = (currentRot.z > 180) ? currentRot.z - 360 : currentRot.z;

    // Hard clamp to a maximum 15-degree tilt
    //rotX = Mathf.Clamp(rotX, -15f, 15f);
    //rotZ = Mathf.Clamp(rotZ, -15f, 15f);

    // Apply the clamped rotation
    //gameObject.transform.localEulerAngles = new Vector3(rotX, 0f, rotZ);


    // 3. CAPTURE STATE AFTER (S_t+1) -> 8 Items
    float ns0 = gameObject.transform.localRotation.z; // Platform Rot Z Next
    float ns1 = gameObject.transform.localRotation.x; // Platform Rot X Next
    float ns2 = ball.transform.localPosition.x;       // Ball Pos X Next
    float ns3 = ball.transform.localPosition.y;       // Ball Pos Y Next
    float ns4 = ball.transform.localPosition.z;       // Ball Pos Z Next
    float ns5 = m_BallRb.velocity.x;                  // Ball Vel X Next
    float ns6 = m_BallRb.velocity.y;                  // Ball Vel Y Next
    float ns7 = m_BallRb.velocity.z;                  // Ball Vel Z Next

    // 4. LOG THE ENTIRE TRIPLET TO CSV
    // Format: S_t (0-6), Actions (0-1), Reward, Next_S (0-3)
    string line = $"{s0},{s1},{s2},{s3},{s4},{s5},{s6},{s7}," + 
                  $"{actionBuffers.ContinuousActions[0]},{actionBuffers.ContinuousActions[1]}," +
                  $"{GetCumulativeReward()}," +
                  $"{ns0},{ns1},{ns2},{ns3},{ns4},{ns5},{ns6},{ns7}";

    dataWriter.WriteLine(line);
    
    // Fall check logic
    // --- UPGRADED FALL CHECK ---
    // Now it checks the X axis, the Z axis, AND if it drops slightly below the platform
    /*if (Mathf.Abs(ball.transform.localPosition.x) > 2.5f || 
        Mathf.Abs(ball.transform.localPosition.z) > 2.5f || 
        ball.transform.localPosition.y < 0f) 
    {
        SetReward(-1f);
        EndEpisode();
    }*/
    // --- TRUE GRAVITY FALL CHECK ---
    // We ONLY end the episode if the ball physically falls below the platform.
    // Let the AI fight on the edges!
    if (ball.transform.localPosition.y < 0f) 
    {
        SetReward(-1f);
        EndEpisode();
    }
    }

    public override void OnEpisodeBegin()
    {
        /*gameObject.transform.rotation = new Quaternion(0f, 0f, 0f, 0f);
        gameObject.transform.Rotate(new Vector3(1, 0, 0), Random.Range(-10f, 10f));
        gameObject.transform.Rotate(new Vector3(0, 0, 1), Random.Range(-10f, 10f));
        m_BallRb.velocity = new Vector3(0f, 0f, 0f);
        ball.transform.position = new Vector3(Random.Range(-1.5f, 1.5f), 4f, Random.Range(-1.5f, 1.5f))
            + gameObject.transform.position;
        //Reset the parameters when the Agent is reset.
        SetResetParameters();
		
		*/
		// 1. Flatten the platform perfectly
        //gameObject.transform.rotation = Quaternion.identity; 
        // 1. Flatten the platform perfectly
        gameObject.transform.rotation = Quaternion.identity; 
        currentRotX = 0f; // Reset our tracker
        currentRotZ = 0f; // Reset our tracker
        
        // (Optional) Remove the Random.Range tilts for now so the AI gets a fair start
        // gameObject.transform.Rotate(new Vector3(1, 0, 0), Random.Range(-10f, 10f));
        // gameObject.transform.Rotate(new Vector3(0, 0, 1), Random.Range(-10f, 10f));

        // 2. Kill ALL ball momentum (both movement and spinning)
        m_BallRb.velocity = Vector3.zero;
        m_BallRb.angularVelocity = Vector3.zero; 

        // 3. Drop the ball perfectly in the center, slightly above the board
        ball.transform.position = new Vector3(0f, 4f, 0f) + gameObject.transform.position;
        
        SetResetParameters();
		
    }
    /* Old method (used before inserting world model)
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var continuousActionsOut = actionsOut.ContinuousActions;
        continuousActionsOut[0] = -Input.GetAxis("Horizontal");
        continuousActionsOut[1] = Input.GetAxis("Vertical");
    }
    */
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        // --- THE BULLETPROOF SAFETY NET ---
        if (worldModel == null)
        {
            worldModel = GetComponent<ImaginationBrain>();
            
            // If it is STILL null, it means the script is missing from the Inspector entirely
            if (worldModel == null)
            {
                Debug.LogError("CRITICAL: The ImaginationBrain script is NOT attached to this Agent! Please add it in the Inspector.");
                return; // Stop running to prevent the crash
            }
        }
        // ----------------------------------

        var continuousActionsOut = actionsOut.ContinuousActions;
		
		// --- THE GIVE UP SWITCH ---
        // If the ball is falling off the platform, stop moving and wait for the reset
        // Change 0.5f to 0f. The AI will only give up if the ball drops BELOW the platform's surface.
        if (ball.transform.localPosition.y < 0f)
        {
            continuousActionsOut[0] = 0f;
            continuousActionsOut[1] = 0f;
            return;
        }
		
        // 1. CAPTURE THE CURRENT REALITY (S_t)
        float[] currentState = new float[8];
        currentState[0] = gameObject.transform.localRotation.z;
        currentState[1] = gameObject.transform.localRotation.x;
        currentState[2] = ball.transform.localPosition.x;
        currentState[3] = ball.transform.localPosition.y;
        currentState[4] = ball.transform.localPosition.z;
        currentState[5] = m_BallRb.velocity.x;
        currentState[6] = m_BallRb.velocity.y;
        currentState[7] = m_BallRb.velocity.z;

        // 2. DEFINE THE IMAGINATION TEST
        // We will test 3 fake actions: Tilt Left (-1), Do Nothing (0), Tilt Right (1)
        // Test 5 different angles for both axes (-1 to 1)
        //float[] possibleActions = { -1f, -0.5f, 0f, 0.5f, 1f }; 
        //float[] possibleActions = { -1f, 0f, 1f };
        //float[] possibleActions = { -1f, -0.25f, 0f, 0.25f, 1f };

        // We now test: Gentle Counter-Tilt, Micro-Correction, Do Nothing, Micro-Correction, Gentle Tilt
        //float[] possibleActions = { -0.15f, -0.05f, 0f, 0.05f, 0.15f };

        // We now have Micro-Corrections (0.05), Normal Tilts (0.15), and Emergency Brakes (0.5)
        //float[] possibleActions = { -0.5f, -0.15f, -0.05f, 0f, 0.05f, 0.15f, 0.5f };
        //float[] possibleActions = { -0.1f, 0f, 0.1f };
        // Micro-corrections (0.05) and a stronger recovery tilt (0.2)
        //float[] possibleActions = { -0.2f, -0.05f, 0f, 0.05f, 0.2f };
        //float[] possibleActions = { -1f, -0.5f, -0.1f, 0f, 0.1f, 0.5f, 1f };
        // 9 Gears: Micro-nudges (0.05), Gentle (0.2), Strong (0.6), and OVERDRIVE (1.0)
        //float[] possibleActions = { -1f, -0.6f, -0.2f, -0.05f, 0f, 0.05f, 0.2f, 0.6f, 1f };
        float[] possibleActions = { -1f, -0.6f, -0.2f, -0.05f, 0f, 0.05f, 0.2f, 0.6f, 1f };
        


        // ==========================================
        // HEMISPHERE 1: ISOLATE LEFT/RIGHT (Z-Action)
        // ==========================================

        float bestActionZ = 0f;
        //float bestActionX = 0f;
        //float bestSafetyScore = float.MaxValue;
        float bestSafetyScoreZ = float.MaxValue;

        // 3. THE IMAGINATION LOOP (Testing a 5x5 grid = 25 possible futures!)
        /*foreach (float fakeZ in possibleActions)
        {
            foreach (float fakeX in possibleActions)
            {
                // Ask the brain for the 2D position
                //Vector2 predPos = worldModel.PredictFutureBallPosition(currentState, fakeZ, fakeX);
                // 1. Get the 4 hallucinated numbers
                float[] future = worldModel.PredictFuture(currentState, fakeZ, fakeX);
                float predPosX = future[0];
                float predPosZ = future[1];
                float predVelX = future[2];
                float predVelZ = future[3];

                // Calculate true distance from the center (0,0)
                //float distanceToCenter = predPos.magnitude; 
                // 2. Calculate Distance Penalty (How far from the center is it?)
                float distance = Mathf.Sqrt(predPosX * predPosX + predPosZ * predPosZ);

                //if (distanceToCenter < bestPredictedDistance)
                //{
                //    bestPredictedDistance = distanceToCenter;
                //    bestActionZ = fakeZ;
                //    bestActionX = fakeX;
                //}
                // 3. Calculate Speed Penalty (How fast is it moving?)
                float speed = Mathf.Sqrt(predVelX * predVelX + predVelZ * predVelZ);
                // 4. THE SAFETY EQUATION
                // This tells the AI: "Try to stay in the center, but DO NOT move too fast!"
                // You can tweak the 0.5f multiplier later to make it more or less aggressive.
                //float safetyScore = distance + (speed * 0.5f);

                // NEW!! Penalize large, violent tilts.
                //float actionSeverity = Mathf.Abs(fakeZ) + Mathf.Abs(fakeX);
                // 5. THE ULTIMATE SAFETY EQUATION
                // Distance is bad. Speed is bad. Violent movements are bad.
                //float safetyScore = distance + (speed * 0.5f) + (actionSeverity * 0.2f);


                // --- 4. THE TILT PENALTY (The Missing Link!) ---
                // currentState[0] and [1] are the current rotation.
                // We calculate if this fake action will make the board flatter, or more tilted.
                //float futureTiltZ = currentState[0] + (fakeZ * 0.05f); 
                //float futureTiltX = currentState[1] + (fakeX * 0.05f);
                float futureTiltZ = currentRotZ + (fakeZ * 5f); 
                float futureTiltX = currentRotX + (fakeX * 5f);
                //float tiltPenalty = Mathf.Abs(futureTiltZ) + Mathf.Abs(futureTiltX);
                float tiltPenalty = (Mathf.Abs(futureTiltZ) / 15f) + (Mathf.Abs(futureTiltX) / 15f);

                // 5. THE REBALANCED SAFETY EQUATION
                // - We multiply distance by 10 (The AI must panic if it leaves the center)
                // - We multiply speed by 2 (The AI should really try to slow it down)
                // - We multiply action severity by a TINY 0.01 (Moving is fine, just prefer smaller moves if possible)
                //float safetyScore = (distance * 10f) + (speed * 2f) + (tiltPenalty * 15f);
                float safetyScore = (distance * 20f) + (speed * 5f) + (tiltPenalty * 0.5f);

                // If this is the safest future we've imagined so far, save it!
                if (safetyScore < bestSafetyScore)
                {
                    bestSafetyScore = safetyScore;
                    bestActionZ = fakeZ;
                    bestActionX = fakeX;
                }
            }

        }*/

        foreach (float fakeZ in possibleActions)
        {
            // We pass 0f for X so we ONLY test the Left/Right movement!
            float[] future = worldModel.PredictFuture(currentState, fakeZ, 0f);
            float predPosX = future[0];
            float predVelX = future[2];

            // Use only the X position and X velocity
            //float distanceX = Mathf.Abs(predPosX);
            //float speedX = Mathf.Abs(predVelX);
            // 1. THE MAGIC TRICK: Linear Extrapolation (Look 0.5 seconds into the future)
            float projectedPosX = predPosX + (predVelX * 0.5f);
            float distanceX = Mathf.Abs(projectedPosX);
            
            // Calculate penalty using our manual tracker
            float futureTiltZ = currentRotZ + (fakeZ * 5f);
            float tiltPenaltyZ = Mathf.Abs(futureTiltZ) / 15f;

            //float safetyScoreZ = (distanceX * 20f) + (speedX * 5f) + (tiltPenaltyZ * 0.5f);
            //float safetyScoreZ = (distanceX * 10f) + (speedX * 10f) + (tiltPenaltyZ * 0.1f);
            // 3. The Brilliant Equation: NO MORE SPEED PENALTY! 
            // The projected distance naturally accounts for good vs bad momentum.
            float safetyScoreZ = (distanceX * 50f) + (tiltPenaltyZ * 0.1f);

            if (safetyScoreZ < bestSafetyScoreZ)
            {
                bestSafetyScoreZ = safetyScoreZ;
                bestActionZ = fakeZ;
            }
        }

        // ==========================================
        // HEMISPHERE 2: ISOLATE FRONT/BACK (X-Action)
        // ==========================================
        float bestActionX = 0f;
        float bestSafetyScoreX = float.MaxValue;

        foreach (float fakeX in possibleActions)
        {
            // We pass 0f for Z so we ONLY test the Front/Back movement!
            float[] future = worldModel.PredictFuture(currentState, 0f, fakeX);
            float predPosZ = future[1];
            float predVelZ = future[3];

            // Use only the Z position and Z velocity
            //float distanceZ = Mathf.Abs(predPosZ);
            //float speedZ = Mathf.Abs(predVelZ);
            // 1. THE MAGIC TRICK: Linear Extrapolation
            float projectedPosZ = predPosZ + (predVelZ * 0.5f);
            float distanceZ = Mathf.Abs(projectedPosZ);
            
            // Calculate penalty using our manual tracker
            float futureTiltX = currentRotX + (fakeX * 5f);
            float tiltPenaltyX = Mathf.Abs(futureTiltX) / 15f;

            //float safetyScoreX = (distanceZ * 20f) + (speedZ * 5f) + (tiltPenaltyX * 0.5f);
            //float safetyScoreX = (distanceZ * 10f) + (speedZ * 10f) + (tiltPenaltyX * 0.1f);
            // 3. The Brilliant Equation
            float safetyScoreX = (distanceZ * 50f) + (tiltPenaltyX * 0.1f);

            if (safetyScoreX < bestSafetyScoreX)
            {
                bestSafetyScoreX = safetyScoreX;
                bestActionX = fakeX;
            }
        }


        // 4. EXECUTE THE BEST FUTURE
        // The Agent now automatically executes the action it calculated to be safest
        //// Notice the minus signs! This flips the AI's physical controls.
        continuousActionsOut[0] = bestActionZ;
        continuousActionsOut[1] = bestActionX;

        // Add this right below where continuousActionsOut are assigned
        //Debug.Log($"AI Brain Chose -> Z: {bestActionZ}, X: {bestActionX} | Predicted Safety Score: {bestSafetyScore}");
    }
    public void SetBall()
    {
        //Set the attributes of the ball by fetching the information from the academy
        m_BallRb.mass = m_ResetParams.GetWithDefault("mass", 1.0f);
        var scale = m_ResetParams.GetWithDefault("scale", 1.0f);
        ball.transform.localScale = new Vector3(scale, scale, scale);
    }

    public void SetResetParameters()
    {
        SetBall();
    }
	
	private void OnApplicationQuit()
    {
        if (dataWriter != null)
        {
            dataWriter.Close(); // This releases the lock so you can open it next time
            dataWriter = null;
        }
    }
}
