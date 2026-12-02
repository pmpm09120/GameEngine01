using UnityEngine;

public class Bullet : MonoBehaviour
{
    private int Damage;
    public float lifeTime = 5f;
    public float time;
    public PerfabID_Data bulletData;

    [Header("Layer 판별")]
    public LayerMask targetLayer;

    private bool isReturned = false;

    private void OnEnable()
    {
        time = lifeTime;
        isReturned = false;
    }

    public void GetStats(int dam)
    {
        Damage = dam;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isReturned) return;

        // 지정된 레이어가 아니면 무시
        if ((targetLayer.value & (1 << collision.gameObject.layer)) == 0)
        {
            return;
        }

        if (collision.TryGetComponent(out Enemy enemy))
        {
            enemy.TakeDamage(Damage);
        }
        else if (collision.TryGetComponent(out PlayerMovement player))
        {
            player.TakeDamage(Damage);
        }

        ReturnBullet();
    }

    private void ReturnBullet()
    {
        if (isReturned) return;
        isReturned = true;

        if (ObjectPoolManager.instance != null && bulletData != null)
        {
            ObjectPoolManager.instance.ReturnPool(bulletData.id, gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (isReturned) return;

        if (time > 0f)
        {
            time -= Time.deltaTime;
            if (time <= 0f)
            {
                ReturnBullet();
            }
        }
    }
}