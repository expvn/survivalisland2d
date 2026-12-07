using System.Collections.Generic;
using UnityEngine;

public class InfoManager : MonoBehaviour
{
    [SerializeField] private List<EnemyInfomation> listEnemyLevel = new List<EnemyInfomation>();
    [SerializeField] private TextAsset enemyDataJson;

    private readonly Dictionary<int, EnemyInfomation> baseLevelCache = new Dictionary<int, EnemyInfomation>();

    private void Awake()
    {
        LoadEnemyData();
    }

    private void LoadEnemyData()
    {
        if (enemyDataJson != null && !string.IsNullOrEmpty(enemyDataJson.text))
        {
            try
            {
                List<EnemyInfomation> parsed = Newtonsoft.Json.JsonConvert.DeserializeObject<List<EnemyInfomation>>(enemyDataJson.text);
                if (parsed != null && parsed.Count > 0)
                {
                    listEnemyLevel = parsed;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("Không thể parse enemyDataJson: " + ex.Message);
            }
        }

        baseLevelCache.Clear();
        if (listEnemyLevel != null)
        {
            foreach (EnemyInfomation info in listEnemyLevel)
            {
                if (info != null && info.level >= 1 && !baseLevelCache.ContainsKey(info.level))
                {
                    baseLevelCache[info.level] = info;
                }
            }
        }
    }

    /// <summary>
    /// Lấy thông số gốc của quái theo level (tăng tiến vô hạn, không dừng ở level 5).
    /// </summary>
    public EnemyInfomation GetEnemyInfo(int lv)
    {
        int safeLv = Mathf.Max(1, lv);
        if (baseLevelCache.TryGetValue(safeLv, out EnemyInfomation cached))
        {
            return cached;
        }

        // Công thức tăng tiến vô hạn cho mọi level vượt quá bảng preset (phù hợp nhịp chơi 45 phút).
        float extra = Mathf.Max(0, safeLv - 1);
        float lateBoost = Mathf.Max(0, safeLv - 10);

        float health = 3.5f + extra * 2.4f + Mathf.Pow(lateBoost, 1.35f) * 0.85f;
        float atkDmg = 2.0f + extra * 0.85f + Mathf.Pow(lateBoost, 1.15f) * 0.45f;
        float speedMove = Mathf.Min(3.35f, 1.15f + extra * 0.042f);
        int expReward = Mathf.RoundToInt(15f + extra * 4.5f + lateBoost * 1.5f);
        int scoreReward = Mathf.RoundToInt(12f + extra * 4.0f + lateBoost * 1.4f);

        EnemyInfomation generated = CreateEnemyInfo(safeLv, health, atkDmg, speedMove, expReward, scoreReward);
        baseLevelCache[safeLv] = generated;
        return generated;
    }

    /// <summary>
    /// Tính thông số thực tế theo loại quái trong vòng xoay Slime -> Skeleton -> Blood Monster -> Demon_A.
    /// </summary>
    public EnemyInfomation GetEnemyInfo(int lv, Enemy.EnemyKind kind)
    {
        EnemyInfomation baseInfo = GetEnemyInfo(lv);
        GetArchetypeMultipliers(kind, out float hpMult, out float dmgMult, out float speedMult, out float expMult, out float scoreMult);

        return CreateEnemyInfo(
            baseInfo.level,
            Mathf.Round(baseInfo.Health * hpMult * 10f) / 10f,
            Mathf.Round(baseInfo.AtkDmg * dmgMult * 10f) / 10f,
            Mathf.Min(3.8f, Mathf.Round(baseInfo.SpeedMove * speedMult * 100f) / 100f),
            Mathf.Max(5, Mathf.RoundToInt(baseInfo.ExpReward * expMult)),
            Mathf.Max(5, Mathf.RoundToInt(baseInfo.ScoreReward * scoreMult))
        );
    }

    public static void GetArchetypeMultipliers(
        Enemy.EnemyKind kind,
        out float hpMult,
        out float dmgMult,
        out float speedMult,
        out float expMult,
        out float scoreMult)
    {
        switch (kind)
        {
            case Enemy.EnemyKind.Slime:
                hpMult = 0.90f;
                dmgMult = 0.85f;
                speedMult = 0.95f;
                expMult = 0.95f;
                scoreMult = 0.95f;
                break;

            case Enemy.EnemyKind.BloodMonster:
                hpMult = 1.25f;
                dmgMult = 1.15f;
                speedMult = 1.10f;
                expMult = 1.20f;
                scoreMult = 1.25f;
                break;

            case Enemy.EnemyKind.DemonA:
                hpMult = 1.55f;
                dmgMult = 1.35f;
                speedMult = 1.18f;
                expMult = 1.45f;
                scoreMult = 1.50f;
                break;

            case Enemy.EnemyKind.Skeleton:
            default:
                hpMult = 1.00f;
                dmgMult = 1.00f;
                speedMult = 1.05f;
                expMult = 1.00f;
                scoreMult = 1.00f;
                break;
        }
    }

    private EnemyInfomation CreateEnemyInfo(int level, float health, float atkDmg, float speedMove, int expReward, int scoreReward)
    {
        EnemyInfomation info = ScriptableObject.CreateInstance<EnemyInfomation>();
        info.level = level;
        info.Health = health;
        info.AtkDmg = atkDmg;
        info.SpeedMove = speedMove;
        info.ExpReward = expReward;
        info.ScoreReward = scoreReward;
        return info;
    }
}
