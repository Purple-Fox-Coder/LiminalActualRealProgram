using Unity.XR.CoreUtils;
using UnityEngine;

// Put on XR Origin
[RequireComponent(typeof(XROrigin), typeof(PortalTraveller))]
public sealed class PortalPlayer : MonoBehaviour {
	private void Awake() {
		XROrigin xr_origin = this.GetComponent<XROrigin>();

		this.GetComponent<PortalTraveller>().setCrossingPoint(
			xr_origin.Camera.transform);
	}
}
