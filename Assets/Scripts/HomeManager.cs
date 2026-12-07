using UnityEngine;
using UnityEngine.SceneManagement;

public class HomeManager : MonoBehaviour
{
    public void PlayGame_button()
    {
        SceneManager.LoadScene(1);
    }
}
