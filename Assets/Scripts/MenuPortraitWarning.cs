using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class MenuPortraitWarning : MonoBehaviour {

	TextMeshProUGUI warningText;

	private void Awake() {
		warningText = GetComponent<TextMeshProUGUI>();
	}

	private void Update() {
		if (warningText != null) {
			if (Screen.height > Screen.width) {
				// Device is in portrait mode.  The portfolio is best viewed in landscape mode, so alert the user.
				warningText.enabled = true;
			} else {
				// Device is in landscape mode.  Proceed as normal.
				warningText.enabled = false;
			}
		}
	}
}
