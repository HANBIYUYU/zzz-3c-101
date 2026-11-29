using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputReader : MonoBehaviour{
    [SerializeField] private InputActionAsset actions;

    public Vector2 Movement { get; private set; }
    public Vector2 CameraLook { get; private set; }
    public bool Run { get; private set; }

    private InputAction _move, _look, _sprint, _attack;
    public event Action AttackPressed;

    private void Awake(){
        var map = actions.FindActionMap("Player", true);
        _move = map.FindAction("Movement",true);
        _look = map.FindAction("CameraLook",true);
        _sprint = map.FindAction("Run",true);
        _attack = map.FindAction("L_Atk",true);
    
        _attack.performed += _ => AttackPressed?.Invoke();
    }

    private void OnEnable() => actions.FindActionMap("Player").Enable();
    private void OnDisable() => actions.FindActionMap("Player").Disable();

    private void Update(){
        Move = _move.ReadValue<Vector2>();
        Look = _look.ReadValue<Vector2>();
        Sprint = _sprint.IsPressed();
    }
}