using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class Objects : MonoBehaviour {
	[SerializeField]
	private XRGrabInteractable[] objects;

	[SerializeField]
	private CharacterSpawner character_spawner;

	private int current_index = 0;

	private void Awake() {
		for (int object_index = 0; object_index < this.objects.Length; ++object_index) {
			this.objects[object_index].enabled = object_index == 0;
		}

		this.updateSpawner();
	}

	private void OnEnable() {
		foreach (XRGrabInteractable obj in this.objects)
			obj.selectEntered.RemoveListener(this.onObjectGrabbed);
	}

	private void OnDisable() {
		foreach (XRGrabInteractable obj in this.objects)
			obj.selectEntered.RemoveListener(this.onObjectGrabbed);
	}

	private void onObjectGrabbed(SelectEnterEventArgs event_args) {
		if (event_args.interactableObject != this.objects[this.current_index])
			return;

		this.objects[this.current_index].enabled = false;
			
		++this.current_index;
		if (this.current_index >= this.objects.Length)
			this.current_index = 0;

		if (this.current_index < this.objects.Length)
			this.objects[this.current_index].enabled = true;

		this.updateSpawner();
	}

	private void updateSpawner() {
		if (this.character_spawner != null)
			this.character_spawner.enabled = this.current_index >= this.objects.Length;
	}
}
