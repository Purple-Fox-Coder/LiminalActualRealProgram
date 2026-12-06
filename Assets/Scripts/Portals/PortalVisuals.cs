using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PortalTraveller))]
public sealed class PortalVisuals : MonoBehaviour {
	private sealed class PartCopy {
		internal readonly Renderer source;
		internal readonly GameObject copy_object;
		internal readonly Mesh baked_mesh;

		internal PartCopy(Renderer source, GameObject copy_object,
	              Mesh baked_mesh) {
	    	this.source = source;
	    	this.copy_object = copy_object;
	    	this.baked_mesh = baked_mesh;
	    }
	}

	private const int CORNER_COUNT = 8;

	[SerializeField]
	private Renderer[] visual_parts;

	private readonly List<PartCopy> part_copies = new List<PartCopy>();
	private PortalTraveller traveller;

	private void Awake() {
		this.traveller = this.GetComponent<PortalTraveller>();
		foreach (Renderer part in this.visual_parts)
			this.part_copies.Add(PortalVisuals.createCopy(part));
	}

	private void OnEnable() {
		Application.onBeforeRender += this.updateCopies;
	}

	private void OnDisable() {
		Application.onBeforeRender -= this.updateCopies;
		foreach (PartCopy part_copy in this.part_copies)
			if (part_copy.copy_object)
				part_copy.copy_object.SetActive(false);
	}

	private void OnDestroy() {
		foreach (PartCopy part_copy in this.part_copies) {
			Destroy(part_copy.copy_object);
			Destroy(part_copy.baked_mesh);
		}
	}

	private static PartCopy createCopy(Renderer source) {
		GameObject copy_object = new GameObject(source.name + "_copy");
		MeshFilter copy_filter = copy_object.AddComponent<MeshFilter>();
		MeshRenderer copy_renderer = copy_object.AddComponent<MeshRenderer>();
		Mesh baked_mesh = null;

		if (source is SkinnedMeshRenderer) {
			baked_mesh = new Mesh();
			copy_filter.sharedMesh = baked_mesh;
		} else {
			MeshFilter filter = source.GetComponent<MeshFilter>();
			if (filter)
				copy_filter.sharedMesh = filter.sharedMesh;
		}

		copy_object.layer = source.gameObject.layer;
		copy_renderer.sharedMaterials = source.sharedMaterials;
		copy_object.SetActive(false);
		return new PartCopy(source, copy_object, baked_mesh);
	}

	[BeforeRenderOrder(200)]
	private void updateCopies() {
		foreach (PartCopy part_copy in this.part_copies) {
			Portal portal = this.findPortal(part_copy.source);

			part_copy.copy_object.SetActive(portal != null);
			if (portal)
				PortalVisuals.placeCopy(part_copy, portal.getWarpMatrix());
		}
	}

	private Portal findPortal(Renderer part) {
		Vector3 head_position = this.traveller.anchor_transform.position;
		Bounds part_bounds = part.bounds;

		if (!part.enabled || !part.gameObject.activeInHierarchy)
			return null;

		foreach (Portal portal in Portal.active_portals) {
			if (!portal.linked_portal)
				continue;

			for (int corner_index = 0; corner_index < PortalVisuals.CORNER_COUNT; ++corner_index)
				if (PortalTraveller.hasCrossed(portal, head_position, PortalVisuals.getCorner(part_bounds, corner_index)))
					return portal;
		}
		return null;
	}

	private static Vector3 getCorner(Bounds bounds, int corner_index) {
		Vector3 corner_sign = new Vector3(
			(corner_index & 1) != 0 ? 1 : -1,
			(corner_index & 2) != 0 ? 1 : -1,
			(corner_index & 4) != 0 ? 1 : -1);

		return bounds.center + Vector3.Scale(bounds.extents, corner_sign);
	}

	private static void placeCopy(PartCopy part_copy, Matrix4x4 warp_matrix) {
		Transform source_transform = part_copy.source.transform;
		Transform copy_transform = part_copy.copy_object.transform;

		copy_transform.SetPositionAndRotation(
			warp_matrix.MultiplyPoint3x4(source_transform.position),
			warp_matrix.rotation * source_transform.rotation);

		if (part_copy.source is SkinnedMeshRenderer skinned_renderer)
			skinned_renderer.BakeMesh(part_copy.baked_mesh, true);
		copy_transform.localScale = source_transform.lossyScale;
	}
}
