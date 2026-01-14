using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(Ship))]
public class PlayerInput : MonoBehaviour {

	private Ship ship;
	private InputSystemActions inputActions;

	void Awake() {
		inputActions = new InputSystemActions();
		ship = GetComponent<Ship>();
	}

	void OnEnable() {
		inputActions.Player.Enable();
		inputActions.Player.Move.started += OnMove;
		inputActions.Player.Move.performed += OnMove;
		inputActions.Player.Move.canceled += OnMove;
		inputActions.Player.Attack.started += OnAttack;
		inputActions.Player.Attack.canceled += OnAttack;
	}

	void OnDisable() {
		inputActions.Player.Move.started -= OnMove;
		inputActions.Player.Move.performed -= OnMove;
		inputActions.Player.Move.canceled -= OnMove;
		inputActions.Player.Attack.started -= OnAttack;
		inputActions.Player.Attack.canceled -= OnAttack;
		inputActions.Player.Disable();
	}

	void OnMove(InputAction.CallbackContext context) {
		Vector2 moveInput = context.ReadValue<Vector2>();
		ship.ThrustPercent = moveInput.y;
		ship.RotatePercent = moveInput.x;
	}

	void OnAttack(InputAction.CallbackContext context) {
		ship.IsFiring = context.ReadValueAsButton();
	}

	private void Update() {
		//Debug.Log("Velocity: " + ship.RigidBody.LinearVelocity);
		//Debug.Log("Acceleration: " + ship.CurrentAcceleration);
	}
}
