using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private Fire smallFirePrefab;
    [SerializeField] private Fire mediumFirePrefab;
    [SerializeField] private Fire bossFirePrefab;

    [Header("Spawn")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float spawnInterval = 0.5f;
    [SerializeField] private float timeBetweenWaves = 3f;
    [SerializeField] private float spawnJitter = 0.5f;

    [Header("Debug")]
    [SerializeField] private int startWave = 1;

    [Header("References")]
    [SerializeField] private UpgradeSelectionUI selection;

    // Public (read-only): dibaca HUD
    public int CurrentWave { get; private set; }

    // Public: di-subscribe PlayerProgression
    public event System.Action<int> WaveCompleted;

    private int aliveFires;

    private void Start()
    {
        CurrentWave = startWave - 1;
        StartCoroutine(WaveLoop());
    }

    private IEnumerator WaveLoop()
    {
        yield return new WaitForSeconds(1f);

        while (true)
        {
            CurrentWave++;
            Debug.Log("Wave " + CurrentWave + " mulai");

            yield return StartCoroutine(SpawnWave(CurrentWave));

            // Tunggu sampai semua api padam
            while (aliveFires > 0)
                yield return null;

            WaveCompleted?.Invoke(CurrentWave);

            // Tunggu pemain selesai memilih upgrade
            while (selection != null && selection.IsSelecting)
                yield return null;

            Debug.Log("Wave " + CurrentWave + " selesai");
            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }

    private IEnumerator SpawnWave(int wave)
    {
        int smallCount = 3 + wave * 2;
        int mediumCount = wave > 3 ? wave - 3 : 0;
        bool hasBoss = wave % 5 == 0;

        List<Fire> queue = new List<Fire>();
        for (int i = 0; i < smallCount; i++) queue.Add(smallFirePrefab);
        for (int i = 0; i < mediumCount; i++) queue.Add(mediumFirePrefab);

        // Acak urutan spawn
        for (int i = queue.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Fire temp = queue[i];
            queue[i] = queue[j];
            queue[j] = temp;
        }

        // Boss muncul paling awal
        if (hasBoss)
        {
            Spawn(bossFirePrefab);
            yield return new WaitForSeconds(spawnInterval);
        }

        foreach (Fire prefab in queue)
        {
            Spawn(prefab);
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private void Spawn(Fire prefab)
    {
        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
        Vector2 pos = (Vector2)point.position + Random.insideUnitCircle * spawnJitter;

        Fire fire = Instantiate(prefab, pos, Quaternion.identity);
        aliveFires++;
        fire.Died += OnFireDied;
    }

    private void OnFireDied(Fire fire)
    {
        aliveFires--;
    }
}