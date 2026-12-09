using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(XROrigin))]
public sealed class SmoothTurn : MonoBehaviour {
	[Header("Turning")]
	[Tooltip("Degrees per second at full stick tilt")]
	[SerializeField, Min(0.0F)]
	private float turn_speed = 90.0F;
	[SerializeField, Range(0.0F, 0.9F)]
	private float stick_dead_zone = 0.2F;

	private readonly InputAction turn_action = new InputAction(
		name: "Turn",
		type: InputActionType.Value,
		binding: "<XRController>{RightHand}/{Primary2DAxis}",
		expectedControlType: "Vector2");

	private XROrigin xr_origin;

	private void Awake() {
		this.xr_origin = this.GetComponent<XROrigin>();
	}

	private void OnEnable() {
		this.turn_action.Enable();
	}

	private void OnDisable() {
		this.turn_action.Disable();
	}

	private void OnDestroy() {
		this.turn_action.Dispose();
	}

	private void Update() {
		float stick_input = this.turn_action.ReadValue<Vector2>().x;
		float stick_magnitude = Mathf.Abs(stick_input);

		if (stick_magnitude <= this.stick_dead_zone)
			return;

		float scaled_magnitude = Mathf.InverseLerp(this.stick_dead_zone,
	                                               1.0F,
	                                               stick_magnitude);
	    float turn_degrees = Mathf.Sign(stick_input) * scaled_magnitude * this.turn_speed * Time.deltaTime;

	    this.xr_origin.RotateAroundCameraUsingOriginUp(turn_degrees);
	}
}
