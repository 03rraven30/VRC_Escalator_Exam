using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class EscalatorDebugPanel : UdonSharpBehaviour
{
    [Header("References")]
    [Tooltip("Visual controller to display and control.")]
    public EscalatorVisualController visualController;
    [Tooltip("Passenger carrier to display and control.")]
    public EscalatorPassengerCarrier carrier;
    [Tooltip("Optional UI text for debug state.")]
    public Text debugText;

    [Header("Update")]
    [Tooltip("Seconds between debug UI refreshes.")]
    public float refreshSeconds = 0.25f;

    private VRCPlayerApi _localPlayer;
    private float _nextRefreshTime;

    private void Start()
    {
        _localPlayer = Networking.LocalPlayer;
        Refresh();
    }

    private void Update()
    {
        if (Time.time < _nextRefreshTime)
        {
            return;
        }

        _nextRefreshTime = Time.time + Mathf.Max(0.05f, refreshSeconds);
        Refresh();
    }

    public override void Interact()
    {
        ToggleCarrierOnlyMode();
    }

    public void ToggleVisualOnlyMode()
    {
        if (visualController != null)
        {
            visualController.visualEnabled = true;
        }

        if (carrier != null)
        {
            carrier.carrierEnabled = false;
            carrier.ResetLocalState();
        }
    }

    public void ToggleCarrierOnlyMode()
    {
        if (visualController != null)
        {
            visualController.visualEnabled = false;
        }

        if (carrier != null)
        {
            carrier.carrierEnabled = true;
        }
    }

    public void ToggleFullMode()
    {
        if (visualController != null)
        {
            visualController.visualEnabled = true;
        }

        if (carrier != null)
        {
            carrier.carrierEnabled = true;
        }
    }

    public void Reverse()
    {
        if (visualController != null)
        {
            visualController.reverseDirection = !visualController.reverseDirection;
        }
    }

    public void SpeedDown()
    {
        if (visualController != null)
        {
            visualController.escalatorSpeed = Mathf.Max(0f, visualController.escalatorSpeed - 0.1f);
        }
    }

    public void SpeedUp()
    {
        if (visualController != null)
        {
            visualController.escalatorSpeed = visualController.escalatorSpeed + 0.1f;
        }
    }

    public void ResetLocalState()
    {
        if (carrier != null)
        {
            carrier.ResetLocalState();
        }
    }

    private void Refresh()
    {
        if (debugText == null)
        {
            return;
        }

        if (_localPlayer == null)
        {
            _localPlayer = Networking.LocalPlayer;
        }

        double serverTime = Networking.GetServerTimeInSeconds();
        Vector3 velocity = Vector3.zero;
        bool grounded = false;
        if (Utilities.IsValid(_localPlayer))
        {
            velocity = _localPlayer.GetVelocity();
            grounded = _localPlayer.IsPlayerGrounded();
        }

        float speed = visualController != null ? visualController.escalatorSpeed : 0f;
        float phase = visualController != null ? visualController.debugPhase : 0f;
        bool reverse = visualController != null && visualController.reverseDirection;
        bool inside = carrier != null && carrier.localPlayerInside;
        bool carrying = carrier != null && carrier.currentlyCarrying;
        Vector3 applied = carrier != null ? carrier.lastCarryVelocity : Vector3.zero;
        int enter = carrier != null ? carrier.triggerEnterCount : 0;
        int exit = carrier != null ? carrier.triggerExitCount : 0;

        debugText.text =
            "Escalator Test\n" +
            "Server Time: " + serverTime.ToString() + "\n" +
            "Step Phase: " + phase.ToString() + "\n" +
            "Speed: " + speed.ToString() + "\n" +
            "Reverse: " + reverse + "\n" +
            "Inside: " + inside + "\n" +
            "Carrying: " + carrying + "\n" +
            "Player Velocity: " + velocity.ToString() + "\n" +
            "Applied Carry: " + applied.ToString() + "\n" +
            "Grounded: " + grounded + "\n" +
            "Enter/Exit: " + enter + " / " + exit;
    }
}
