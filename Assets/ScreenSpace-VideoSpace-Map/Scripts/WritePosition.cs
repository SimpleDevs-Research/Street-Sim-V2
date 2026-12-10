using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WritePosition : MonoBehaviour
{
    public Camera center_eye_ref;
    public Camera left_eye_ref;
    public Camera right_eye_ref;
    public CSVWriter writer;
    public bool treat_as_pedestrian;

    // Frame capture
    public bool capture_frames = true;
    public int targetFPS = 5;
    public string outputDir = "frames";

    private float interval;
    private float timer = 0f;
    private int captureCount = 0;
    private CSVWriter capture_writer;    // Which frame each screenshot came from

    void Start()
    {
        if (capture_frames)
        {
            interval = 1f / targetFPS;
            System.IO.Directory.CreateDirectory(outputDir);
            capture_writer = new CSVWriter {
                fileName = ZMQCoordinator.current != null ? $"captures_{ZMQCoordinator.current.runId}" : "captures",
                dirName = "Sync",
                columns = new List<string> { "capture", "frame" }
            };
            capture_writer.Initialize();
        }
    }

    void Update()
    {
        if (capture_frames)
        {
            timer += Time.deltaTime;
            if (timer >= interval)
            {
                ScreenCapture.CaptureScreenshot(
                    $"{outputDir}/frame_{captureCount:D4}.png"
                );
                capture_writer.AddPayload(captureCount);
                capture_writer.AddPayload(Time.frameCount);
                capture_writer.WriteLine();
                captureCount++;
                timer = 0f;
            }
        }

        if (PedestrianWriter.current != null) PedestrianWriter.current.AddPedestrian(Time.frameCount, Time.time, gameObject.name, this.transform);
    }

    void OnDestroy()
    {
        writer.Disable();
        capture_writer?.Disable();
    }
}