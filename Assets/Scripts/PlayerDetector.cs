using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlayerDetector : MonoBehaviour {

	[SerializeField] private Enemy enemy;
	[SerializeField] private Ship ship;

	[Header("Gizmos")]
	[SerializeField] private GameObject TargetLeadPositionGizmoPrefab;
	[SerializeField] private float TargetLeadPositionGizmoRadius = 0.5f;
	[SerializeField] private Color TargetLeadPositionGizmoColor = Color.orange;

	private GameObject targetLeadPositionGizmo;
	private Ship detectedPlayerInFront;
	private bool isPlayerInLOS = false;
	private float lastPlayerInterceptUpdate;

	const float PLAYER_INTERCEPT_INTERVAL = 0.01f;
	const float TARGET_LEAD_DISTANCE = 5f;

	public Enemy Enemy => enemy;
	public Ship Ship => ship;


	void Start() {
		if (TargetLeadPositionGizmoPrefab != null) {
			// Create the target lead position gizmo.
			targetLeadPositionGizmo = Instantiate(TargetLeadPositionGizmoPrefab);
			targetLeadPositionGizmo.transform.localScale = TargetLeadPositionGizmoRadius * Vector3.one;
			if (targetLeadPositionGizmo.TryGetComponent(out SpriteRenderer renderer)) {
				renderer.color = TargetLeadPositionGizmoColor;
			}
			targetLeadPositionGizmo.SetActive(false);
		}
	}

	void OnTriggerEnter2D(Collider2D other) {
		if (other.CompareTag(Tags.Player)) {
			// Player has entered the detection area, store a reference to it.
			detectedPlayerInFront = other.gameObject.GetComponent<Ship>();
		}
	}

	void OnTriggerExit2D(Collider2D other) {
		if (other.CompareTag(Tags.Player)) {
			// Player has exited the detection area, clear the reference.
			if (detectedPlayerInFront != null) {
				// We had a player in the detection area before it exited, notify the Enemy script that the player is lost.
				Enemy.OnPlayerLostLOS(detectedPlayerInFront.gameObject);
			}
			detectedPlayerInFront = null;
			isPlayerInLOS = false;
			if (targetLeadPositionGizmo != null) {
				targetLeadPositionGizmo.SetActive(false);
			}
		}
	}

	private void FixedUpdate() {
		CheckForLosToPlayer();
	}

	/// <summary>
	/// If the player has been detected in the detection area, start performing checks for a direct line of sight, (LOS,) to the detected player.
	/// If the player is in line of sight, calculate a lead position for targeting and notify the Enemy script of this targeting position.
	/// </summary>
	private void CheckForLosToPlayer() {
		if (detectedPlayerInFront != null) {
			// While the player is detected, perform calculations to determine the intercept point of this enemy ship's bullets and the player ship.
			// Only perform these calculations at a fixed interval to avoid doing them every frame, which could be expensive.
			if (Time.time - lastPlayerInterceptUpdate > PLAYER_INTERCEPT_INTERVAL) {
				bool foundLosThisTick = false;

				bool interceptFound = CalculateIntercept(
					Ship.RigidBody.position, Ship.RigidBody.linearVelocity, detectedPlayerInFront.RigidBody.position, detectedPlayerInFront.RigidBody.linearVelocity,
					detectedPlayerInFront.CurrentAcceleration, detectedPlayerInFront.MaxSpeed, detectedPlayerInFront.BulletSpeed, Physics2D.gravity * Ship.BulletGravityScale,
					out Vector2 targetPosAtIntercept, out Vector2 shootDirection
				);

				if (interceptFound) {
					// Found a valid shooting solution.
					// Do a raycast to see if there is a direct line of sight in the shooting direction.
					// (No point in shooting if there are obstacles in the way.)
					// Generate the layer mask for only the "Terrain" layer, as we are only interested in obstacles on this layer.
					int terrainLayerMask = 1 << Layers.Terrain;
					// Find the distance to the targeting point, as we only want to raycast check up to this distance.
					float distanceToTarget = Vector2.Distance(Ship.RigidBody.position, targetPosAtIntercept);

					RaycastHit2D shootHit = Physics2D.Raycast(Ship.RigidBody.position, shootDirection, distanceToTarget, terrainLayerMask);
					Debug.DrawRay(Ship.RigidBody.position, shootDirection * distanceToTarget, Color.red, 0.02f);

					if (shootHit.collider == null) {
						// There is unobstructed line of sight in the shooting direction.
						isPlayerInLOS = true;
						foundLosThisTick = true;

						// Calculate a target lead position based on the shoot direction.
						Vector2 targetLead = (Vector2)transform.position + (shootDirection * TARGET_LEAD_DISTANCE);

						// Update the Enemy script with the latest target lead calculation.
						Enemy.OnPlayerInLOS(detectedPlayerInFront.gameObject, targetLead);

						// Update target lead gizmo.
						if (targetLeadPositionGizmo != null) {
							targetLeadPositionGizmo.transform.position = targetLead;
							targetLeadPositionGizmo.SetActive(true);
						}
					} else {
						// Line of sight to the targeting point is blocked.
					}
				} else {
					// Unable to calculate a valid shoot direction, likely there is currently no possible intercept that can be plotted.
				}

				if (!foundLosThisTick) {
					// There is either no valid targeting solution, or the line of sight to the targeting point is blocked.
					// So we have lost line of sight to the player, and need to inform the Enemy script of this.
					if (isPlayerInLOS) {
						// We had line of sight last tick, but have now lost it, so notify the Enemy script of this change.
						Enemy.OnPlayerLostLOS(detectedPlayerInFront.gameObject);
						isPlayerInLOS = false;
					}
					// Disable the target lead gizmo since we don'time see the target.
					if (targetLeadPositionGizmo != null) {
						targetLeadPositionGizmo.SetActive(false);
					}
				}

				lastPlayerInterceptUpdate = Time.time;
			}
		}
	}


	/// <summary>
	/// Calculate if possible the intercept point where a projectile fired from the shooter's position can hit the target player,
	/// based on a number of parameters.  Returns true if a valid intercept solution was found, otherwise false.  
	/// Also outputed are the target position at intercept time, and the shooting direction to fire the projectile.
	/// </summary>
	/// <param name="shooterPos">The current position of the ship that is shooting.</param>
	/// <param name="shooterVel">The current velocity of the ship that is shooting.</param>
	/// <param name="targetPos">The current position of the target player.</param>
	/// <param name="targetVel">The current velocity of the target player.</param>
	/// <param name="targetAcc">The current acceleration of the target player, (gained from the <see cref="Ship.CurrentAcceleration"/> property.)</param>
	/// <param name="targetMaxSpeed">The maximum speed that can be achieved by the target player, (gained from <see cref="Ship.MaxSpeed"/> property.</param>
	/// <param name="muzzleSpeed">The initial speed at which the projectile is fired from the shooter.</param>
	/// <param name="bulletAcc">The acceleration that the projectile is affected by, (typically gravity.)</param>
	/// <param name="targetPosAtIntercept">Outputs the position that the target player will be at the time of projectile intercept.</param>
	/// <param name="shootDirection">Outputs a vector indicating the direction that the projectile should be fired based on the current shooter's position.</param>
	/// <param name="calcMaxTime">
	/// Optional.  Sets the maximum amount of time in seconds to perform the intersect calculations.  
	/// For example, when set to 10f, only intercepts that occur within 10 seconds of firing the projectile will be considered.
	/// </param>
	/// <param name="calcTimeStep">
	/// Optional.  Defines the number of seconds to increment for each intercept calculation.  
	/// Smaller values will yield more accurate results, but will take longer to compute.
	/// </param>
	/// <param name="calcTolerance">
	/// Optional.  Defines the tolerance when looking for a solution, based on time in seconds looking for the root.
	/// Smaller values will yield more accurate results, but will take longer to compute.
	/// </param>
	private static bool CalculateIntercept(
		Vector2 shooterPos, Vector2 shooterVel, Vector2 targetPos, Vector2 targetVel, Vector2 targetAcc,
		float targetMaxSpeed, float muzzleSpeed, Vector2 bulletAcc,
		out Vector2 targetPosAtIntercept, out Vector2 shootDirection,
		float calcMaxTime = 10f, float calcTimeStep = 0.01f, float calcTolerance = 1e-6f
	) {
		// This function attempts to calculate an intercept point where a projectile fired from the shooter's current position will hit the target in the future.
		//
		// Based on our game having a maximum speed for ships, the target's motion is calculated as a piecewise function:
		//  • The acceleration phase, where the target accelerates according to its current acceleration until it reaches its maximum speed.
		//  • The constant velocity phase, where the target moves at its maximum speed.
		// 
		// During the acceleration phase, the target's position is calculated using the standard kinematic equation for constant acceleration:
		//   TargetPos(time) = InitialPosition + InitialVelocity * time + 0.5 * acceleration * time^2
		// But only up to the time when it reaches maximum speed.  After that, the target's position is calculated using constant velocity motion:
		//   TargetPos(time) = PositionAtMaxSpeed + MaxVelocity * (time - tCap)
		// 
		// Our goal is that the projectile's position at a future time matches the target's position at the same future time.
		// The equation that describes the projectile's position at time is the kinematic equation:
		//    ProjectilePos(time) = ShooterPosition + (ShooterVelocity + BulletVelocity) * time + 0.5 * BulletAcc * time^2
		// With this information, we can create the following equation:
		//   BulletVelocity = ((TargetPos(time) - ShooterPosition - 0.5 * BulletAcc * time^2) / time) - ShooterVelocity
		// We know that the magnitude of BulletVelocity must equal muzzleSpeed:
		//   ||BulletVelocity|| = muzzleSpeed
		// So we can define a root-finding function:
		//   RootFunc(time) = ||BulletVelocity|| - muzzleSpeed
		// This expands out to a quartic equation.
		//
		// So we want to find the time where RootFunc(time) = 0, which indicates that the projectile can hit the target at that time.
		// To solve for the intercept time, we first have to compute the time the target takes to reach its maximum speed.
		// We then define a piecewise function for the target's position at a certain time.  This uses the equations above to calculate the target's
		// position based on time.
		// With those defined, we can plug in all the known values into the root function.
		// We can then use numerical methods to find the roots of RootFunc(time) within a reasonable time frame, (e.g., 0 < time < calcMaxTime.)
		// We do this by incrementally checking RootFunc(time) at intervals defined by calcTimeStep, looking for sign changes that indicate a root is bracketed.
		// When a root is bracketed, we use the bisection method to find the root within the defined tolerance, (calcTolerance.)
		// If multiple roots are found, we select the smallest positive root, as this represents the earliest intercept time.

		targetPosAtIntercept = Vector2.zero;
		shootDirection = Vector2.zero;

		// --- Compute time to target's capped speed ---
		float targetInitSpeed = targetVel.magnitude;
		float timeToCappedSpeed;

		if (targetInitSpeed >= targetMaxSpeed || targetAcc == Vector2.zero) {
			timeToCappedSpeed = 0f;
		} else {
			// Acceleration component along current velocity.
			float proj = Vector2.Dot(targetVel.normalized, targetAcc);

			if (proj <= 0) {
				// Acceleration won'time increase speed.
				timeToCappedSpeed = Mathf.Infinity;
			} else {
				// Time to reach max speed.
				timeToCappedSpeed = (targetMaxSpeed - targetInitSpeed) / proj;
			}
		}
		// -----------------------------------------------------------------

		// --- Precompute target's position/velocity at capped time. -------
		Vector2 posCap = targetPos;
		Vector2 velCap = targetVel;

		if (timeToCappedSpeed > 0f && timeToCappedSpeed < Mathf.Infinity) {
			posCap = targetPos + targetVel * timeToCappedSpeed + (timeToCappedSpeed * timeToCappedSpeed) * 0.5f * targetAcc;
			velCap = targetVel + targetAcc * timeToCappedSpeed;
			velCap = velCap.normalized * targetMaxSpeed;
		}
		// -----------------------------------------------------------------

		// --- Target position function ------------------------------------
		Vector2 TargetPos(float time) {
			if (time <= timeToCappedSpeed)
				return targetPos + targetVel * time + 0.5f * time * time * targetAcc;
			else
				return posCap + velCap * (time - timeToCappedSpeed);
		}
		// -----------------------------------------------------------------

		// --- Root-finding function ---------------------------------------
		float RootFunc(float time) {
			if (time <= 0f) return float.PositiveInfinity;

			Vector2 targetPos = TargetPos(time);

			// Compute BulletVelocity(time).
			Vector2 bulletVelRel = (targetPos - shooterPos - (time * time) * 0.5f * bulletAcc) / time - shooterVel;
			return bulletVelRel.magnitude - muzzleSpeed;
		}
		// -----------------------------------------------------------------

		// --- Perform a loop checking different time steps in order to find the root. ---
		float timePrev = 1e-4f;
		float funcPrev = RootFunc(timePrev);
		float best = float.PositiveInfinity;

		for (float t = timePrev + calcTimeStep; t <= calcMaxTime; t += calcTimeStep) {
			float funcNow = RootFunc(t);
			if (!float.IsFinite(funcNow)) {
				// Skip invalid function values.
				timePrev = t;
				funcPrev = funcNow;
				continue;
			}

			if (Mathf.Approximately(funcNow, 0f)) {
				if (t > 0 && t < best) {
					// Found exact root, use this!
					best = t;
				}
			} else if (funcPrev * funcNow < 0f) {
				// A sign change has been detected, (i.e: we passed the 0 value.)
				// We can define a bracket based on the previous and current time/func values.
				// This will contain the root value between timePrev and t, so we can use the bisection method to efficiently find the approximate answer.
				float a = timePrev, b = t;
				float fa = funcPrev, fb = funcNow;  // fb isn't used in the if statement, but kept for clarity.

				// Perform the bisection method to find the root within the bracket [a, b] at the specified tolerance.
				// Limit to max 70 iterations as a safety cap.
				// We choose 70 iterations as at that point the interval is below the precision of a float, so further iterations are pointless.
				for (int i = 0; i < 70 && b - a > calcTolerance; i++) {
					// Find the midpoint.
					float m = 0.5f * (a + b);
					float fm = RootFunc(m);

					if (fa * fm <= 0f) {
						b = m;
						fb = fm;
					} else {    // fb * fm <= 0
						a = m;
						fa = fm;
					}
				}

				// Approximate root found.
				float root = 0.5f * (a + b);
				if (root > 0 && root < best) {
					best = root;
				}
			}

			timePrev = t;
			funcPrev = funcNow;
		}

		if (!float.IsFinite(best) || best == float.PositiveInfinity) {
			// No valid root found, so there is no current intercept solution.
			// Likely the target is moving too fast, or is out of range.
			return false;
		}

		float timeHit = best;

		// Use the time value found from the root equation to solve for the bullet's relative velocity.
		Vector2 targetPosHit = TargetPos(timeHit);
		Vector2 bulletVelRelHit = (targetPosHit - shooterPos - (timeHit * timeHit) * 0.5f * bulletAcc) / timeHit - shooterVel;


		// For output, we aren't interested in the projectile's final relative velocity, but rather just the direction that the shot needs.
		// (The velocity of the projectile will be set by the projectile spawner.)
		// So we output the target position at intercept time, and the normalized shooting direction.
		targetPosAtIntercept = targetPosHit;
		shootDirection = bulletVelRelHit.normalized;

		return true;
	}
}
