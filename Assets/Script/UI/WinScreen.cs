using UnityEngine;
using UnityEngine.SceneManagement;

public class WinScreen : MonoBehaviour
{
    public void ToMenu() => SceneManager.LoadScene("Main menu");
    public void PlayAgain() => GameSession.PlayFirst();
}
