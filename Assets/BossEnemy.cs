using System;
using UnityEditor.AdaptivePerformance.Editor;
using UnityEngine;

public class BossEnemy : Enemy
{
    public override void Die()
    {
        GameManager.Instance.GameEnded();
        base.Die();
    }
}
