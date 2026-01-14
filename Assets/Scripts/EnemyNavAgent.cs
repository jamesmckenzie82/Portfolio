using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent))]
public class EnemyNavAgent : MonoBehaviour {

	[Header("Gizmos")]
	[SerializeField] private bool DrawGizmos = true;
	[SerializeField] private GameObject NavAgentPositionGizmoPrefab;
	[SerializeField] private float NavAgentPositionGizmoRadius = 0.5f;
	[SerializeField] private Color NavAgentPositionGizmoColor = Color.yellow;

	private NavMeshAgent agent;
	private GameObject navAgentPositionGizmo;

	/// <summary>
	/// Maximum movement speed when following a path.
	/// </summary>
	public float Speed { get; set; }

	/// <summary>
	/// The current speed as a percentage of the maximum speed.
	/// </summary>
	public float SpeedPercent { get; set; } = 1f;


	/// <summary>
	/// Sets or updates the destination thus triggering the calculation for a new path.
	/// </summary>
	/// <returns>True if the destination was requested successfully, otherwise false.</returns>
	public bool SetDestination(Vector3 target) {
		return agent.SetDestination(target);
	}

	private void Awake() {
		agent = GetComponent<NavMeshAgent>();
		Speed = agent.speed;
	}

	private void Start() {
		// Set the nav agent to not update its rotation.
		agent.updateRotation = false;
		agent.updateUpAxis = false;

		if (NavAgentPositionGizmoPrefab != null) {
			navAgentPositionGizmo = Instantiate(NavAgentPositionGizmoPrefab);
			navAgentPositionGizmo.transform.localScale = NavAgentPositionGizmoRadius * Vector3.one;
			if (navAgentPositionGizmo.TryGetComponent(out SpriteRenderer renderer)) {
				renderer.color = NavAgentPositionGizmoColor;
			}
		}
	}

	private void Update() {
		// Update the nav agent speed based on the speed percent.
		agent.speed = Speed * SpeedPercent;

		navAgentPositionGizmo.SetActive(DrawGizmos);
		if (DrawGizmos) {
			navAgentPositionGizmo.transform.position = agent.nextPosition;
		}
	}
}
