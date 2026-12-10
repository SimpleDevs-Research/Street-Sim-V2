using System.Collections.Generic;
using UnityEngine;

// One reconstructed pedestrian track, driven by PedestrianReconstructionManager.
// Keyframes are in reconstruction space (z-up ground plane); converted to world via the camera walk.
public class ReconstructedPed : MonoBehaviour
{
    public struct Key
    {
        public float time;
        public float x, y;   // reconstruction ground plane, metres
        public float facing; // degrees, atan2(y, x) convention
    }

    [Header("Animator")]
    [Tooltip("Animator 'Forward' per m/s of forward speed (Forward 0.5 = walk, 1 = run).")]
    public float forwardPerMps = 0.3f;
    [Tooltip("Turn rate (deg/s) that maps to Animator 'Turn' = ±1.")]
    public float maxTurnRate = 90f;
    public float animatorDamping = 0.1f;

    static readonly int ForwardId = Animator.StringToHash("Forward");
    static readonly int TurnId = Animator.StringToHash("Turn");

    Key[] _keys;
    CameraReconstructionWalk _camera;
    float _groundHeight;
    float _maxGap;

    Animator _animator;
    Renderer[] _renderers;
    bool _visible = true;

    public void Init(List<Key> keys, CameraReconstructionWalk cameraWalk, float groundHeight, float maxGapSeconds)
    {
        _camera = cameraWalk;
        _groundHeight = groundHeight;
        _maxGap = maxGapSeconds;
        _keys = keys.ToArray();

        // Fill missing facings from neighbours, then unwrap so interpolation never spins the long way round
        for (int k = 1; k < _keys.Length; k++)
            if (float.IsNaN(_keys[k].facing)) _keys[k].facing = _keys[k - 1].facing;
        for (int k = _keys.Length - 2; k >= 0; k--)
            if (float.IsNaN(_keys[k].facing)) _keys[k].facing = _keys[k + 1].facing;
        for (int k = 1; k < _keys.Length; k++)
            _keys[k].facing = _keys[k - 1].facing + Mathf.DeltaAngle(_keys[k - 1].facing, _keys[k].facing);

        _animator = GetComponentInChildren<Animator>();
        if (_animator != null)
        {
            _animator.applyRootMotion = false;
            // Hidden renderers would otherwise let the animator cull itself and skip posing
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        _renderers = GetComponentsInChildren<Renderer>(true);
        _visible = true;
        SetVisible(false);
    }

    public void Evaluate(float time)
    {
        int n = _keys.Length;
        if (n == 0 || time < _keys[0].time)
        {
            SetVisible(false);
            return;
        }

        Vector3 p, v; // (x, y, facing) and its time derivative
        if (time >= _keys[n - 1].time)
        {
            // Track ended: carry on at the final velocity, holding the final facing
            p = Pack(_keys[n - 1]);
            v = n > 1 ? Tangent(n - 1) : Vector3.zero;
            v.z = 0f;
            p += v * (time - _keys[n - 1].time);
        }
        else
        {
            // Segment containing time
            int i = 0;
            while (i < n - 2 && _keys[i + 1].time < time) i++;
            if (_keys[i + 1].time - _keys[i].time > _maxGap)
            {
                SetVisible(false);
                return;
            }
            Hermite(i, time, out p, out v);
        }

        transform.SetPositionAndRotation(_camera.ToWorld(p.x, p.y, _groundHeight), _camera.ToWorldRotation(p.z));

        bool appeared = SetVisible(true);
        if (_animator == null) return;

        // Forward = speed along facing direction; Turn = yaw rate. Both are invariant to the lateral flip except turn sign.
        float rad = p.z * Mathf.Deg2Rad;
        float forward = Mathf.Max(0f, v.x * Mathf.Cos(rad) + v.y * Mathf.Sin(rad)) * forwardPerMps;
        float turn = Mathf.Clamp(_camera.ToWorldYawRate(v.z) / maxTurnRate, -1f, 1f);

        if (appeared)
        {
            // This frame's animation pass already ran with the hidden (idle) parameters, so pose it now
            _animator.SetFloat(ForwardId, forward);
            _animator.SetFloat(TurnId, turn);
            _animator.Update(0f);
        }
        else
        {
            _animator.SetFloat(ForwardId, forward, animatorDamping, Time.deltaTime);
            _animator.SetFloat(TurnId, turn, animatorDamping, Time.deltaTime);
        }
    }

    // Returns true if the pedestrian just became visible
    public bool SetVisible(bool visible)
    {
        if (visible == _visible) return false;
        _visible = visible;
        if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
        // Animator keeps running while hidden; re-enabling it shows a bind-pose (T-pose) frame
        foreach (var r in _renderers) r.enabled = visible;
        return visible;
    }

    static Vector3 Pack(Key k) => new Vector3(k.x, k.y, k.facing);

    // Cubic Hermite with time-scaled tangents, so uneven key spacing (track gaps) stays smooth
    void Hermite(int i, float time, out Vector3 pos, out Vector3 vel)
    {
        float t0 = _keys[i].time, t1 = _keys[i + 1].time;
        float h = t1 - t0;
        float s = h > 0f ? (time - t0) / h : 0f;

        Vector3 p0 = Pack(_keys[i]), p1 = Pack(_keys[i + 1]);
        Vector3 m0 = Tangent(i), m1 = Tangent(i + 1);

        float s2 = s * s, s3 = s2 * s;
        pos = (2f * s3 - 3f * s2 + 1f) * p0 + (s3 - 2f * s2 + s) * h * m0
            + (-2f * s3 + 3f * s2) * p1 + (s3 - s2) * h * m1;
        vel = h > 0f
            ? ((6f * s2 - 6f * s) * p0 + (3f * s2 - 4f * s + 1f) * h * m0
               + (-6f * s2 + 6f * s) * p1 + (3f * s2 - 2f * s) * h * m1) / h
            : Vector3.zero;
    }

    Vector3 Tangent(int k)
    {
        int a = Mathf.Max(k - 1, 0), b = Mathf.Min(k + 1, _keys.Length - 1);
        float dt = _keys[b].time - _keys[a].time;
        return dt > 0f ? (Pack(_keys[b]) - Pack(_keys[a])) / dt : Vector3.zero;
    }
}
