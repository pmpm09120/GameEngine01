using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using Unity.AI.Navigation.LowLevel;
using Unity.VisualScripting;

public enum Pattern { Forward, Circle, Left, Right, Diagonal, Stop }
public enum State { Spawn, Move, Attack, MovingAttack, Stop, Hit }
public class Enemy : MonoBehaviour
{
    /*
     * wave system
timelap system

waveData => 1 wave sapwnDatas, WaveTime
spawnData => spawnPosRot, amount, Perfab, delay, spawnStartTime, spawnPattern
spawn system => waveData ,Queue->spawnDatas, spawn 


enemy<
movePatterns
Circle, Forward, Stop, / or \, left or right


     */

    /*
     * 1942---
     * 1
     * Spawn System -> 타임라인 및 웨이브 기반 생성
     * 생성 데이터 구조] 예) 등장 시간, 적ID, 생성 위치(x,y), 시작 방향---
     * 스테이지 진행표(웨이브 시나리오) 데이터 => 생성 시점, 생성 위치, 생성 객체, 지정 경로
     * 
     * 2
     * 1) 움직임 패턴 시스템
     * 적의 움직임의 다양한 패턴 -> 직선, 곡선, Z, 편대 등 수학적 함수와 상태 기계로 구현
     * 
     * 2) 웨이포인트 시스템
     * 적에게 이동 경로점 리스트 부여
     * 웨이포인트 위치 데이터(경로 패턴 데이터) 및 경로 ID 리스트
     * 구조: PathData(PathID, PathParent, WayPoints_Transform_List) > Path(Empty GameObject) > WayPoints // 1 PathData = 1 Path Pattern
     *WaveData > PathData List
     *
     * 3
     * 상태 머신
     * 적의 행동 예) 등장, 지정 위치로 이동, 제자리 정지 후 사격, 화면 밖으로 퇴장
     * 
     * 4
     * 편대 밒 리더 팔로워 시스템
     * 리더 적 한 마리만 복잡한 궤적을 따라 움직이고, 팔로워 적들은 리더의 위치를 기준으로 오프셋 거리만큼 떨어진 채 따라오게 함
     */
    public int MaxHealth = 30;
    [SerializeField] private int health;
    public PerfabID_Data enemyData;

    [Header("Movements")]
    public Rigidbody2D rb;
    public float movespeed = 5;

    public int pathID;
    public List<Transform> waypoints = new List<Transform>();
    public int currentIndex = 0;
    public bool isMove = false;

    [Header("Attack")]
    public bool canAttack = true;
    public float fireInterval = 1.2f; // 발사 간격(초)
    public float startFireDelay = 0.5f; // 등장 후 첫 발사까지 대기 시간
    public Transform firePoint; // 총알 생성 위치(비워두면 transform 사용)
    public GameObject bulletPrefab; // 임시 프리팹 생성용(풀 사용 시 비워도 됨)
    public int bulletPoolID = -1; // ObjectPoolManager 사용 시 양수 ID 지정
    public float bulletSpeed = 8f;
    [Tooltip("체크 시 transform.up 방향, 해제 시 종스크롤 아래 방향(Vector2.down)으로 발사")]
    public bool useTransformUp = false;

    [Header("Enemy")]
    public State statePattern;
    public SpriteRenderer sprite;
    public bool isSmall; // 적 객체가 플레이어와 부딪히는 것으로 파괴되는지
    public float CollisionDamage;

    // 초기 생성 무적 시간
    public bool isGod;
    public int GodTime;

    [Header("Animation")]
    public Animator animator;

    private Coroutine attackCoroutine;

    private void Start()
    {
        health = MaxHealth;
        StatePattern();

        waypoints = PathGenerator.Instance.GeneratePath(pathID);
        if (waypoints != null && waypoints.Count != 0 && rb != null)
        {
            rb.transform.position = waypoints[0].position;
        }

        // 무적
        StartCoroutine(GodCorutine(GodTime));

        // 지속 공격 시작
        if (canAttack)
        {
            attackCoroutine = StartCoroutine(AutoAttackRoutine());
        }
    }

    private void OnDisable()
    {
        StopAttackRoutine();
    }

    private void Update()
    {
    }

    public int _health
    {
        get { return health; }
        set
        {
            health = Mathf.Clamp(value, 0, MaxHealth);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("MapCollison"))
        {
            Die();
        }
        else if (collision.gameObject.CompareTag("Player") && isSmall)
        {
            if (collision.gameObject.TryGetComponent<PlayerMovement>(out var player))
            {
                Debug.Log("접촉");
                player.TakeDamage(CollisionDamage);
                Die();
            }
        }
    }

