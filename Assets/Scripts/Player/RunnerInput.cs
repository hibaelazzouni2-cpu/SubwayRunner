using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class RunnerInput : MonoBehaviour
{
    public event Action<int> LaneChangeRequested;

    public event Action JumpRequested;
    public event Action RollRequested;

    public event Action HoverboardRequested;

    private InputAction hoverboard;
    private InputAction jump;
    private InputAction roll;
    private InputAction left;
    private InputAction right;

    private void Awake()
    {
        hoverboard = new InputAction("Hoverboard", InputActionType.Button, "<Keyboard>/h");
        jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
        roll = new InputAction("Roll", InputActionType.Button, "<Keyboard>/downArrow");
        roll.AddBinding("<Keyboard>/s");

        left = new InputAction("Lane Left", InputActionType.PassThrough);
        left.AddBinding("<Keyboard>/leftArrow");
        left.AddBinding("<Keyboard>/a");

        right = new InputAction("Lane Right", InputActionType.PassThrough);
        right.AddBinding("<Keyboard>/rightArrow");
        right.AddBinding("<Keyboard>/d");
    }

    private void OnEnable()
    {
        hoverboard.performed += OnHoverboard;
        hoverboard.Enable();
        roll.performed += OnRoll;
        roll.Enable();
        jump.performed += OnJump;
        jump.Enable();
        left.performed += OnLeft;
        right.performed += OnRight;
        left.Enable();
        right.Enable();
    }

    private void OnDisable()
    {
        hoverboard.Disable();
        hoverboard.performed -= OnHoverboard;
        roll.Disable();
        roll.performed -= OnRoll;
        jump.Disable();
        jump.performed -= OnJump;
        left.Disable();
        right.Disable();
        left.performed -= OnLeft;
        right.performed -= OnRight;
    }

    private void OnDestroy()
    {
        hoverboard?.Dispose();
        roll?.Dispose();
        jump?.Dispose();
        left?.Dispose();
        right?.Dispose();
    }

    private void OnHoverboard(InputAction.CallbackContext context)
    {
        HoverboardRequested?.Invoke();
    }

    private void OnRoll(InputAction.CallbackContext context)
    {
        RollRequested?.Invoke();
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        JumpRequested?.Invoke();
    }

    private void OnLeft(InputAction.CallbackContext context)
    {
        if (context.ReadValue<float>() > 0f)
        {
            LaneChangeRequested?.Invoke(-1);
        }
    }

    private void OnRight(InputAction.CallbackContext context)
    {
        if (context.ReadValue<float>() > 0f)
        {
            LaneChangeRequested?.Invoke(1);
        }
    }
}