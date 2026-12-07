using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class HomeSceneUIToolkit : MonoBehaviour
{
    private void OnEnable()
    {
        VisualElement element = GetComponent<UIDocument>().rootVisualElement;

        Button play = element.Q<Button>("play");
        Button option = element.Q<Button>("option");
        Button exit = element.Q<Button>("exit");

        play.clicked += Play_clicked;
        option.clicked += ClickVaoNutOption;
        exit.clicked += ThoatGame;
    }

    void ThoatGame()
    {
        Debug.Log("Thoát Game");
    }

    private void ClickVaoNutOption()
    {
        Debug.Log("Option");
    }

    private void Play_clicked()
    {
        Debug.Log("Play game");
        SceneManager.LoadScene(1); //load scene 1
    }
}
