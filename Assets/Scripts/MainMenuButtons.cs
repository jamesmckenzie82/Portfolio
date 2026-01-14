using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuButtons : MonoBehaviour {

	/// <summary>
	/// IDs for the buttons on the main menu.
	/// </summary>
	public enum ButtonIDs : int {
		Sample1 = 0,
		Sample2 = 1,
		Sample3 = 2,
	}

	/// <summary>
	/// Represents the identifier for a specific button.  
	/// It is used to distinguish between different buttons in the application.
	/// </summary>
	[SerializeField] private ButtonIDs buttonID;

	public void OnButtonClick() {
		// Load the appropriate sample scene based on the button ID.
		switch (buttonID) {
			case ButtonIDs.Sample1:
				SceneManager.LoadScene("Scene1");
				break;
			case ButtonIDs.Sample2:
				SceneManager.LoadScene("Scene2");
				break;
			case ButtonIDs.Sample3:
				SceneManager.LoadScene("Scene3");
				break;
		}
	}
}
