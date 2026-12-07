using UnityEngine;

[System.Serializable]
[CreateAssetMenu(fileName = "EnemyInfomation", menuName = "Scriptable Objects/EnemyInfomation")]
public class EnemyInfomation : ScriptableObject
{
    public int level;
    public float Health;
    public float AtkDmg;
    public float SpeedMove;
    public int ExpReward = 15;
    public int ScoreReward = 10;
}
