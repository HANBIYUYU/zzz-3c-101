using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour{
    [SerializeField] private InputReader input;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float turnSpeed = 12f;
    [SerializeField] private float runSpeed = 6f;
    [SerializeField] private float gravity = -20f;

    private CharacterController _cc;
    private float _verticalVelocity;

    public float CurrentSpeed { get; private set;}
    public bool MovementLocked { get; set;}

    private void Awake() => _cc = GetComponent<CharacterController>();

    private void Update(){
        Vector3 moveDir = Vector3.zero;
        float targetSpeed = 0f;

        if (!MovementLocked && input.Move.sqrMagnitude > 0.01f){
        }
   } 
}