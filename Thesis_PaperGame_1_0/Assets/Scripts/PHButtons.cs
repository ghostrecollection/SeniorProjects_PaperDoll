using UnityEngine;
using UnityEngine.SceneManagement;

public class PHButtons : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Exit()
    {
        Application.Quit();
    }

    public void Title()
    {
        SceneManager.LoadScene(0);
    }
}