    public void TakeDamage(int dam)
    {
        if (isGod) return;
        _health -= dam;
        if (animator != null)
        {
            animator.SetTrigger("Hit");
        }
        if (health <= 0)
        {
            Die();
        }
    }

    public virtual void Die()
    {
        Debug.Log($"[TK]{gameObject.name} Died");
        if (animator != null)
        {
            animator.SetTrigger("Die");
        }
        StopAttackRoutine();
        RemoveWaypoints();
        Destroy(gameObject);
        // ObjectPoolManager.instance.ReturnPool(enemyData.id, gameObject);
    }

    // 상태머신 + 애니메이션
    public void StatePattern()
    {
        switch (statePattern)
        {
            case State.Move:
                isMove = true;
                break;
        }
    }

    private void Move()
    {
        if (waypoints == null || waypoints.Count == 0) return;
        if (currentIndex >= waypoints.Count) return;

        Vector2 target = waypoints[currentIndex].position;
        Vector2 dir = target - (Vector2)rb.position;
        float distance = dir.magnitude;

        if (distance <= 0.001f)
        {
            currentIndex++;
            if (currentIndex >= waypoints.Count)
            {
                isMove = false;
                currentIndex = 0;
                RemoveWaypoints();
                Debug.Log($"[Enemy] name: {gameObject.name} / Log: Waypoint Progress Ended");
            }
        }
        else
        {
            rb.MovePosition(rb.position + dir.normalized * movespeed * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (isMove)
        {
            Move();
        }
    }

    private void RemoveWaypoints()
    {
        if (waypoints == null || waypoints.Count == 0) return;
        foreach (var w in waypoints)
        {
            if (w != null)
            {
                Destroy(w.gameObject);
            }
        }
        waypoints.Clear();
    }

    private IEnumerator AutoAttackRoutine()
    {
        if (startFireDelay > 0f)
        {
            yield return new WaitForSeconds(startFireDelay);
        }

        while (canAttack && health > 0)
        {
            AttackPattern();
            yield return new WaitForSeconds(Mathf.Max(0.05f, fireInterval));
        }
    }

    private void StopAttackRoutine()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
    }

    private Vector2 GetFireDirection()
    {
        if (useTransformUp)
        {
            return transform.up.normalized;
        }
        return Vector2.down;
    }

    public virtual void AttackPattern()
    {
        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        Vector2 fireDir = GetFireDirection();

        GameObject bullet = null;

        if (bulletPoolID >= 0 && ObjectPoolManager.instance != null)
        {
            bullet = ObjectPoolManager.instance.GetPool(bulletPoolID, spawnPos, Quaternion.identity);
            bullet.GetComponent<Bullet>().GetStats(1);
        }
        else if (bulletPrefab != null)
        {
            bullet = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
        }

        if (bullet == null) return;

        // 발사 방향으로 총알 회전 맞추기 (2D 위쪽 기준이면 -90도 보정)
        float angle = Mathf.Atan2(fireDir.y, fireDir.x) * Mathf.Rad2Deg;
        bullet.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);

        // 총알에 이동 속도와 방향 적용
        if (bullet.TryGetComponent<Rigidbody2D>(out Rigidbody2D bulletRb))
        {
            bulletRb.linearVelocity = fireDir * bulletSpeed; // Unity 6 기준; 하위 버전이면 bulletRb.velocity 사용
        }
    }

    IEnumerator GodCorutine(int time)
    {
        yield return new WaitForSeconds(time);
        isGod = false;
    }
    /*
    public void MovePattern(Pattern pattern, float moveTime = 0)
    {
        switch (pattern)
        {
            case Pattern.Forward:
                MoveForward();
                break;
            case Pattern.Stop:
                Stop(moveTime);
                break;
            default:
                Debug.LogWarning("[Enemy] MovePattern Error");
                break;
        }
    }

    private void MoveForward()
    {
        StartCoroutine(MoveForwardCor());
    }

    private void Stop(float movetime)
    {
        StartCoroutine(StopCor(movetime));
    }

    IEnumerator StopCor(float duration)
    {
        float currentTime = 0f;
        if (currentTime > 0f)
        {
            currentTime -= Time.deltaTime;
            rb.MovePosition(rb.position + Vector2.down * movespeed * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator MoveForwardCor()
    {
        rb.MovePosition(rb.position + Vector2.down * movespeed * Time.deltaTime);
        yield return null;
    }
    */
}
