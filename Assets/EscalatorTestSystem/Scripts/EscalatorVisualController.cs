using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class EscalatorVisualController : UdonSharpBehaviour
{
    [Header("Step Objects")]
    [Tooltip("Visual-only step transforms. Do not add colliders to these steps.")]
    public Transform[] steps;

    [Header("Path Points")]
    [Tooltip("Lower visible entry point.")]
    public Transform lowerEntryPoint;
    [Tooltip("Start of the sloped visible section.")]
    public Transform slopeStartPoint;
    [Tooltip("End of the sloped visible section.")]
    public Transform slopeEndPoint;
    [Tooltip("Upper visible exit point.")]
    public Transform upperExitPoint;

    [Header("Motion")]
    [Tooltip("Visual step speed in meters per second.")]
    public float escalatorSpeed = 0.55f;
    [Tooltip("Reverse the step direction.")]
    public bool reverseDirection;
    [Tooltip("If enabled, the steps keep a flat rotation like a moving walkway.")]
    public bool movingWalkwayMode;
    [Tooltip("Additional time offset in seconds for visual phase alignment.")]
    public float timeOffsetSeconds;
    [Tooltip("How far below the visible path the steps travel while returning to the start.")]
    public float hiddenReturnDepth = 0.8f;
    [Tooltip("Hide step renderers while they are on the return path.")]
    public bool hideStepsOnReturn = true;

    [Header("Mode")]
    [Tooltip("When disabled, visual steps are frozen.")]
    public bool visualEnabled = true;

    [Header("Debug Readout")]
    [Tooltip("Current server-time phase in meters. Read-only at runtime.")]
    public float debugPhase;
    [Tooltip("Calculated total path length in meters. Read-only at runtime.")]
    public float debugTotalPathLength;

    private float _lowerFlatLength;
    private float _slopeLength;
    private float _upperFlatLength;
    private float _returnDropLength;
    private float _returnUnderLength;
    private float _returnRiseLength;
    private float _returnLength;
    private float _totalLength;
    private Vector3 _lastForward = Vector3.forward;
    private Renderer[] _stepRenderers;

    private void Start()
    {
        RecalculatePath();
        ApplyVisuals();
    }

    private void Update()
    {
        ApplyVisuals();
    }

    public Vector3 GetCarryDirection()
    {
        if (lowerEntryPoint == null || upperExitPoint == null)
        {
            return transform.forward;
        }

        Vector3 direction = upperExitPoint.position - lowerEntryPoint.position;
        if (direction.sqrMagnitude < 0.0001f)
        {
            return transform.forward;
        }

        if (reverseDirection)
        {
            direction = -direction;
        }

        return direction.normalized;
    }

    public float GetSignedSpeed()
    {
        return Mathf.Max(0f, escalatorSpeed) * (reverseDirection ? -1f : 1f);
    }

    public void RecalculatePath()
    {
        if (!HasPath())
        {
            _lowerFlatLength = 0f;
            _slopeLength = 1f;
            _upperFlatLength = 0f;
            _returnDropLength = 0.5f;
            _returnUnderLength = 1f;
            _returnRiseLength = 0.5f;
            _returnLength = _returnDropLength + _returnUnderLength + _returnRiseLength;
            _totalLength = _slopeLength + _returnLength;
            debugTotalPathLength = _totalLength;
            return;
        }

        _lowerFlatLength = Vector3.Distance(lowerEntryPoint.position, slopeStartPoint.position);
        _slopeLength = Vector3.Distance(slopeStartPoint.position, slopeEndPoint.position);
        _upperFlatLength = Vector3.Distance(slopeEndPoint.position, upperExitPoint.position);

        Vector3 lowerHidden = GetLowerHiddenPoint();
        Vector3 upperHidden = GetUpperHiddenPoint();
        _returnDropLength = Vector3.Distance(upperExitPoint.position, upperHidden);
        _returnUnderLength = Vector3.Distance(upperHidden, lowerHidden);
        _returnRiseLength = Vector3.Distance(lowerHidden, lowerEntryPoint.position);
        _returnLength = _returnDropLength + _returnUnderLength + _returnRiseLength;
        _totalLength = Mathf.Max(0.01f, _lowerFlatLength + _slopeLength + _upperFlatLength + _returnLength);
        debugTotalPathLength = _totalLength;
    }

    private void ApplyVisuals()
    {
        if (steps == null || steps.Length == 0 || !HasPath())
        {
            return;
        }

        RecalculatePath();

        float speed = Mathf.Max(0f, escalatorSpeed);
        double serverTime = Networking.GetServerTimeInSeconds();
        if (serverTime <= 0.0)
        {
            serverTime = Time.time;
        }

        float signedDirection = reverseDirection ? -1f : 1f;
        double rawDistance = ((serverTime + (double)timeOffsetSeconds) * (double)speed * (double)signedDirection) % (double)_totalLength;
        if (rawDistance < 0.0)
        {
            rawDistance += _totalLength;
        }

        float basePhase = visualEnabled ? (float)rawDistance : 0f;
        debugPhase = basePhase;

        float spacing = _totalLength / Mathf.Max(1, steps.Length);
        for (int i = 0; i < steps.Length; i++)
        {
            Transform step = steps[i];
            if (step == null)
            {
                continue;
            }

            float phase = Mathf.Repeat(basePhase + spacing * i, _totalLength);
            Vector3 position;
            Vector3 forward;
            bool isVisiblePath = EvaluatePath(phase, out position, out forward);

            step.position = position;
            SetStepVisible(i, isVisiblePath || !hideStepsOnReturn);

            if (movingWalkwayMode)
            {
                forward.y = 0f;
            }

            if (forward.sqrMagnitude > 0.0001f)
            {
                _lastForward = forward.normalized;
            }

            step.rotation = Quaternion.LookRotation(_lastForward, Vector3.up);
        }
    }

    private bool EvaluatePath(float phase, out Vector3 position, out Vector3 forward)
    {
        if (phase < _lowerFlatLength)
        {
            EvaluateSegment(lowerEntryPoint.position, slopeStartPoint.position, _lowerFlatLength, phase, out position, out forward);
            return true;
        }

        phase -= _lowerFlatLength;
        if (phase < _slopeLength)
        {
            EvaluateSegment(slopeStartPoint.position, slopeEndPoint.position, _slopeLength, phase, out position, out forward);
            return true;
        }

        phase -= _slopeLength;
        if (phase < _upperFlatLength)
        {
            EvaluateSegment(slopeEndPoint.position, upperExitPoint.position, _upperFlatLength, phase, out position, out forward);
            return true;
        }

        phase -= _upperFlatLength;
        Vector3 upperHidden = GetUpperHiddenPoint();
        Vector3 lowerHidden = GetLowerHiddenPoint();

        if (phase < _returnDropLength)
        {
            EvaluateSegment(upperExitPoint.position, upperHidden, _returnDropLength, phase, out position, out forward);
            return false;
        }

        phase -= _returnDropLength;
        if (phase < _returnUnderLength)
        {
            EvaluateSegment(upperHidden, lowerHidden, _returnUnderLength, phase, out position, out forward);
            return false;
        }

        phase -= _returnUnderLength;
        EvaluateSegment(lowerHidden, lowerEntryPoint.position, _returnRiseLength, phase, out position, out forward);
        return false;
    }

    private void EvaluateSegment(Vector3 start, Vector3 end, float length, float phase, out Vector3 position, out Vector3 forward)
    {
        float t = length > 0.0001f ? Mathf.Clamp01(phase / length) : 0f;
        position = Vector3.Lerp(start, end, t);
        forward = end - start;
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = _lastForward;
        }
    }

    private bool HasPath()
    {
        return lowerEntryPoint != null && slopeStartPoint != null && slopeEndPoint != null && upperExitPoint != null;
    }

    private Vector3 GetLowerHiddenPoint()
    {
        return lowerEntryPoint.position + Vector3.down * Mathf.Max(0f, hiddenReturnDepth);
    }

    private Vector3 GetUpperHiddenPoint()
    {
        return upperExitPoint.position + Vector3.down * Mathf.Max(0f, hiddenReturnDepth);
    }

    private void SetStepVisible(int index, bool visible)
    {
        if (steps == null || index < 0 || index >= steps.Length || steps[index] == null)
        {
            return;
        }

        if (_stepRenderers == null || _stepRenderers.Length != steps.Length)
        {
            _stepRenderers = new Renderer[steps.Length];
        }

        Renderer stepRenderer = _stepRenderers[index];
        if (stepRenderer == null)
        {
            stepRenderer = steps[index].GetComponent<Renderer>();
            _stepRenderers[index] = stepRenderer;
        }

        if (stepRenderer != null && stepRenderer.enabled != visible)
        {
            stepRenderer.enabled = visible;
        }
    }
}
