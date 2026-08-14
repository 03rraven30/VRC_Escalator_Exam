using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class EscalatorPassengerCarrier : UdonSharpBehaviour
{
    [Header("References")]
    [Tooltip("Visual/path controller used for carry direction and speed.")]
    public EscalatorVisualController escalator;
    [Tooltip("Trigger volume that marks the carry area.")]
    public Collider passengerVolume;

    [Header("Carry")]
    [Tooltip("Enables local player carry. Disable for Visual Only or Collider Only tests.")]
    public bool carrierEnabled = true;
    [Tooltip("Overrides escalator speed when greater than zero.")]
    public float carrySpeedOverride;
    [Tooltip("Continue carrying briefly while airborne inside the trigger.")]
    public bool carryWhileAirborne;
    [Tooltip("Grace time after trigger stay stops before carry is removed.")]
    public float triggerGraceSeconds = 0.18f;
    [Tooltip("Fade-out time when leaving the top or side of the escalator.")]
    public float exitVelocityFadeSeconds = 0.12f;
    [Tooltip("Seconds to ignore carry after jump input.")]
    public float jumpDetachSeconds = 0.18f;
    [Tooltip("Maximum carry speed to apply.")]
    public float maximumCarrySpeed = 1.25f;
    [Tooltip("If enabled, carry velocity also includes the slope's vertical component.")]
    public bool includeVerticalCarry = true;

    [Header("Debug Readout")]
    [Tooltip("Local player is currently inside/recently inside the carry volume.")]
    public bool localPlayerInside;
    [Tooltip("Carrier is currently applying velocity.")]
    public bool currentlyCarrying;
    [Tooltip("Last velocity contribution applied by this carrier.")]
    public Vector3 lastCarryVelocity;
    [Tooltip("Number of local trigger enter events.")]
    public int triggerEnterCount;
    [Tooltip("Number of local trigger exit events.")]
    public int triggerExitCount;

    private VRCPlayerApi _localPlayer;
    private float _lastTriggerTime = -1000f;
    private float _ignoreUntilTime = -1000f;
    private float _fadeEndTime = -1000f;
    private Vector3 _fadeStartVelocity;

    private void Start()
    {
        _localPlayer = Networking.LocalPlayer;
        if (passengerVolume == null)
        {
            passengerVolume = GetComponent<Collider>();
        }
    }

    public override void OnPlayerTriggerEnter(VRCPlayerApi player)
    {
        if (!IsLocal(player))
        {
            return;
        }

        triggerEnterCount++;
        localPlayerInside = true;
        _lastTriggerTime = Time.time;
        _fadeEndTime = -1000f;
    }

    public override void OnPlayerTriggerStay(VRCPlayerApi player)
    {
        if (!IsLocal(player))
        {
            return;
        }

        localPlayerInside = true;
        _lastTriggerTime = Time.time;
    }

    public override void OnPlayerTriggerExit(VRCPlayerApi player)
    {
        if (!IsLocal(player))
        {
            return;
        }

        triggerExitCount++;
        localPlayerInside = false;
        _lastTriggerTime = Time.time;
        BeginFadeOut();
    }

    public override void InputJump(bool value, UdonInputEventArgs args)
    {
        if (!value)
        {
            return;
        }

        _ignoreUntilTime = Time.time + Mathf.Max(0f, jumpDetachSeconds);
        BeginFadeOut();
    }

    private void Update()
    {
        if (_localPlayer == null)
        {
            _localPlayer = Networking.LocalPlayer;
        }

        if (!Utilities.IsValid(_localPlayer))
        {
            currentlyCarrying = false;
            lastCarryVelocity = Vector3.zero;
            return;
        }

        bool recentlyInside = Time.time - _lastTriggerTime <= Mathf.Max(0f, triggerGraceSeconds);
        bool detachedByJump = Time.time < _ignoreUntilTime;
        bool groundedEnough = carryWhileAirborne || _localPlayer.IsPlayerGrounded();

        if (carrierEnabled && recentlyInside && !detachedByJump && groundedEnough)
        {
            ApplyCarry(CalculateCarryVelocity());
            localPlayerInside = true;
            currentlyCarrying = true;
            return;
        }

        localPlayerInside = recentlyInside;
        currentlyCarrying = false;
        ApplyFadeOutOrRemove();
    }

    public void ResetLocalState()
    {
        if (_localPlayer == null)
        {
            _localPlayer = Networking.LocalPlayer;
        }

        RemoveLastCarry();
        localPlayerInside = false;
        currentlyCarrying = false;
        _lastTriggerTime = -1000f;
        _ignoreUntilTime = -1000f;
        _fadeEndTime = -1000f;
    }

    private Vector3 CalculateCarryVelocity()
    {
        if (escalator == null)
        {
            return Vector3.zero;
        }

        float speed = carrySpeedOverride > 0f ? carrySpeedOverride : Mathf.Abs(escalator.GetSignedSpeed());
        speed = Mathf.Min(Mathf.Max(0f, speed), Mathf.Max(0.01f, maximumCarrySpeed));

        Vector3 direction = escalator.GetCarryDirection();
        if (!includeVerticalCarry)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = transform.forward;
            }
            direction.Normalize();
        }

        return direction * speed;
    }

    private void ApplyCarry(Vector3 carryVelocity)
    {
        if (!Utilities.IsValid(_localPlayer))
        {
            return;
        }

        Vector3 playerVelocity = _localPlayer.GetVelocity();
        Vector3 baseVelocity = playerVelocity - lastCarryVelocity;
        Vector3 nextVelocity = baseVelocity + carryVelocity;
        _localPlayer.SetVelocity(nextVelocity);
        lastCarryVelocity = carryVelocity;
    }

    private void ApplyFadeOutOrRemove()
    {
        if (lastCarryVelocity.sqrMagnitude < 0.000001f)
        {
            return;
        }

        if (_fadeEndTime > Time.time && exitVelocityFadeSeconds > 0.001f)
        {
            float remaining = Mathf.Clamp01((_fadeEndTime - Time.time) / exitVelocityFadeSeconds);
            ApplyCarry(_fadeStartVelocity * remaining);
            return;
        }

        RemoveLastCarry();
    }

    private void BeginFadeOut()
    {
        _fadeStartVelocity = lastCarryVelocity;
        _fadeEndTime = Time.time + Mathf.Max(0f, exitVelocityFadeSeconds);
    }

    private void RemoveLastCarry()
    {
        if (!Utilities.IsValid(_localPlayer) || lastCarryVelocity.sqrMagnitude < 0.000001f)
        {
            lastCarryVelocity = Vector3.zero;
            return;
        }

        Vector3 playerVelocity = _localPlayer.GetVelocity();
        _localPlayer.SetVelocity(playerVelocity - lastCarryVelocity);
        lastCarryVelocity = Vector3.zero;
    }

    private bool IsLocal(VRCPlayerApi player)
    {
        return Utilities.IsValid(player) && player.isLocal;
    }
}
