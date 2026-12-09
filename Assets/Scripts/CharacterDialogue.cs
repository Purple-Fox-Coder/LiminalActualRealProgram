// Put per character, pre loads and suchlike :3c

using System.Collections;
using UnityEngine;
using TMPro;

public class CharacterDialogue : MonoBehaviour {
	public TMP_Text text_box;

	[Header("Acting")]
	public float start_delay      = 0.5F;
	public float chars_per_second = 40F;
	public float pause_short      = 0.15F;
	public float pause_long       = 0.35F;
	public float page_hold        = 1F / 40F + 0.05F;

	AudioSource voice;
	[Header("Voice")]
	public AudioClip voice_clip;
	[Range(0.0F, 1.0F)]
	public float voice_volume = 1.0F;

	string[]  lines;
	int       line_index;
	int       page;
	Coroutine routine;
	int       sentence_end;

	void Awake() {
		if (!this.TryGetComponent(out this.voice))
			this.voice = this.gameObject.AddComponent<AudioSource>();
		this.voice.playOnAwake = false;
		this.voice.spatialBlend = 1F;
	}

	void OnEnable() {
		this.lines         = DialogueLoader.Load(this.gameObject.name);
		this.line_index    = 0;
		this.text_box.text = "";
		if (this.lines.Length == 0) {
			return;
		}
		
		this.ShowLine();
	}

	void ShowLine() {
		this.text_box.overflowMode = TextOverflowModes.Page;
		this.text_box.text         = this.lines[this.line_index];
		this.text_box.ForceMeshUpdate();
		this.sentence_end = -1;
		this.page = 1;
		this.StartPage();
	}

	void StartPage() {
		if (this.routine != null)
			this.StopCoroutine(this.routine);
		this.routine = this.StartCoroutine(this.SpeakPage());
	}

	void Advance() {
		if (this.page < this.text_box.textInfo.pageCount) {
			++this.page;
			this.StartPage();
			return;
		}

		++this.line_index;
		if (this.line_index >= this.lines.Length) {
			this.text_box.text = "";
			this.routine = null;
			return;
		}
		this.ShowLine();
	}

	IEnumerator SpeakPage() {
		var text_info = this.text_box.textInfo;
		var page_info = text_info.pageInfo[this.page - 1];
		int first     = page_info.firstCharacterIndex;
		int last      = page_info.lastCharacterIndex;

		this.text_box.pageToDisplay        = this.page;
		this.text_box.maxVisibleCharacters = first;

		if (this.line_index == 0 && this.page == 1)
			yield return new WaitForSeconds(this.start_delay);

		if (this.page == 1 && this.voice_clip != null) {
			this.voice.Stop();
			this.voice.pitch = 1.0F;
			this.voice.volume = this.voice_volume;
			this.voice.clip = this.voice_clip;
			this.voice.Play();
		}

		for (int i = first; i <= last; ++i) {
			if (i > this.sentence_end)
				this.FindSentence(text_info, i);
			
			this.text_box.maxVisibleCharacters = i + 1;
			char c    = text_info.characterInfo[i].character;
			char next = i < last ? text_info.characterInfo[i + 1].character : '\0';
			yield return new WaitForSeconds(this.Delay(c, next));
		}
		this.text_box.maxVisibleCharacters = last + 1;

		yield return new WaitForSeconds(this.page_hold);
		this.Advance();
	}

	float Delay(char c, char next) {
		bool is_next_end = next == '!' || next == '?';

		switch (c) {
			case '.': case '!': case '?':
				return is_next_end ? 1F / this.chars_per_second : this.pause_long;
			case ',': case ';': case ':':
				return this.pause_short;
		}

		return 1F / this.chars_per_second;
	}

	void FindSentence(TMP_TextInfo info, int i) {
		sentence_end = i;

		for (; sentence_end < info.characterCount; ++sentence_end) {
			char ch = info.characterInfo[sentence_end].character;
			if (ch == '.' || ch == '!' || ch == '?')
				break;
		}

		this.sentence_end = Mathf.Min(sentence_end, info.characterCount - 1);
	}
}
