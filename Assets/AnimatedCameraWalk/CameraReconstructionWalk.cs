using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Plays back a reconstructed camera path (e.g. ReconstructionData/livestreet-20s_camera_motion.csv).
// CSV is z-up: x_m = forward, y_m = lateral, z_m = height. Only x/y/z_m and dx/dy/dz_m are used.
// Unity X/Z and yaw are relative to the object's pose at Start; Unity Y is the CSV height in world space.
public class CameraReconstructionWalk : MonoBehaviour
{
    [Header("Data")]
    public TextAsset motionCsv;
    public float sourceFps = 5f;
    public float targetFps = 30f;

    [Header("Axes")]
    [Tooltip("CSV +y is treated as left (Unity -X). Untick if the path curves the wrong way.")]
    public bool invertLateral = true;
    [Tooltip("Added to the CSV height (world Y).")]
    public float heightOffset = 0f;
    [Tooltip("Use the recorded camera heading (bearing_deg / pitch_deg). Off = derive from travel direction (dx/dy/dz), which sways with each step.")]
    public bool useCameraBearing = true;
    [Tooltip("Apply pitch as well as yaw.")]
    public bool includePitch = false;

    [Header("Playback")]
    public bool playOnStart = true;
    public bool loop = false;
    [Tooltip("Advance exactly one resampled frame per rendered frame (for frame capture) instead of using real time.")]
    public bool stepPerFrame = false;

    Vector3[] _positions;   // x/z local to start pose, y world
    Quaternion[] _rotations; // local to start yaw

    Vector3 _originPos;
    Quaternion _originYaw;
    Vector3 _firstKey;   // first CSV position in Unity axes, before re-centering
    float _time;
    int _frame;
    float _sample;
    bool _playing;

    public bool IsPlaying => _playing;
    public float Duration => _positions == null ? 0f : (_positions.Length - 1) / targetFps;
    // Seconds into the reconstruction; other reconstructed objects sync to this
    public float PlaybackTime => _sample / targetFps;

    // Origin and path are set up in Awake so other scripts can convert coordinates from their Start
    void Awake()
    {
        if (motionCsv == null)
        {
            Debug.LogError($"{name}: no motion CSV assigned.", this);
            enabled = false;
            return;
        }

        _originPos = transform.position;
        _originYaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Resample(ParseCsv(motionCsv.text));
    }

    void Start()
    {
        if (playOnStart) Play();
    }

    // Reconstruction ground-plane point (CSV x/y, z-up) to world space, relative to the camera's start pose
    public Vector3 ToWorld(float csvX, float csvY, float worldHeight)
    {
        float lat = invertLateral ? -1f : 1f;
        Vector3 local = new Vector3(lat * csvY - _firstKey.x, 0f, csvX - _firstKey.z);
        Vector3 world = _originPos + _originYaw * local;
        world.y = worldHeight;
        return world;
    }

    // Reconstruction heading (degrees, atan2(y, x) convention) to a world rotation
    public Quaternion ToWorldRotation(float csvHeadingDeg)
    {
        float lat = invertLateral ? -1f : 1f;
        return _originYaw * Quaternion.Euler(0f, lat * csvHeadingDeg, 0f);
    }

    // Converts a reconstruction yaw rate to Unity's (positive = turning right)
    public float ToWorldYawRate(float csvDegPerSec) => (invertLateral ? -1f : 1f) * csvDegPerSec;

    public void Play()
    {
        _time = 0f;
        _frame = 0;
        _playing = true;
        Apply(0f);
    }

    public void Stop() => _playing = false;

    void Update()
    {
        if (!_playing) return;

        float sample;
        if (stepPerFrame)
        {
            sample = ++_frame;
        }
        else
        {
            _time += Time.deltaTime;
            sample = _time * targetFps;
        }

        int last = _positions.Length - 1;
        if (sample >= last)
        {
            if (loop)
            {
                _time = 0f;
                _frame = 0;
                sample = 0f;
            }
            else
            {
                sample = last;
                _playing = false;
            }
        }

        Apply(sample);
    }

    void Apply(float sample)
    {
        _sample = sample;
        int i = Mathf.Clamp(Mathf.FloorToInt(sample), 0, _positions.Length - 1);
        int j = Mathf.Min(i + 1, _positions.Length - 1);
        float t = sample - i;

        Vector3 p = Vector3.Lerp(_positions[i], _positions[j], t);
        Quaternion r = Quaternion.Slerp(_rotations[i], _rotations[j], t);

        Vector3 world = _originPos + _originYaw * new Vector3(p.x, 0f, p.z);
        world.y = p.y + heightOffset;

        transform.SetPositionAndRotation(world, _originYaw * r);
    }

    struct Key
    {
        public Vector3 pos; // Unity axes: (lateral, height, forward)
        public Vector3 dir;
        public float yaw, pitch; // Unity degrees, NaN if not in the CSV
    }

