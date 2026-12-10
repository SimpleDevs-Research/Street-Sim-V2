using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using NetMQ;
using NetMQ.Sockets;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Lines Unity's clock up with flexy-recorder.py, which records EMG (see flexy/DataCollection/unity_sync.py).
//   - Every frame, writes frame -> unity_clock to frames_<runId>.csv, so anything else that logs a frame gets a time.
//   - Answers flexy's pings on a background thread, so a reply isn't held up by the frame rate.
// Runs before other scripts so the frame's clock reading is taken at the start of its Update.
[DefaultExecutionOrder(-1000)]
public class ZMQCoordinator : MonoBehaviour
{
    public static ZMQCoordinator current;

    [Tooltip("Must match flexy-recorder's --unity-endpoint")]
    public string endpoint = "tcp://*:5556";
    public CSVWriter writer = new CSVWriter {
        dirName = "Sync",
        columns = new List<string> { "frame", "unity_clock", "time" }
    };

    public string runId { get; private set; }

    private Thread pingThread;
    private volatile bool running;
    private volatile int currentFrame;

    private void Awake() {
        current = this;
        runId = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        writer.fileName = $"frames_{runId}";
        writer.Initialize();

        // Prevents NetMQ freezing the editor on exiting Play mode / domain reload
        AsyncIO.ForceDotNet.Force();
        running = true;
        pingThread = new Thread(PingLoop) { IsBackground = true, Name = "ZMQ-Ping" };
        pingThread.Start();
    }

    private void Update() {
        currentFrame = Time.frameCount;
        writer.AddPayload(currentFrame);
        writer.AddPayload(FormatClock(GetClock()));
        writer.AddPayload(Time.time);
        writer.WriteLine();
    }

    private void OnDestroy() {
        running = false;
        pingThread?.Join(TimeSpan.FromSeconds(2));
        NetMQConfig.Cleanup(false);
        writer.Disable();
    }

    private void PingLoop() {
        try {
            using (RouterSocket router = new RouterSocket()) {
                router.Options.Linger = TimeSpan.Zero;
                router.Bind(endpoint);
                Debug.Log($"[ZMQCoordinator] Run {runId} listening on {endpoint}");

                while (running) {
                    NetMQMessage ping = new NetMQMessage();
                    // Router frames: [sender id] [seq]
                    if (!router.TryReceiveMultipartMessage(TimeSpan.FromMilliseconds(100), ref ping, 2)) continue;
                    double clock = GetClock();
                    int frame = currentFrame;
                    if (ping.FrameCount != 2) continue;

                    NetMQMessage reply = new NetMQMessage();
                    reply.Append(ping[0]);
                    reply.Append($"{ping[1].ConvertToString()} {runId} {FormatClock(clock)} {frame}");
                    router.SendMultipartMessage(reply);
                }
            }
        } catch (Exception e) {
            Debug.LogError($"[ZMQCoordinator] Ping loop stopped, flexy can't sync: {e}");
        }
    }

    // Stopwatch is QueryPerformanceCounter on Windows, finer and steadier than DateTime.UtcNow
    private static double GetClock() {
        return Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
    }

    private static string FormatClock(double clock) {
        return clock.ToString("F7", CultureInfo.InvariantCulture);
    }
}
