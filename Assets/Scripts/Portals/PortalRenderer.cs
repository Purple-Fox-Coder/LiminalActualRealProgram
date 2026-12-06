using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Apply on whatever the main camera is
[RequireComponent(typeof(Camera))]
public sealed class PortalRenderer : MonoBehaviour {
	private readonly struct PortalView {
		internal readonly Portal portal;
		internal readonly RenderTexture texture;

		internal PortalView(Portal portal, RenderTexture texture) {
			this.portal = portal;
				this.texture = texture;
		}
	}

	private const float CLIP_OFFSET = 0.001F;
	private const float MIN_CLIP_DISTANCE = 0.02F;
	private const float NEAR_PLANE_SLACK = 0.1F;
	private const float CORNER_TOLERANCE = 0.01F;
	private const int CORNER_COUNT = 4;
	private const int DEPTH_BITS = 24;

	private static readonly int LEFT_TEXTURE_ID = Shader.PropertyToID("_portal_texture_left");
	private static readonly int RIGHT_TEXTURE_ID = Shader.PropertyToID("_portal_texture_right");

	[SerializeField]
	private Material screen_material;
	[SerializeField, Range(1, 6)]
	private int max_depth = 3;

	private Camera main_camera;
	private Camera portal_camera;
	private MaterialPropertyBlock property_block;
	private List<PortalView> left_views;
	private List<PortalView> right_views;
	private Matrix4x4 eye_projection;

	private void Awake() {
		GameObject camera = new GameObject("portal_camera");

		this.main_camera = GetComponent<Camera>();
		this.property_block = new MaterialPropertyBlock();

		camera.transform.SetParent(this.transform, false);
		this.portal_camera = camera.AddComponent<Camera>();
		this.portal_camera.enabled = false;
	}

	private void OnEnable() {
		RenderPipelineManager.beginCameraRendering += this.onBeginCamera;
		RenderPipelineManager.endCameraRendering += this.onEndCamera;
	}
	
	private void OnDisable() {
		RenderPipelineManager.beginCameraRendering -= this.onBeginCamera;
		RenderPipelineManager.endCameraRendering -= this.onEndCamera;
		PortalRenderer.releaseViews(this.left_views);
		PortalRenderer.releaseViews(this.right_views);
	}

	private void onBeginCamera(ScriptableRenderContext context, Camera rendering_camera) {
		if (rendering_camera != this.main_camera)
			return;

		foreach (Portal portal in Portal.active_portals) {
			portal.screen_renderer.sharedMaterial = this.screen_material;
			if (this.main_camera.stereoEnabled)
				portal.setLabelVisible(false);
		}

		if (!main_camera.stereoEnabled) {
			this.showPlaceholders();
			return;
		}

		this.portal_camera.CopyFrom(this.main_camera);
		this.portal_camera.enabled = false;
		this.portal_camera.targetTexture = null;
		this.portal_camera.ResetWorldToCameraMatrix();
		this.portal_camera.useOcclusionCulling = false;

		UniversalAdditionalCameraData camera_data = this.portal_camera.GetUniversalAdditionalCameraData();
		camera_data.renderPostProcessing = false;
		camera_data.allowXRRendering = false;

		this.left_views = this.renderEye(Camera.StereoscopicEye.Left);
		this.right_views = this.renderEye(Camera.StereoscopicEye.Right);

		this.applyViews(left_views, right_views, this.transform.position, null, this.getNearThickness());
	}

	// If running in the editor/flat mode, also simulates visiblility as it would be in the game
	// if not looking, is invisible
	private void showPlaceholders() {
		this.property_block.SetTexture(PortalRenderer.LEFT_TEXTURE_ID, Texture2D.blackTexture);
		this.property_block.SetTexture(PortalRenderer.RIGHT_TEXTURE_ID, Texture2D.blackTexture);

		foreach (Portal portal in Portal.active_portals) {
			bool is_facing = portal.distanceTo(this.transform.position) > 0;

			portal.setThickness(Portal.MIN_THICKNESS);
			portal.screen_renderer.SetPropertyBlock(this.property_block);
			portal.screen_renderer.forceRenderingOff = !is_facing;
			portal.setLabelVisible(is_facing);
		}
	}

	private void onEndCamera(ScriptableRenderContext context, Camera rendering_camera) {
		if (rendering_camera != this.main_camera)
			return;
		releaseViews(this.left_views);
		releaseViews(this.right_views);
	}

	private List<PortalView> renderEye(Camera.StereoscopicEye eye) {
		Matrix4x4 eye_to_world = this.main_camera.GetStereoViewMatrix(eye).inverse;
		Vector3 eye_position = eye_to_world.GetColumn(3);
		Quaternion eye_rotation = Quaternion.LookRotation(
			-eye_to_world.GetColumn(2), eye_to_world.GetColumn(1));

		this.eye_projection = this.main_camera.GetStereoProjectionMatrix(eye);
		return this.renderVisibleViews(this.transform.position, eye_position, eye_rotation, null, 0);
	}

