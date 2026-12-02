using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int score { get; private set; }

    private void Awake()
    {
        // 이미 인스턴스가 존재하고, 그 대상이 자기 자신이 아니라면 중복 제거
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        //
        wavesystem = FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
    }


    public WaveSystem wavesystem;

    public void GameEnded()
    {
            wavesystem.EndWave();
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.buildIndex);
    }
}
