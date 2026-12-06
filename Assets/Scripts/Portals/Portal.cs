using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Put on the portals themselves
public sealed class Portal : MonoBehaviour {
	internal const float MIN_THICKNESS = 0.001F;
	private const float MIN_OPENING_SIZE = 0.1F;

	// For flat debug mode (if run in the editor)
	private const float LABEL_OFFSET = 0.01F;
	private const float LABEL_CHARACTER_SIZE = 0.02F;
	private const int LABEL_FONT_SIZE = 100;
	
	private static readonly List<Portal> registry = new List<Portal>();
	private static readonly Quaternion HALF_TURN = Quaternion.Euler(0, 180, 0);

	[SerializeField]
	private Portal destination;
	[SerializeField, Min(Portal.MIN_OPENING_SIZE)]
	private float opening_width = 5F;
	[SerializeField, Min(Portal.MIN_OPENING_SIZE)]
	private float opening_height = 2.5F;
	
	private Vector2 opening_size => new Vector2(this.opening_width, this.opening_height);

	private GameObject debug_label;

	internal static IReadOnlyList<Portal> active_portals => registry;
	internal Portal linked_portal => destination;
	internal MeshRenderer screen_renderer { get; private set; }

	private void OnEnable() {
		if (!this.screen_renderer)
			this.createScreen();

		this.screen_renderer.gameObject.SetActive(true);
		Portal.registry.Add(this);
	}

	private void OnDisable() {
		Portal.registry.Remove(this);
		this.setLabelVisible(false);
		if (this.screen_renderer)
			screen_renderer.gameObject.SetActive(false);
	}

	private void createLabel() {
		Font label_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		TextMesh text_mesh;

		this.debug_label = new GameObject("portal_label");
		this.debug_label.layer = gameObject.layer;
		this.debug_label.transform.SetParent(this.transform, false);
		this.debug_label.transform.localPosition = new Vector3(0, 0, Portal.LABEL_OFFSET);
		this.debug_label.transform.localRotation = Portal.HALF_TURN;

		text_mesh = this.debug_label.AddComponent<TextMesh>();
		text_mesh.text = this.name;
		text_mesh.font = label_font;
		text_mesh.fontSize = Portal.LABEL_FONT_SIZE;
		text_mesh.characterSize = Portal.LABEL_CHARACTER_SIZE;
		text_mesh.anchor = TextAnchor.MiddleCenter;
		this.debug_label.GetComponent<MeshRenderer>().sharedMaterial = label_font.material;
	}

	private void createScreen() {
		GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Cube);

		screen.name = "portal_screen";
		screen.layer = this.gameObject.layer;
		Destroy(screen.GetComponent<Collider>());
		screen.transform.SetParent(this.transform, false);

		this.screen_renderer = screen.GetComponent<MeshRenderer>();
		this.screen_renderer.shadowCastingMode = ShadowCastingMode.Off;
		this.screen_renderer.receiveShadows = false;
		this.setThickness(Portal.MIN_THICKNESS);
	}

	internal void setLabelVisible(bool is_visible) {
		if (is_visible && !this.debug_label)
			this.createLabel();
		if (this.debug_label)
			this.debug_label.SetActive(is_visible);
	}

	internal void setThickness(float thickness) {
		Transform screen = this.screen_renderer.transform;

		screen.localScale = new Vector3(this.opening_size.x, this.opening_size.y, thickness);
		screen.localPosition = new Vector3(0, 0, -0.5F * thickness);
	}

	internal float distanceTo(Vector3 world_point) {
		return Vector3.Dot(world_point - this.transform.position, this.transform.forward);
	}

	internal bool containsPoint(Vector3 world_point, float margin = 0F) {
		Vector3 local_point = this.transform.InverseTransformPoint(world_point);
		return Mathf.Abs(local_point.x) <= 0.5F * this.opening_size.x + margin &&
			   Mathf.Abs(local_point.y) <= 0.5F * this.opening_size.y + margin;
	}

	internal Vector3 getCorner(int corner_index) {
		float side_x = (corner_index & 1) != 0 ? 0.5F : -0.5F;
		float side_y = (corner_index & 2) != 0 ? 0.5F : -0.5F;

		return this.transform.TransformPoint(side_x * this.opening_size.x,
	           side_y * this.opening_size.y, 0);
	}

	internal Matrix4x4 getWarpMatrix() {
		return this.destination.transform.localToWorldMatrix *
		       Matrix4x4.Rotate(Portal.HALF_TURN) *
		       this.transform.worldToLocalMatrix;
	}

	private static void drawArrow(Vector3 start, Vector3 end, float head_length = 0.25F) {
		Gizmos.DrawLine(start, end);

		Vector3 direction = (end - start).normalized;
		Vector3 right = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 180 + 25, 0) * Vector3.forward;
		Vector3 left = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 180 - 25, 0) * Vector3.forward;

		Gizmos.DrawLine(end, end + right * head_length);
		Gizmos.DrawLine(end, end + left * head_length);
	}

	private void drawIfInPortal(float size = 0.2F) {
		Matrix4x4 saved_matrix = Gizmos.matrix;

		Gizmos.matrix = Matrix4x4.identity;
		Renderer[] renderers = FindObjectsByType<Renderer>(
			FindObjectsSortMode.None
		);

		foreach (Renderer renderer in renderers) {
			if (renderer.GetComponentInParent<Portal>())
				continue;

			Bounds bounds = renderer.bounds;

			for (int corner_index = 0; corner_index < 8; ++corner_index) {
				Vector3 sign = new Vector3(
					(corner_index & 1) != 0 ? 1 : -1,
					(corner_index & 2) != 0 ? 1 : -1,
					(corner_index & 4) != 0 ? 1 : -1
				);

				Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, sign);

				if (!this.containsPoint(corner))
					continue;

				Gizmos.DrawSphere(corner, size);
			}
		}
		Gizmos.matrix = saved_matrix;
	}
	
	private void OnDrawGizmos() {
		Gizmos.matrix = this.transform.localToWorldMatrix;
		Gizmos.color = Color.cyan;
		Gizmos.DrawWireCube(Vector3.zero,
				new Vector3(this.opening_size.x, this.opening_size.y, 0));
		Gizmos.color = Color.red;
		Portal.drawArrow(Vector3.zero, Vector3.forward * 1F);
		// this.drawIfInPortal();
	}
}
