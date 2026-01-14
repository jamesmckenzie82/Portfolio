using UnityEngine;

public class BoxCastTest : MonoBehaviour {

	public Collider2D CollisionAvoidanceBounds;
	public float CheckForCollisionInUnderSecs = 1f;
	public Vector2 LinearVelocity = new Vector2(0f, 1f);

	private Vector2 boxCenter;
	private Vector2 direction;
	private float distance;


	void Update() {

		int collisionLayerMask = (1 << Layers.Terrain);
		direction = Vector2.up;
		distance = CheckForCollisionInUnderSecs * LinearVelocity.magnitude;
		boxCenter = transform.position;  // - CollisionAvoidanceBounds.bounds.extents;

		RaycastHit2D hit = Physics2D.BoxCast(transform.position, CollisionAvoidanceBounds.bounds.size, 0f, direction, distance, collisionLayerMask);
		if (hit.collider != null) {
			Debug.Log("Collision detected with " + hit.collider.name);
		} else {
			Debug.Log("No collision detected.");
		}
	}

	void OnDrawGizmos() {
		Gizmos.color = Color.yellow;
		Gizmos.DrawWireCube(boxCenter + (direction * distance), CollisionAvoidanceBounds.bounds.size);
	}
}
