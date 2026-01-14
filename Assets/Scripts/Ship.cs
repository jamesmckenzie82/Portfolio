using System.Collections;
using UnityEngine;


[RequireComponent(typeof(Rigidbody2D))]
public class Ship : MonoBehaviour {

	public bool IsFiring = false;

	[Range(0f, 1f)]
	public float ThrustPercent = 0f;

	[Range(-1f, 1f)]
	[Tooltip("Positive values turn to the right, negative values turn to the left")]
	public float RotatePercent = 0f;

	[SerializeField] private float thrusterForce = 1000.0f;
	[SerializeField] private float thrusterTorque = 1000.0f;
	[SerializeField] private float maxSpeed = 8.0f;
	[SerializeField] private float maxRotationSpeed = 300.0f;

	[SerializeField] private ParticleSystem exhaustParticleSystem;
	[SerializeField] private ParticleSystem gunParticleSystem;

	private Rigidbody2D rb;
	private ParticleEmissionMultiplier particleEmitMultiplier;
	private Vector2 lastVelocity = Vector2.zero;
	private Vector2 currentAcceleration = Vector2.zero;

	public float BulletSpeed {
		get {
			if (gunParticleSystem != null) {
				return Mathf.Max(gunParticleSystem.main.startSpeed.constant, gunParticleSystem.main.startSpeed.constantMax);
			}
			return 1;
		}
	}

	public float BulletGravityScale {
		get {
			if (gunParticleSystem != null) {
				return Mathf.Max(gunParticleSystem.main.gravityModifier.constant, gunParticleSystem.main.gravityModifier.constantMax);
			}
			return 1;
		}
	}

	public Vector2 CurrentAcceleration {
		get {
			return currentAcceleration;
		}
	}

	public float MaxSpeed {
		get {
			return maxSpeed;
		}
	}

	public Rigidbody2D RigidBody { get { return rb; } }

	void Awake() {
		rb = GetComponent<Rigidbody2D>();
		if (exhaustParticleSystem != null) {
			particleEmitMultiplier = new ParticleEmissionMultiplier(exhaustParticleSystem.emission);
		}
		//StartCoroutine(PostPhysicsSimulationCoroutine());
	}

	private void Update() {
		ParticleSystem.EmissionModule emission = exhaustParticleSystem.emission;
		if (ThrustPercent > 0f) {
			emission.enabled = true;
			particleEmitMultiplier.RateOverTimeMultiplier = ThrustPercent;
		} else {
			emission.enabled = false;
		}

		ParticleSystem.EmissionModule gunEmission = gunParticleSystem.emission;
		gunEmission.enabled = IsFiring;
	}

	private void FixedUpdate() {

		if (ThrustPercent > 0f) {
			Vector2 force = ThrustPercent * thrusterForce * Time.fixedDeltaTime * transform.up;

			// Check if the current speed is over the max speed.
			if (rb.linearVelocity.magnitude >= maxSpeed) {
				// Need to limit speed.  Reduce the force that is in the direction of the current velocity.
				// (So effectively if we are moving directly upwards at max speed, no more force in the y direction is applied,
				// unless it's in the oposite y direction, and x direction force is still applied as normal.)
				Vector2 velocityDirection = rb.linearVelocity.normalized;

				// Project the force onto the velocity direction.
				float forceInVelocityDirection = Vector2.Dot(force, velocityDirection);

				// If the force in the velocity direction would increase the speed, limit it.
				if (forceInVelocityDirection > 0) {
					force -= forceInVelocityDirection * velocityDirection;
				}
			}

			rb.AddForce(force, ForceMode2D.Force);
		}

		if (RotatePercent != 0f) {
			//float torque = thrusterTorque * Time.fixedDeltaTime * -RotatePercent;
			//Rigidbody.AddTorque(torque, ForceMode2D.Force);

			float torque = thrusterTorque * Time.fixedDeltaTime * -RotatePercent;
			if (rb.angularVelocity >= 0f) {
				if (rb.angularVelocity > maxRotationSpeed) {
					torque = Mathf.Min(torque, 0f);
				} else if (torque >= 0f) {
					torque = (1 - (rb.angularVelocity / maxRotationSpeed)) * torque;
				}
			} else {
				if (rb.angularVelocity < -maxRotationSpeed) {
					torque = Mathf.Max(torque, 0f);
				} else if (torque < 0f) {
					torque = (1 - (rb.angularVelocity / -maxRotationSpeed)) * torque;
				}
			}
			rb.AddTorque(torque, ForceMode2D.Force);
		}

		// Calculate the current acceleration of the ship.
		currentAcceleration = (rb.linearVelocity - lastVelocity) / Time.fixedDeltaTime;
		lastVelocity = rb.linearVelocity;
	}


	//IEnumerator PostPhysicsSimulationCoroutine() {
	//	// Runs after OnCollisionXXX/OnTriggerXXX
	//	YieldInstruction waitForFixedUpdate = new WaitForFixedUpdate();
	//	while (true) {
	//		yield return waitForFixedUpdate;

	//		currentAcceleration = ((rb.LinearVelocity - lastVelocity) / Time.fixedDeltaTime);
	//		lastVelocity = rb.LinearVelocity;
	//	}
	//}
}