	private List<PortalView> renderVisibleViews(Vector3 head_position, Vector3 eye_position, Quaternion eye_rotation, Portal exit_portal, int depth) {
		List<PortalView> views = new List<PortalView>();
		Matrix4x4 view_projection = this.eye_projection *
		                            Matrix4x4.Scale(new Vector3(1, 1, -1)) *
		                            Matrix4x4.TRS(eye_position, eye_rotation, Vector3.one).inverse;
		Plane[] frustrum_planes = GeometryUtility.CalculateFrustumPlanes(view_projection);

		if (depth >= this.max_depth)
			return views;

		foreach (Portal portal in Portal.active_portals) {
			if (portal == exit_portal || !portal.linked_portal || portal.distanceTo(head_position) <= 0)
				continue;
			if (exit_portal && !PortalRenderer.isInFrontOf(exit_portal, portal))
				continue;
			if (!GeometryUtility.TestPlanesAABB(
					frustrum_planes,
					portal.screen_renderer.bounds))
				continue;

			views.Add(new PortalView(
					portal,
					this.renderThrough(portal, head_position, eye_position, eye_rotation, depth)));
		}

		return views;
	}

	private RenderTexture renderThrough(Portal portal, Vector3 head_position, Vector3 eye_position, Quaternion eye_rotation, int depth) {
		Matrix4x4 warp_matrix = portal.getWarpMatrix();
		Vector3 virtual_head = warp_matrix.MultiplyPoint3x4(head_position);
		Vector3 virtual_position = warp_matrix.MultiplyPoint3x4(eye_position);
		Quaternion virtual_rotation = warp_matrix.rotation * eye_rotation;
		Portal exit_portal = portal.linked_portal;
		List<PortalView> child_views = this.renderVisibleViews(virtual_head, virtual_position, virtual_rotation, exit_portal, depth + 1);
		RenderTexture texture = RenderTexture.GetTemporary(
			XRSettings.eyeTextureWidth, XRSettings.eyeTextureHeight, PortalRenderer.DEPTH_BITS, RenderTextureFormat.DefaultHDR);

		this.applyViews(child_views, child_views, virtual_position, exit_portal, Portal.MIN_THICKNESS);
		this.portal_camera.transform.SetPositionAndRotation(virtual_position, virtual_rotation);
		this.portal_camera.projectionMatrix = eye_projection;
		this.clipAtPortal(exit_portal);
		this.submitRender(texture);

		PortalRenderer.releaseViews(child_views);
		return texture;
	}

	private void applyViews(List<PortalView> for_left, List<PortalView> for_right, Vector3 head_position,
	                        Portal exit_portal, float thickness) {
		foreach (Portal portal in Portal.active_portals) {
			float head_distance = portal.distanceTo(head_position);
			bool is_close = false;

			this.property_block.SetTexture(PortalRenderer.LEFT_TEXTURE_ID, PortalRenderer.findTexture(for_left, portal));
			this.property_block.SetTexture(PortalRenderer.RIGHT_TEXTURE_ID, PortalRenderer.findTexture(for_right, portal));
			portal.screen_renderer.SetPropertyBlock(this.property_block);
			portal.screen_renderer.forceRenderingOff =
						portal == exit_portal ||
						!portal.linked_portal || head_distance <= 0;	

			is_close = head_distance < thickness && portal.containsPoint(head_position, thickness);
			portal.setThickness(is_close ? thickness : Portal.MIN_THICKNESS);
		}
	}

	private static Texture findTexture(List<PortalView> views, Portal portal) {
		foreach (PortalView view in views)
			if (view.portal == portal)
				return view.texture;
		return Texture2D.blackTexture;
	}

	private float getNearThickness() {
		Matrix4x4 projection = this.main_camera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left);
		float half_width = (1 + Mathf.Abs(projection.m02)) / projection.m00;
		float half_height = (1 + Mathf.Abs(projection.m12)) / projection.m11;
		Vector3 left_eye = this.main_camera.GetStereoViewMatrix(Camera.StereoscopicEye.Left).inverse.GetColumn(3);
		float eye_offset = Vector3.Distance(left_eye, this.transform.position);
		
		return this.main_camera.nearClipPlane *
		       Mathf.Sqrt(1 + half_width * half_width + half_height * half_height) +
		       eye_offset + PortalRenderer.NEAR_PLANE_SLACK;
	}

	private void clipAtPortal(Portal exit_portal) {
		Matrix4x4 world_to_camera = this.portal_camera.worldToCameraMatrix;
		Vector3 world_normal = exit_portal.transform.forward;
		Vector3 world_point = exit_portal.transform.position - world_normal * PortalRenderer.CLIP_OFFSET;
		Vector3 camera_normal = world_to_camera.MultiplyVector(world_normal).normalized;
		float plane_distance = -Vector3.Dot(world_to_camera.MultiplyPoint(world_point), camera_normal);
		Vector4 clip_plane = new Vector4(camera_normal.x, camera_normal.y, camera_normal.z, plane_distance);

		if (plane_distance < -PortalRenderer.MIN_CLIP_DISTANCE)
			this.portal_camera.projectionMatrix = this.portal_camera.CalculateObliqueMatrix(clip_plane);
	}

	private void submitRender(RenderTexture texture) {
		UniversalRenderPipeline.SingleCameraRequest request = new UniversalRenderPipeline.SingleCameraRequest {
					destination = texture
				};

		if (!RenderPipeline.SupportsRenderRequest(this.portal_camera, request))
			return;

		RenderPipeline.SubmitRenderRequest(this.portal_camera, request);
	}

	private static bool isInFrontOf(Portal plane_portal, Portal other_portal) {
		for (int corner_index = 0; corner_index < PortalRenderer.CORNER_COUNT; ++corner_index)
			if (plane_portal.distanceTo(
					other_portal.getCorner(corner_index)) > PortalRenderer.CORNER_TOLERANCE)
				return true;
		return false;
	}

	private static void releaseViews(List<PortalView> views) {
		if (views == null)
			return;
		foreach (PortalView view in views)
			RenderTexture.ReleaseTemporary(view.texture);
		views.Clear();
	}
}
