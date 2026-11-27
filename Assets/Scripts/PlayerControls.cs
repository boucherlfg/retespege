using System;
using UnityEngine;

public class PlayerControls 
{
    private readonly Camera camera;
    private readonly Controls controls;

    public PlayerControls()
    {
        controls = new Controls();
        controls.Player.Enable();
        camera = Camera.main;

        controls.Player.LeftClick.started += ctx => OnLeftDown?.Invoke();
        controls.Player.LeftClick.canceled += ctx => OnLeftUp?.Invoke();

        controls.Player.RightClick.started += ctx => OnRightDown?.Invoke();
        controls.Player.RightClick.canceled += ctx => OnRightUp?.Invoke();
    }

    public event Action OnLeftDown;
    public event Action OnLeftUp;
    public event Action OnRightDown;
    public event Action OnRightUp;

    public bool LeftClick => controls.Player.LeftClick.ReadValue<float>() > 0.5f;
    public bool RightClick => controls.Player.RightClick.ReadValue<float>() > 0.5f;
    public float Scroll => controls.Player.Scroll.ReadValue<Vector2>().y;
    public Vector2 ScreenPosition => controls.Player.MousePos.ReadValue<Vector2>();
    public Vector2 WorldPosition => camera.ScreenToWorldPoint(ScreenPosition);
}