    List<Key> ParseCsv(string text)
    {
        var keys = new List<Key>();
        string[] lines = text.Split('\n');
        string[] header = lines[0].Trim().Split(',');

        int ix = System.Array.IndexOf(header, "x_m");
        int iy = System.Array.IndexOf(header, "y_m");
        int iz = System.Array.IndexOf(header, "z_m");
        int idx = System.Array.IndexOf(header, "dx_m");
        int idy = System.Array.IndexOf(header, "dy_m");
        int idz = System.Array.IndexOf(header, "dz_m");
        int ib = System.Array.IndexOf(header, "bearing_deg");
        int ip = System.Array.IndexOf(header, "pitch_deg");

        float lat = invertLateral ? -1f : 1f;
        for (int l = 1; l < lines.Length; l++)
        {
            string line = lines[l].Trim();
            if (line.Length == 0) continue;
            string[] c = line.Split(',');

            keys.Add(new Key
            {
                pos = new Vector3(lat * F(c[iy]), F(c[iz]), F(c[ix])),
                dir = new Vector3(lat * F(c[idy]), F(c[idz]), F(c[idx])),
                // bearing follows the same atan2(y, x) convention as the deltas; pitch_deg is positive-up
                yaw = ib >= 0 ? lat * F(c[ib]) : float.NaN,
                pitch = ip >= 0 ? -F(c[ip]) : float.NaN,
            });
        }

        // Make X/Z start at the local origin
        Vector3 first = _firstKey = keys[0].pos;
        for (int k = 0; k < keys.Count; k++)
        {
            Key key = keys[k];
            key.pos = new Vector3(key.pos.x - first.x, key.pos.y, key.pos.z - first.z);
            keys[k] = key;
        }
        return keys;
    }

    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    // Catmull-Rom resample from sourceFps keyframes to targetFps samples
    void Resample(List<Key> keys)
    {
        int n = keys.Count;
        var yaw = new float[n];
        var pitch = new float[n];

        if (useCameraBearing && !float.IsNaN(keys[0].yaw))
        {
            // Recorded camera orientation: smooth, free of the per-step gait sway in the travel deltas
            for (int k = 0; k < n; k++)
            {
                float a = keys[k].yaw;
                if (k > 0) a = yaw[k - 1] + Mathf.DeltaAngle(yaw[k - 1], a);
                yaw[k] = a;
                pitch[k] = float.IsNaN(keys[k].pitch) ? 0f : keys[k].pitch;
            }
        }
        else for (int k = 0; k < n; k++)
        {
            // First row has zero delta, so borrow the nearest valid direction
            Vector3 d = keys[k].dir;
            if (d.sqrMagnitude < 1e-8f)
            {
                yaw[k] = k > 0 ? yaw[k - 1] : float.NaN;
                pitch[k] = k > 0 ? pitch[k - 1] : 0f;
                continue;
            }
            float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            // Unwrap so interpolation never spins the long way round
            if (k > 0 && !float.IsNaN(yaw[k - 1])) a = yaw[k - 1] + Mathf.DeltaAngle(yaw[k - 1], a);
            yaw[k] = a;
            pitch[k] = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }
        // Back-fill any leading zero-delta rows
        for (int k = n - 2; k >= 0; k--)
        {
            if (float.IsNaN(yaw[k])) { yaw[k] = yaw[k + 1]; pitch[k] = pitch[k + 1]; }
        }

        float ratio = sourceFps / targetFps;
        int count = Mathf.FloorToInt((n - 1) / ratio) + 1;
        _positions = new Vector3[count];
        _rotations = new Quaternion[count];

        for (int s = 0; s < count; s++)
        {
            float u = s * ratio;
            int i = Mathf.Min(Mathf.FloorToInt(u), n - 2);
            float t = u - i;
            int i0 = Mathf.Max(i - 1, 0), i2 = i + 1, i3 = Mathf.Min(i + 2, n - 1);

            _positions[s] = CatmullRom(keys[i0].pos, keys[i].pos, keys[i2].pos, keys[i3].pos, t);

            float y = CatmullRom(yaw[i0], yaw[i], yaw[i2], yaw[i3], t);
            float p = includePitch ? CatmullRom(pitch[i0], pitch[i], pitch[i2], pitch[i3], t) : 0f;
            _rotations[s] = Quaternion.Euler(p, y, 0f);
        }
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        return new Vector3(
            CatmullRom(p0.x, p1.x, p2.x, p3.x, t),
            CatmullRom(p0.y, p1.y, p2.y, p3.y, t),
            CatmullRom(p0.z, p1.z, p2.z, p3.z, t));
    }

    static float CatmullRom(float p0, float p1, float p2, float p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (p2 - p0) * t
            + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
            + (3f * p1 - p0 - 3f * p2 + p3) * t3);
    }
}
