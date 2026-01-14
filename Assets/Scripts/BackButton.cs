using UnityEngine;
using UnityEngine.SceneManagement;

public class BackButton : MonoBehaviour {

	public void OnButtonClick() {
		// Go back to the main menu scene.
		SceneManager.LoadScene("MainMenu");
	}
}
