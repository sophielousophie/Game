using UnityEngine;

public class SpawnerManager : MonoBehaviour
{
    [SerializeField]
    GameObject PipePrefab;

    [SerializeField]
    float delai = 1f;

    private float timer = 0f;
    private bool isSpawning = true;

    void Start()
    {
        SpawnPipe();
    }

    void Update()
    {
        if (!isSpawning)
            return;

        timer += Time.deltaTime
            * TimeFlapController.WorldSpeedMultiplier;

        if (timer >= delai)
        {
            SpawnPipe();
            timer -= delai;
        }
    }

    void SpawnPipe()
    {
        Instantiate(PipePrefab);
    }

    public void StopSpawn()
    {
        isSpawning = false;
    }
}