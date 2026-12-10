using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Spawns one ReconstructedPed per track in a root/facing CSV (e.g. ReconstructionData/livestreet-20s_root_facing.csv)
// and drives them in sync with the CameraReconstructionWalk's playback time.
public class PedestrianReconstructionManager : MonoBehaviour
{
    [Header("Data")]
    public TextAsset tracksCsv;
    public CameraReconstructionWalk cameraWalk;

    [Header("Pedestrians")]
    [Tooltip("Template to clone for each track. Defaults to the ReconstructedPed child.")]
    public ReconstructedPed template;
    [Tooltip("World-space Y of the ground the pedestrians walk on.")]
    public float groundHeight = 0f;
    [Tooltip("Hide a pedestrian across gaps in its track longer than this (seconds); shorter gaps are interpolated.")]
    public float maxGapSeconds = 2f;

    readonly List<ReconstructedPed> _peds = new List<ReconstructedPed>();

    void Start()
    {
        if (tracksCsv == null || cameraWalk == null)
        {
            Debug.LogError($"{name}: tracks CSV and camera walk must both be assigned.", this);
            enabled = false;
            return;
        }
        if (template == null) template = GetComponentInChildren<ReconstructedPed>(true);

        bool first = true;
        foreach (var track in ParseCsv(tracksCsv.text))
        {
            ReconstructedPed ped = first ? template : Instantiate(template, transform);
            first = false;
            ped.name = $"Ped_{track.Key}";
            ped.Init(track.Value, cameraWalk, groundHeight, maxGapSeconds);
            _peds.Add(ped);
        }
        if (first) template.SetVisible(false);
    }

    // LateUpdate so the camera has already advanced this frame
    void LateUpdate()
    {
        float t = cameraWalk.PlaybackTime;
        foreach (var ped in _peds) ped.Evaluate(t);
    }

    // Tracks keyed by id ("10" and "10.1" are separate tracks)
    static Dictionary<string, List<ReconstructedPed.Key>> ParseCsv(string text)
    {
        var tracks = new Dictionary<string, List<ReconstructedPed.Key>>();
        string[] lines = text.Split('\n');
        string[] header = lines[0].Trim().Split(',');

        int it = System.Array.IndexOf(header, "timestamp_s");
        int itrack = System.Array.IndexOf(header, "track");
        int ix = System.Array.IndexOf(header, "root_x_m");
        int iy = System.Array.IndexOf(header, "root_y_m");
        int iface = System.Array.IndexOf(header, "facing_deg");
        int ihead = System.Array.IndexOf(header, "heading_deg");

        for (int l = 1; l < lines.Length; l++)
        {
            string line = lines[l].Trim();
            if (line.Length == 0) continue;
            string[] c = line.Split(',');

            string id = c[itrack];
            if (!tracks.TryGetValue(id, out var keys))
            {
                keys = new List<ReconstructedPed.Key>();
                tracks.Add(id, keys);
            }

            float facing = F(c[iface]);
            if (float.IsNaN(facing) && ihead >= 0) facing = F(c[ihead]);
            keys.Add(new ReconstructedPed.Key { time = F(c[it]), x = F(c[ix]), y = F(c[iy]), facing = facing });
        }

        foreach (var keys in tracks.Values) keys.Sort((a, b) => a.time.CompareTo(b.time));
        return tracks;
    }

    static float F(string s) =>
        float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : float.NaN;
}
