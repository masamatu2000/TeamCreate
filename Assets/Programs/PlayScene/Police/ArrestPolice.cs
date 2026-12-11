using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 確保された泥棒1人を出現地点まで連行する警備員。
/// </summary>
public class ArrestPoliceController : MonoBehaviour
{
    [Header("移動")]
    [SerializeField] private NavMeshAgent agent;

    [Header("ゲーム管理")]
    [SerializeField] private PlaySceneManager playSceneManager;

    [Header("連行時のお客さんの位置")]
    [SerializeField]
    private Vector3 customerCarryOffset =
        new Vector3(1.0f, 0.0f, 0.0f);

    [Header("警備員モデル")]
    [SerializeField] private GameObject idlePolice;
    [SerializeField] private GameObject walkPolice;

    private enum ArrestState
    {
        Idle,
        ApproachingCustomer,
        PreparingReturn,
        Returning
    }

    private const float CloneStoppingDistance = 3.0f;
    private const float ArrivalTolerance = 0.1f;

    private ArrestState state;
    private Customer targetCustomer;
    private Transform originalCustomerParent;
    private Vector3 startPosition;
    private Vector3 destination;
    private NavMeshPath path;
    private readonly List<Collider> disabledColliders = new List<Collider>();
    private readonly List<NavMeshObstacle> disabledObstacles = new List<NavMeshObstacle>();

    private void Awake()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (idlePolice != null)
        {
            idlePolice.SetActive(false);
        }

        if (walkPolice != null)
        {
            walkPolice.SetActive(false);
        }
    }

    /// <summary>
    /// 生成された警備員に対象を割り当てる。経路が取れたら確保に進める。
    /// </summary>
    public bool TryStartArrest(Customer customer, PlaySceneManager sceneManager)
    {
        if (state != ArrestState.Idle || customer == null)
        {
            return false;
        }

        gameObject.SetActive(true);

        if (agent == null || !agent.isOnNavMesh)
        {
            Debug.LogWarning("連行用警備員の出現地点をNavMesh上に設定してください", this);
            return false;
        }

        startPosition = agent.nextPosition;
        path = new NavMeshPath();
        agent.autoBraking = true;
        agent.stoppingDistance = CloneStoppingDistance;

        if (!TryMoveTo(customer.transform.position))
        {
            Debug.LogWarning("泥棒までの連行経路を設定できませんでした", this);
            return false;
        }

        if (sceneManager != null)
        {
            playSceneManager = sceneManager;
        }

        targetCustomer = customer;
        state = ArrestState.ApproachingCustomer;

        if (walkPolice != null)
        {
            walkPolice.SetActive(true);
        }

        return true;
    }

    private void Update()
    {
        if (state == ArrestState.Idle)
        {
            return;
        }

        if (targetCustomer == null || !targetCustomer.isActiveAndEnabled)
        {
            DetachCustomer();
            RestoreCustomerCollisions();
            Destroy(gameObject);
            return;
        }

        if (agent == null || !agent.isOnNavMesh)
        {
            FinishWithoutRoute();
            return;
        }

        if (state == ArrestState.PreparingReturn)
        {
            StartReturn();
            return;
        }

        if (agent.pathPending)
        {
            return;
        }

        if (HasArrived())
        {
            if (state == ArrestState.ApproachingCustomer)
            {
                BeginEscort();
            }
            else
            {
                FinishArrest();
            }

            return;
        }

        if (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            FinishWithoutRoute();
        }
    }

    private bool TryMoveTo(Vector3 position)
    {
        if (!agent.CalculatePath(position, path) ||
            path.status != NavMeshPathStatus.PathComplete)
        {
            return false;
        }

        destination = position;

        // すでに目的地の手前にいる場合は、移動を始めず次のUpdateで切り替える。
        if (path.corners.Length <= 1 && IsNearDestination())
        {
            agent.isStopped = true;
            agent.ResetPath();
            return true;
        }

        if (!agent.SetPath(path))
        {
            return false;
        }

        agent.isStopped = false;
        return true;
    }

    private bool HasArrived()
    {
        if (agent.hasPath)
        {
            return agent.pathStatus == NavMeshPathStatus.PathComplete &&
                agent.remainingDistance <= agent.stoppingDistance + ArrivalTolerance;
        }

        return IsNearDestination();
    }

    private bool IsNearDestination()
    {
        Vector3 offset = destination - agent.nextPosition;
        offset.y = 0.0f;
        float arrivalDistance = agent.stoppingDistance + ArrivalTolerance;
        return offset.sqrMagnitude <= arrivalDistance * arrivalDistance;
    }

    private void BeginEscort()
    {
        agent.isStopped = true;
        agent.ResetPath();

        NavMeshAgent customerAgent = targetCustomer.GetComponent<NavMeshAgent>();
        if (customerAgent != null && customerAgent.enabled)
        {
            if (customerAgent.isOnNavMesh)
            {
                customerAgent.ResetPath();
            }

            customerAgent.enabled = false;
        }

        foreach (Collider collider in targetCustomer.GetComponentsInChildren<Collider>(true))
        {
            if (collider.enabled)
            {
                collider.enabled = false;
                disabledColliders.Add(collider);
            }
        }

        foreach (NavMeshObstacle obstacle in targetCustomer.GetComponentsInChildren<NavMeshObstacle>(true))
        {
            if (obstacle.enabled)
            {
                obstacle.enabled = false;
                disabledObstacles.Add(obstacle);
            }
        }

        originalCustomerParent = targetCustomer.transform.parent;
        targetCustomer.transform.SetParent(transform);
        targetCustomer.transform.localPosition = customerCarryOffset;
        state = ArrestState.PreparingReturn;
    }

    private void StartReturn()
    {
        if (!TryMoveTo(startPosition))
        {
            FinishWithoutRoute();
            return;
        }

        state = ArrestState.Returning;
    }

    private void DetachCustomer()
    {
        if (targetCustomer != null && targetCustomer.transform.parent == transform)
        {
            targetCustomer.transform.SetParent(originalCustomerParent, true);
        }
    }

    private void RestoreCustomerCollisions()
    {
        foreach (Collider collider in disabledColliders)
        {
            if (collider != null)
            {
                collider.enabled = true;
            }
        }

        foreach (NavMeshObstacle obstacle in disabledObstacles)
        {
            if (obstacle != null)
            {
                obstacle.enabled = true;
            }
        }
    }

    private void FinishWithoutRoute()
    {
        Debug.LogWarning("連行経路を失ったため、確保済みの泥棒を退店処理します", this);
        FinishArrest();
    }

    private void FinishArrest()
    {
        state = ArrestState.Idle;

        if (targetCustomer != null)
        {
            // 警備員を破棄する前に、泥棒を元の階層へ戻して非表示にする。
            DetachCustomer();
            targetCustomer.gameObject.SetActive(false);
            targetCustomer = null;

            if (playSceneManager != null)
            {
                playSceneManager.CustomerExited();
            }
        }

        RestoreCustomerCollisions();
        Destroy(gameObject);
    }
}
