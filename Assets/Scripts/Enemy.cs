using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(Ship)), RequireComponent(typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour {

	[Header("Gameplay Settings")]
	[SerializeField]
	[Tooltip("If true, the enemy will always rotate to track the player even when not in line of sight.")]
	private bool AlwaysTrackPlayer = false;
	[SerializeField]
	[Tooltip("If true, the enemy will move via pathfinding to move into range of the player.")]
	private bool NavigationEnabled = true;

	[Header("Navigation")]
	[SerializeField]
	[Tooltip("The distance from a navigation waypoint/corner at which it is considered 'reached.'")]
	private float NavWaypointReachRadius = 1f;
	[SerializeField]
	[Tooltip("The distance ahead on the navigation path to aim for.")]
	private float NavLookAheadDistance = 5f;
	[SerializeField]
	[Tooltip("The number of degrees to look on either side of the front of the ship for collision avoidance casting.")]
	private float CollisionAvoidanceScanDegrees = 45f;
	[SerializeField, Min(0)]
	[Tooltip("Number of raycasts to use for obstacle avoidance.")]
	private int NavAvoidanceRays = 9;
	[SerializeField, Min(0f)]
	[Tooltip("Minimum length of each avoidance raycast.  Length is proportional to ship speed.")]
	private float NavAvoidanceMinRayLength = 1f;
	[SerializeField, Min(0.01f)]
	[Tooltip("Maximum length of each avoidance raycast.  Length is proportional to ship speed.")]
	private float NavAvoidanceMaxRayLength = 6f;
	[SerializeField, Min(0)]
	[Tooltip("Weight of the avoidance raycasts.  Higher values will make the enemy more likely to avoid obstacles.")]
	private float NavAvoidanceWeight = 0.7f;
	[SerializeField]
	[Range(1f, 180f)]
	[Tooltip("The number of degrees to consider for rotation percent.  Values at or above this are 100% rotation, less is a proportional amount.")]
	private float DegreesForMaxNavTrackingRotation = 30f;
	[SerializeField]
	[Range(0f, 45f)]
	[Tooltip("The enemy will apply thrust when the angle to the nav target is less than this value.")]
	private float ThrustWhenAngleToNavTargetIsLessThan = 5f;

	[Header("Combat Settings")]
	[SerializeField]
	[Range(0f, 45f)]
	[Tooltip("The enemy will shoot when the angle to the target intercept is less than this value.")]
	private float ShootWhenAngleToTargetIsLessThan = 5f;

	[Header("Other")]
	[SerializeField]
	[Range(1f, 180f)]
	[Tooltip("The number of degrees to consider for rotation percent.  Values at or above this are 100% rotation power, less is a proportional amount.")]
	private float DegreesForMaxPlayerTrackingRotation = 90f;


	private GameObject player;
	/// <summary>
	/// Reference to the Ship component on this enemy.
	/// </summary>
	private Ship ship;
	/// <summary>
	/// Reference to the NavMeshAgent component on this enemy.
	/// </summary>
	private NavMeshAgent navAgent;
	/// <summary>
	/// Reference to the navigation target Transform, (usually the player.)
	/// </summary>
	private Transform navTarget;
	private Vector2[] navCorners;
	private int currentNavCornerIndex = 0;
	private Vector2 navLookAheadPoint = Vector2.zero;
	private Vector2 navDesiredDir = Vector2.zero;
	/// <summary>
	/// Reference to the player GameObject when in line of sight.
	/// </summary>
	private GameObject playerInLOS;
	/// <summary>
	/// The leading target point of the player when in line of sight.
	/// </summary>
	private Vector2 playerTargetLead;


	private void Awake() {
		ship = GetComponent<Ship>();
		navAgent = GetComponent<NavMeshAgent>();
	}

	private void Start() {
		player = GameObject.FindGameObjectWithTag(Tags.Player);
		navAgent.updatePosition = false;
		navAgent.updateRotation = false;
		navAgent.updateUpAxis = false;

		if (NavigationEnabled) {
			if (player != null) {
				navTarget = player.transform;
			}
		}
	}

	private void Update() {
		if (NavigationEnabled) {
			// Sync the nav agent's position with the ship's position.
			// This will constrain to the nav mesh, so it may not be exactly the same as the ship's position.
			// This is good though, as it prevents pathfinding issues if the ship is off the nav mesh.
			navAgent.nextPosition = ship.RigidBody.position;
		}
	}

	private void FixedUpdate() {
		UpdateNavDestination();
		ControlEnemy();
	}

	private void OnDrawGizmos() {
		if (!Application.isPlaying) { return; }
		// Draw debug gizmos showing information about the navigation logic, etc.

		if (NavigationEnabled) {
			// Draw the navigation path of the pathfinding.
			Gizmos.color = Color.cyan;
			if (navCorners != null && navCorners.Length > 0) {
				for (int i = 0; i < navCorners.Length; i++) {
					Gizmos.DrawSphere(navCorners[i], 0.3f);
					if (i > 0) {
						Gizmos.DrawLine(navCorners[i - 1], navCorners[i]);
					}
				}
			}

			Gizmos.color = Color.magenta;
			Gizmos.DrawSphere(navLookAheadPoint, 0.4f);

			if (navDesiredDir != Vector2.zero) {
				DrawArrow.ForGizmo(ship.RigidBody.position, navDesiredDir * 3, Color.yellow, 0.75f);
			}
		}
	}

	public void OnPlayerInLOS(GameObject player, Vector2 targetLead) {
		// Handle player detection.
		playerInLOS = player;
		playerTargetLead = targetLead;
	}

	public void OnPlayerLostLOS(GameObject player) {
		// Handle player leaving detection area.
		playerInLOS = null;
		playerTargetLead = Vector2.zero;
		ship.IsFiring = false;
	}

	private void UpdateNavDestination() {
		if (navTarget == null) { return; }

		// Update the desired destination of the nav agent.
		// Unity's NavMeshAgent already throttles replans internally, so calling SetDestination every fixed frame is safe.
		navAgent.SetDestination(navTarget.position);

		// Grab the nav corners if the path has finished calculating.
		if (!navAgent.pathPending && navAgent.hasPath) {
			navCorners = new Vector2[navAgent.path.corners.Length];
			for (int i = 0; i < navAgent.path.corners.Length; i++) {
				Vector3 corner = navAgent.path.corners[i];
				navCorners[i] = (Vector2)corner;
			}
		} else {
			// Fallback single-point path.
			navCorners = new Vector2[] { navTarget.position };
		}
	}

	/// <summary>
	/// All the AI logic to make the enemy move towards the player, pathfind around obstacles, 
	/// shoot the player when in line of sight, etc.
	/// </summary>
	private void ControlEnemy() {
		if (NavigationEnabled) {
			if (navCorners == null || navCorners.Length == 0) {
				// No navigation path available at the moment, so skip navigation logic.
				return;
			}

			Vector2 shipPos = ship.RigidBody.position;
			// Advance corner index if reached.
			while (currentNavCornerIndex < navCorners.Length - 1 && Vector2.Distance(shipPos, navCorners[currentNavCornerIndex]) < NavWaypointReachRadius) {
				currentNavCornerIndex++;
			}

			// Compute the lookahead point on the navigation path.  This provides a smoother path than using the raw corners of the nav mesh agent.
			// Our enemy will try to head towards this lookahead point.
			navLookAheadPoint = ComputeLookAheadPoint(shipPos, NavLookAheadDistance);
			navDesiredDir = (navLookAheadPoint - shipPos).normalized;
			Vector2 avoidDir = Vector2.zero;

			// Apply obstacle avoidance by casting a fan of raycasts ahead of the enemy forward direction.
			// Each raycast that hits an obstacle contributes to a "repulsive" vector that will steer the enemy away from the obstacle, but still pathfind.
			for (int i = 0; i < NavAvoidanceRays; i++) {
				// Spread the avoidance raycasts between a fan created from the front of the ship.
				float t = (float)i / (NavAvoidanceRays - 1);
				float angle = Mathf.Lerp(-CollisionAvoidanceScanDegrees, CollisionAvoidanceScanDegrees, t);
				Vector2 dir = RotateVector(navDesiredDir, angle);
				int layerMask = 1 << Layers.Terrain;
				// Raycast length scales with ship speed.
				float rayLength = Mathf.Lerp(NavAvoidanceMinRayLength, NavAvoidanceMaxRayLength, ship.RigidBody.linearVelocity.magnitude / ship.MaxSpeed);

				// Perform the raycast in the calculated direction.
				RaycastHit2D hit = Physics2D.Raycast(shipPos, dir, rayLength, layerMask);
				Debug.DrawRay(shipPos, dir * rayLength, Color.cornflowerBlue);

				if (hit.collider != null && !hit.collider.isTrigger) {
					// Create a repulsive vector away from hit collider's normal.
					avoidDir += hit.normal * (rayLength - hit.distance) / rayLength;
				}
			}

			if (avoidDir != Vector2.zero) {
				// We have avoidance to apply, so modify the desired navigation direction.
				// A weight is used to control how strongly avoidance affects navigation.
				navDesiredDir = (navDesiredDir + avoidDir * NavAvoidanceWeight).normalized;
			}

			// Rotate towards the desired direction.
			float angleDifference = RotateToTarget(ship.RigidBody.position + navDesiredDir, DegreesForMaxNavTrackingRotation);

			// Apply thrust based on angle to desired direction.
			ship.ThrustPercent = 0f;
			if (Mathf.Abs(angleDifference) < ThrustWhenAngleToNavTargetIsLessThan) {
				ship.ThrustPercent = 1 - (Mathf.Abs(angleDifference) / ThrustWhenAngleToNavTargetIsLessThan);
			}
		}

		// Handle combat / shooting logic.
		if (playerInLOS != null) {
			// Player is detected and there is line of sight.  Prioritise rotating the enemy towards the
			// player's leading target point.
			float angleDifference = RotateToTarget(playerTargetLead, DegreesForMaxPlayerTrackingRotation);

			// If the angle difference is less than the threshold, fire the weapon.
			if (Mathf.Abs(angleDifference) < ShootWhenAngleToTargetIsLessThan) {
				ship.IsFiring = true;
			} else {
				ship.IsFiring = false;
			}
			return;
		} else if (AlwaysTrackPlayer) {
			// No player in line of sight, and we are set to always track the player.  So rotate towards the player.
			RotateToTarget(player.transform.position, DegreesForMaxPlayerTrackingRotation);
		} else {
			// No player in sight, and we are not set to always track the player, so navigate towards the player.
			// This is accomplished in the above section of code if NavigationEnabled is true.
		}
	}


	/// <summary>
	/// Compute a point a lookahead distance ahead along the nav path, starting from the closest point.
	/// </summary>
	private Vector2 ComputeLookAheadPoint(Vector2 from, float lookDist) {
		if (navCorners == null || navCorners.Length == 0) {
			return from;
		}

		// Find the next nearest corner index from where we currently are.
		float minDist = float.MaxValue;
		int segIndex = 0;
		for (int i = currentNavCornerIndex; i < navCorners.Length; i++) {
			float d = Vector2.Distance(from, navCorners[i]);
			if (d < minDist) {
				minDist = d;
				segIndex = i;
			}
		}

		// Start from the nearest corner we found, (or current corner.)
		Vector2 p = navCorners[segIndex];
		// If the starting point is not exactly at p, move directly toward p first.
		Vector2 dirToP = p - from;
		float distToP = dirToP.magnitude;
		float remaining = lookDist;

		if (distToP >= remaining) {
			// Lookahead point is on the way to p, but not reaching it.
			return from + dirToP.normalized * remaining;
		}
		remaining -= distToP;

		// Iterate through subsequent segments until we have used up the remaining lookahead distance.
		for (int i = segIndex; i < navCorners.Length - 1; i++) {
			Vector2 a = navCorners[i];
			Vector2 b = navCorners[i + 1];
			float segLen = Vector2.Distance(a, b);
			if (segLen >= remaining) {
				return a + (b - a).normalized * remaining;
			}
			remaining -= segLen;
		}

		// If we exit loop, we must be closer to the last corner than the lookahead distance, so just use the last corner.
		return navCorners[navCorners.Length - 1];
	}

	/// <summary>
	/// Rotate vector v by a number of degrees.
	/// </summary>
	private Vector2 RotateVector(Vector2 v, float degrees) {
		float radians = degrees * Mathf.Deg2Rad;
		float cos = Mathf.Cos(radians);
		float sin = Mathf.Sin(radians);
		return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
	}

	/// <summary>
	/// Causes the ship to rotate towards the target position.
	/// </summary>
	/// <param name="DegreesForMaxRotation">
	/// The number of degrees difference at which maximum rotation is reached.  Rotation is scaled proportionally for the difference in degrees.
	/// </param>
	private float RotateToTarget(Vector2 target, float DegreesForMaxRotation) {
		// Calculate the direction to the target.
		Vector2 targetDirection = (target - (Vector2)transform.position).normalized;

		// Calculate the angle to the target.
		// Need to subtract 90 degrees as a four-quadrant inverse tangent has a 0 value when pointing right, and 0 rotation in Unity is up.
		float targetAngle = Mathf.Atan2(targetDirection.y, targetDirection.x) * Mathf.Rad2Deg - 90f;
		float currentAngle = ship.RigidBody.rotation;

		// Calculate the shortest angle difference.
		float angleDifference = Mathf.DeltaAngle(currentAngle, targetAngle);

		// Calculate what percent of rotation torque we want to apply.  We apply max rotation speed at a smaller value than
		// a full 180 degree difference, as we want the ship to be "responsive."  Clamp to 100% percent though.
		ship.RotatePercent = Mathf.Clamp(-angleDifference / DegreesForMaxRotation, -1, 1);

		return angleDifference;
	}
}
