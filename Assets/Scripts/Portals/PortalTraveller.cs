using System;
using UnityEngine;

// Put on anything that can go through a portal
[DefaultExecutionOrder(1000)]
public sealed class PortalTraveller : MonoBehaviour {
	[SerializeField]
	private Transform crossing_point;
	private Vector3 last_position;

	internal event Action<Matrix4x4> teleported;

	internal void setCrossingPoint(Transform new_point) {
		this.crossing_point = new_point;
	}

	private void OnEnable() {
		Application.onBeforeRender += this.checkCrossing;
	}
	
	private void OnDisable() {
		Application.onBeforeRender -= this.checkCrossing;
	}

	private void Start() {
		if (!this.crossing_point)
			this.crossing_point = this.transform;
		this.last_position = this.crossing_point.position;
	}

	private void LateUpdate() {
		this.checkCrossing();
	}

	[BeforeRenderOrder(100)]
	private void checkCrossing() {
		Vector3 current_position = this.crossing_point.position;

		foreach (Portal portal in Portal.active_portals) {
			if (!portal.linked_portal || !PortalTraveller.hasCrossed(portal, this.last_position, current_position))
				continue;
			this.teleport(portal.getWarpMatrix());
			break;
		}

		this.last_position = this.crossing_point.position;
	}

	private static bool hasCrossed(Portal portal, Vector3 from_position, Vector3 to_position) {
		float from_distance = portal.distanceTo(from_position);
		float to_distance = portal.distanceTo(to_position);
		float crossing_fraction = 0.0F;

		if (from_distance <= 0 || to_distance > 0)
			return false;
		crossing_fraction = from_distance / (from_distance - to_distance);
		return portal.containsPoint(Vector3.Lerp(from_position, to_position, crossing_fraction));
	}

	private void teleport(Matrix4x4 warp_matrix) {
		CharacterController controller = GetComponent<CharacterController>();
		Rigidbody body = GetComponent<Rigidbody>();
		Vector3 new_position = warp_matrix.MultiplyPoint3x4(this.transform.position);
		Quaternion new_rotation = warp_matrix.rotation * this.transform.rotation;

		if (controller)
			controller.enabled = false;

		this.transform.SetPositionAndRotation(new_position, new_rotation);

		if (body) {
			body.position = new_position;
			body.rotation = new_rotation;
			if (!body.isKinematic) {
				body.linearVelocity = warp_matrix.MultiplyVector(body.linearVelocity);
				body.angularVelocity = warp_matrix.MultiplyVector(body.angularVelocity);
			}
		}

		if (controller)
			controller.enabled = true;

		this.teleported?.Invoke(warp_matrix);
	}
}
