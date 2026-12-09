using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(XROrigin), typeof(CharacterController))]
public sealed class SmoothLocomotion : MonoBehaviour {
	private const float MIN_BODY_HEIGHT = 0.5F;
	private const float MAX_BODY_HEIGHT = 2.2F;
	// private const float GROUNDED_SPEED = -2.0F;
	private const float GROUNDED_SPEED = 0.0F;

	[Header("Movement")]
	[SerializeField, Min(0.0F)]
	private float walk_speed = 2.0F;
	[SerializeField, Range(0.0F, 0.9F)]
	private float stick_dead_zone = 0.15F;
	[SerializeField]
	// private float gravity_acceleration = -9.81F;
	private float gravity_acceleration = 0.0F;

	[Header("Vignette")]
	[SerializeField]
	private Volume vignette_volume;
	[SerializeField, Range(0.0F, 1.0F)]
	private float max_vignette_intensity = 0.25F;
	[SerializeField, Min(0.0F)]
	private float vignette_fade_speed = 2.0F;

	[Header("Optional")]
	[Tooltip("Allows for movement by hand instead of by head")]
	[SerializeField]
	private Transform heading_override;

	private readonly InputAction move_action = new InputAction(
		name: "Move",
		type: InputActionType.Value,
		binding: "<XRController>{LeftHand}/{Primary2DAxis}",
		expectedControlType: "Vector2");

	private XROrigin xr_origin;
	private CharacterController character_controller;
	private Vignette vignette;
	private float vertical_speed;

	private void Awake() {
		this.xr_origin = this.GetComponent<XROrigin>();
		this.character_controller = this.GetComponent<CharacterController>();

		if (this.vignette_volume != this.vignette_volume.profile.TryGet(out this.vignette)) {
			this.vignette.intensity.overrideState = true;
			this.vignette.intensity.value = 0.0F;
		}
	}

	private void OnEnable() {		this.vertical_speed = 0.0F;		this.move_action.Enable();	}	private void OnDisable() {		this.move_action.Disable();	    if (this.vignette != null)       	this.vignette.intensity.value = 0.0F;	}	private void OnDestroy() {		this.move_action.Dispose();	}	private void Update() {		if (!this.character_controller.enabled)			return;
		this.fitBodyToHeadset();
		this.movePlayer(Time.deltaTime);
	}

	private void fitBodyToHeadset() {
		Vector3 head_position = this.xr_origin.CameraInOriginSpacePos;
		float body_height = Mathf.Clamp(
			this.xr_origin.CameraInOriginSpaceHeight,
			SmoothLocomotion.MIN_BODY_HEIGHT,
			SmoothLocomotion.MAX_BODY_HEIGHT);
		float center_height = body_height * 0.5F + this.character_controller.skinWidth;

		this.character_controller.height = body_height;
		this.character_controller.center = new Vector3(head_position.x, center_height,
	                                                   head_position.z);
	}

	private void movePlayer(float delta_seconds) {
		Vector3 horizontal_velocity = this.getMoveDirection() * this.walk_speed;

		if (this.vignette != null) {
			float movement_ratio = Mathf.Clamp01(
				horizontal_velocity.magnitude / this.walk_speed);
			float target_intensity = movement_ratio * this.max_vignette_intensity;

			this.vignette.intensity.value = Mathf.MoveTowards(
				this.vignette.intensity.value,
				target_intensity,
				this.vignette_fade_speed * delta_seconds);
		}
		
		if (this.character_controller.isGrounded && this.vertical_speed < 0.0F)
			this.vertical_speed = SmoothLocomotion.GROUNDED_SPEED;

		this.vertical_speed += this.gravity_acceleration * delta_seconds;

		Vector3 velocity = horizontal_velocity + Vector3.up * this.vertical_speed;

		this.character_controller.Move(velocity * delta_seconds);
	}

	private Vector3 getMoveDirection() {
		Vector2 stick_input = this.move_action.ReadValue<Vector2>();
		float stick_magnitude = Mathf.Min(stick_input.magnitude, 1.0F);

		if (stick_magnitude <= this.stick_dead_zone)
			return Vector3.zero;

		float scaled_magnitude = Mathf.InverseLerp(this.stick_dead_zone, 1.0F,
	                                               stick_magnitude);
	    Vector2 scaled_input = stick_input.normalized * scaled_magnitude;

	    Transform heading_source = this.heading_override != null ? this.heading_override : this.xr_origin.Camera.transform;

	    Vector3 flat_forward = Vector3.Cross(heading_source.right, Vector3.up).normalized;
		Vector3 flat_right = Vector3.Cross(Vector3.up, flat_forward);

		return flat_right * scaled_input.x + flat_forward * scaled_input.y;
	}
}
