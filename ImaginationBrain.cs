using UnityEngine;
using Unity.Barracuda; // This is the engine that reads ONNX files

public class ImaginationBrain : MonoBehaviour
{
    [Header("Drop your world_model.onnx here")]
    public NNModel onnxModel;
    
    private IWorker worker;

    void Awake()
    {
        // 1. Unpack the ONNX file
        Model model = ModelLoader.Load(onnxModel);
        
        // 2. Create the "Worker" (The engine that runs the math)
        worker = WorkerFactory.CreateWorker(WorkerFactory.Type.ComputePrecompiled, model);
        Debug.Log("World Model successfully loaded into Unity's memory.");
    }

    // 3. The Imagination Function
    // We feed it the current reality + a fake action, and it returns the predicted future
    /*public Vector2 PredictFutureBallPosition(float[] currentState, float fakeActionZ, float fakeActionX)
    {
        // Combine the 8 states and 2 fake actions into one 10-item array
        float[] inputs = new float[10];
        for (int i = 0; i < 8; i++) 
        {
            inputs[i] = currentState[i];
        }
        inputs[8] = fakeActionZ;
        inputs[9] = fakeActionX;

        // Convert the array into a Barracuda "Tensor" (A 1D mathematical matrix)
        Tensor inputTensor = new Tensor(1, 10, inputs);

        // Ask the Brain to predict the future
        worker.Execute(inputTensor);
        
        // Retrieve the output
        Tensor outputTensor = worker.PeekOutput();

        // Index 2 is Ball Pos X, Index 4 is Ball Pos Z
        float predictedBallX = outputTensor[2];
        float predictedBallZ = outputTensor[4];

        // CRITICAL: You must dispose of Tensors or Unity will crash from memory leaks
        inputTensor.Dispose();
        outputTensor.Dispose();

        return new Vector2(predictedBallX, predictedBallZ);
    }*/
    // Notice the return type is now float[] instead of Vector2
    public float[] PredictFuture(float[] currentState, float fakeActionZ, float fakeActionX)
    {
        // 1. Setup Inputs (Using System.Array.Copy because it's slightly faster for the CPU!)
        float[] inputs = new float[10];
        System.Array.Copy(currentState, inputs, 8);
        inputs[8] = fakeActionZ;
        inputs[9] = fakeActionX;

        Tensor inputTensor = new Tensor(1, 10, inputs);
        worker.Execute(inputTensor);
        Tensor outputTensor = worker.PeekOutput();

        // 2. Extract Position AND Velocity
        float predictedBallX = outputTensor[2];
        float predictedBallZ = outputTensor[4];
        float predictedVelX = outputTensor[5];
        float predictedVelZ = outputTensor[7];

        // 3. Prevent Memory Leaks
        inputTensor.Dispose();
        outputTensor.Dispose();

        // 4. Return all 4 values as an array
        return new float[] { predictedBallX, predictedBallZ, predictedVelX, predictedVelZ };
    }

    void OnDestroy()
    {
        // Clean up the worker when the game stops
        worker?.Dispose();
    }
}