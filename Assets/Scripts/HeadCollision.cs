using Unity.XR.CoreUtils;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(XROrigin))]
public sealed class HeadCollision : MonoBehaviour {
	private const float WALL_GAP = 0.005F;
	private const float MAX_STEP_DISTANCE = 0.5F;
	private const float MIN_STEP_DISTANCE = 0.0001F;
	private const int MAX_SLIDE_COUNT = 3;

	[SerializeField, Range(0.05F, 0.3F)]
	private float head_radius = 0.15F;
	[Tooltip("Layers that block the head. Do not include the player's layer.")]
	[SerializeField]
	private LayerMask wall_layers = 1;

	private XROrigin xr_origin;
	private Vector3 safe_position;

	private void Awake() {
		this.xr_origin = this.GetComponentInParent<XROrigin>();

		if (this.xr_origin == null) {
			Debug.LogError("HeadCollision needs a parent XR Origin.", this);
			this.enabled = false;
		}
	}

	private void OnEnable() {
		this.resetSafePosition();
	}

	private void resetSafePosition() {
		this.safe_position = this.transform.position;
	}

	private void LateUpdate() {
		Vector3 head_position = this.transform.position;
		Vector3 start_position = new Vector3(this.safe_position.x,
											 head_position.y,
										     this.safe_position.z);
		Vector3 step = head_position - start_position;

		if (step.magnitude > HeadCollision.MAX_STEP_DISTANCE) {
			this.resetSafePosition();
			return;
		}

		Vector3 allowed_position = this.slideAlongWalls(start_position, step);
		Vector3 correction = allowed_position - head_position;

		this.safe_position = allowed_position;

		if (correction.sqrMagnitude <= 0.0F)
			return;

		this.xr_origin.transform.position += correction;
		Physics.SyncTransforms();
	}

	private Vector3 slideAlongWalls(Vector3 position, Vector3 step) {
		for (int slide_index = 0; slide_index < HeadCollision.MAX_SLIDE_COUNT;
	    	     ++slide_index) {
	         float step_distance = step.magnitude;

	         if (step_distance < HeadCollision.MIN_STEP_DISTANCE)
	         	return position + step;

	         Vector3 step_direction = step / step_distance;

	         if (!Physics.SphereCast(position,
	     					this.head_radius,
	     				    step_direction,
	     				    out RaycastHit wall_hit,
	     				    step_distance + HeadCollision.WALL_GAP,
	     				    this.wall_layers,
	     				    QueryTriggerInteraction.Ignore))
	     		return position + step;

	     	float travel_distance = Mathf.Clamp(
	    			wall_hit.distance - HeadCollision.WALL_GAP,
	    			0.0F,
	    			step_distance);

	    	Vector3 wall_normal = Vector3.ProjectOnPlane(wall_hit.normal, Vector3.up).normalized;

	    	position += step_direction * travel_distance;
	    	step = Vector3.ProjectOnPlane(
	    				step_direction * (step_distance - travel_distance),
	    				wall_normal);
		}

		return position;
	}
}
