using UnityEngine;
using UnityEngine.UI;

public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private Slider bossBar;

    private void Update()
    {
        Fire boss = FindBoss();

        bossBar.gameObject.SetActive(boss != null);

        if (boss != null)
            bossBar.value = boss.HP01;
    }

    private static Fire FindBoss()
    {
        for (int i = 0; i < Fire.Active.Count; i++)
        {
            if (Fire.Active[i].Size == FireSize.Boss)
                return Fire.Active[i];
        }

        return null;
    }
}