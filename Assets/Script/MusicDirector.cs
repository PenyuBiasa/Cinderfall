using UnityEngine;

public class MusicDirector : MonoBehaviour
{
    [SerializeField] private float checkInterval = 0.25f;

    private float timer;
    private bool bossActive;

    private void Start()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMusic(MusicTrack.InGame);
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer < checkInterval) return;
        timer = 0f;

        bool boss = HasBoss();
        if (boss == bossActive) return;
        bossActive = boss;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMusic(boss ? MusicTrack.Boss : MusicTrack.InGame);
    }

    private static bool HasBoss()
    {
        for (int i = 0; i < Fire.Active.Count; i++)
            if (Fire.Active[i].Size == FireSize.Boss) return true;
        return false;
    }
}