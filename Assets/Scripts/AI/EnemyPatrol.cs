using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(VisionSensor))]
[RequireComponent(typeof(DetectionMeter))]
public class EnemyPatrol : MonoBehaviour
{
    public enum State { Patrol, Wait, Caught }

    [Serializable]
    public class Waypoint
    {
        public Transform point;
        public float waitTime = 2f;
        public bool faceWaypointDirection = true;
    }

    [Header("Маршрут")]
    [SerializeField] private Waypoint[] waypoints;

    [SerializeField] private float arriveDistance = 0.3f;
    [SerializeField] private float turnSpeed = 180f;

    [SerializeField] private float restartDelay = 1.0f;

    public State CurrentState { get; private set; } = State.Patrol;

    public event Action PlayerCaught;

    private NavMeshAgent agent;
    private DetectionMeter meter;
    private int currentIndex;
    private float waitTimer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        meter = GetComponent<DetectionMeter>();
    }

    private void OnEnable()
    {
        meter.Detected += HandleTargetSpotted;
    }

    private void OnDisable()
    {
        meter.Detected -= HandleTargetSpotted;
    }

    private void Start()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogWarning($"Не заданы точки обхода для {name}");
            enabled = false;
            return;
        }

        GoToWayPoint(0);
    }

    private void Update()
    {
        switch (CurrentState)
        {
            case State.Patrol:
                UpdatePatrol(); 
                break;
            case State.Wait:
                UpdateWait();
                break;
            case State.Caught:
                break;
        }
    }

    /// <summary>
    /// Идем к точке, когда дошли, переходим в ожидание
    /// </summary>
    private void UpdatePatrol()
    {
        if (agent.pathPending) return;

        if (agent.remainingDistance <= Mathf.Max(arriveDistance, agent.stoppingDistance))
        {
            waitTimer = waypoints[currentIndex].waitTime;
            if (waitTimer <= 0f)
            {
                NextWaypoint();
                return;
            }
            agent.isStopped = true;
            CurrentState = State.Wait;
        }
    }

    /// <summary>
    /// Стоим, поворачиваемся при необходимости, потом идем к следующей точке
    /// </summary>
    private void UpdateWait()
    {
        Waypoint wp = waypoints[currentIndex];

        if (wp.faceWaypointDirection && wp.point != null)
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, wp.point.rotation, turnSpeed * Time.deltaTime);
        }

        waitTimer -= Time.deltaTime;
        if (waitTimer <= 0f) NextWaypoint();
    }

    /// <summary>
    /// Переключение на следующую точку
    /// </summary>
    private void NextWaypoint()
    {
        GoToWayPoint((currentIndex + 1) % waypoints.Length);
    }

    /// <summary>
    /// Отправление врага к точке с заданным индексом
    /// </summary>
    /// <param name="index"></param>
    private void GoToWayPoint(int index)
    {
        currentIndex = index;
        agent.isStopped = false;
        agent.SetDestination(waypoints[index].point.position);
        CurrentState = State.Patrol;
    }

    /// <summary>
    /// Реакция на "увидел игрока"
    /// </summary>
    private void HandleTargetSpotted()
    {
        if (CurrentState == State.Caught) return;

        CurrentState = State.Caught;
        agent.isStopped = true;
        PlayerCaught?.Invoke();
        Invoke(nameof(RestartScene), restartDelay);
    }

    /// <summary>
    /// Перезагрузка сцены
    /// </summary>
    private void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>
    /// Отображение пути
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (waypoints == null) return;
        Gizmos.color = Color.cyan;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i].point == null) continue;
            Vector3 p = waypoints[i].point.position;
            Gizmos.DrawSphere(p, 0.15f);

            Transform next = waypoints[(i + 1) % waypoints.Length].point;
            if (next != null) Gizmos.DrawLine(p, next.position);
        }
    }
}
