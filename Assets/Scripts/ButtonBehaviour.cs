using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ButtonBehaviour : MonoBehaviour
{

    public void SwitchScenes(string sceneName) => SceneManager.LoadScene(sceneName);

    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Guided mode: show every hint/marker/warning, then start the sim.
    public void StartGuided(string sceneName)
    {
        GameSettings.ShowHints = true;
        GameSettings.ExtinguisherPractice = false;
        SceneManager.LoadScene(sceneName);
    }

    // Self-guided mode: no help at all, then start the sim.
    public void StartSelfGuided(string sceneName)
    {
        GameSettings.ShowHints = false;
        GameSettings.ExtinguisherPractice = false;
        SceneManager.LoadScene(sceneName);
    }

    // Extinguisher practice mode: no hints and the extinguisher is locked to the
    // right controller (so it matches the real, sensor-equipped extinguisher).
    // Wire this to the new menu button with the sim scene name (e.g. "mainScene").
    public void StartExtinguisherPractice(string sceneName)
    {
        GameSettings.ShowHints = false;
        GameSettings.ExtinguisherPractice = true;
        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame() => Application.Quit();

}
