using UnityEngine;
using UnityEngine.AI;

public class EnemyNavMeshAI : MonoBehaviour
{
    private enum EnemyStates
    {
        Idle,
        Patrol,
        Chase,
        Attack
    }

    [Header("References")]
    [SerializeField] Transform player;
    [SerializeField] Transform[] patrolPoints;

    [Header("Detection")]
    [SerializeField] private float chaseRange = 10f;
    [SerializeField] private float loseRange = 16f;
    [SerializeField] private float attackRange = 0.01f;

    [Header("Movement")]
    [SerializeField] float walkSpeed = 2f;
    [SerializeField] float runSpeed = 4f;
    [SerializeField] float patrolStoppingDistance = 0.2f;
    [SerializeField] float chaseStoppingDistance = 1.0f;
    [SerializeField] float waypointReachDistance = .5f;

    [Header("Miscellaneous")]
    [SerializeField] float waypointBreakTime = 3f;
    [SerializeField] bool randomPatrol = false;

    [Header("Animation")]
    [SerializeField] string speedParameter = "Speed";
    [SerializeField] float animationDampTimer = .5f;

    private NavMeshAgent _agent;
    private Animator _animator;
    private EnemyStates currentState;
    private bool stateInitialized;
    private int patrolIndex;
    private float waitTimer;

    private bool HasPatrolPoints
    {
        get
        {
            return patrolPoints != null && patrolPoints.Length > 0;
        }
    }

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Start()
    {
        if (HasPatrolPoints)
        {
            ChangeState(EnemyStates.Patrol);
        }
        else
        {
            ChangeState(EnemyStates.Idle);
        }

    }

    void Update()
    {
        CheckForPlayer();

        switch (currentState)
        {
            case EnemyStates.Idle:
                UpdateIdle();
                break;
            case EnemyStates.Patrol:
                UpdatePatrol();
                break;
            case EnemyStates.Chase:
                UpdateChase();
                break;
            case EnemyStates.Attack:
                UpdateAttack();
                break;
        }

        UpdateAnimations();
    }

    private void CheckForPlayer()
    {
        if (player == null)
        {
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position); //measures the distance between the enemy and the player character

        if(currentState != EnemyStates.Chase && distanceToPlayer <= chaseRange) // if the enemy is not chasing AND the distance of the player is near the enemy, enemy chases the player
        {
            ChangeState(EnemyStates.Chase);
        }
        else if(currentState == EnemyStates.Chase && distanceToPlayer >= loseRange) // if the enemy is chasing AND the player is out of chase range, the enemy will patrol.
        {
            ChangeState(EnemyStates.Patrol);
        }
    }

    private void ChangeState (EnemyStates newState)
    {
        if (stateInitialized && currentState == newState)
        {
            return;
        }

        stateInitialized = true;
        currentState = newState;
        switch(currentState)
        {
            case EnemyStates.Idle:
                EnterIdle();
                break;
            case EnemyStates.Patrol:
                EnterPatrol();
                break;
            case EnemyStates.Chase:
                EnterChase();
                break;
            case EnemyStates.Attack:
                EnterAttack();
                break;
        }
    }

    private bool ReachedDestination()
    {
        if (_agent.pathPending)
        {
            return false;
        }
        if(_agent.remainingDistance == Mathf.Infinity)
        {
            return false;
        }

        float reachedDistance = Mathf.Max(_agent.stoppingDistance, waypointReachDistance);

        return _agent.remainingDistance <= reachedDistance;
    }

    private void SetCurrentPatrolDestination()
    {
        if (!HasPatrolPoints) return;

        Transform point = patrolPoints[patrolIndex];
        if(point == null)
        {
            ChooseNextPatrolPoint();
            point = patrolPoints[patrolIndex];
        }
        else
        {
            _agent.SetDestination(point.position);
        }
    }

    private void ChooseNextPatrolPoint()
    {
        // if there are no patrol points, do nothing
        if(!HasPatrolPoints)
        {
            return;
        }
        // if random patrol is enabled and there is more than one patrol point
        if(randomPatrol && patrolPoints.Length > 1)
        {
            // logic for random patrolling
            int nextIndex = patrolIndex;
            while(nextIndex == patrolIndex)
            {
                nextIndex = Random.Range(0, patrolPoints.Length);
            }
            patrolIndex = nextIndex;
        }
        else
        {
            patrolIndex++;

            if(patrolIndex >= patrolPoints.Length) //resets the patrol points to zero
            {
                patrolIndex = 0;
            }
        }

       
    }

    //All Enemy States (Idle, Patrol, Chase)

    private void EnterIdle()
    {
        _agent.isStopped = true; // prevents nav mesh agent from moving
        _agent.ResetPath(); // clears the current path
        waitTimer = 0f; // clears the timer
    }
    private void UpdateIdle()
    {
        //Add code here if you want the AI to do other actions while idle
    }

    private void EnterPatrol()
    {
        _agent.isStopped = false; // allows the AI to move
        _agent.angularSpeed = walkSpeed; // sets the AI speed to walk speed
        _agent.stoppingDistance = patrolStoppingDistance; // stops the AI on a certain distance during patrol
        waitTimer = 0;
        SetCurrentPatrolDestination(); //moves the AI towards the current patrol point
    }
    private void UpdatePatrol()
    {
        if(!HasPatrolPoints) //if patrol points were removed, change state to idle
        {
            ChangeState(EnemyStates.Idle);
            return;
        }

        if(!ReachedDestination()) //if the AI has not reached its destination, KEEP MOVING
        {
            return;
        }
        //if the AI has reached a patrol point
        _agent.isStopped = true;
        waitTimer += Time.deltaTime;
        if(waitTimer >= waypointBreakTime) // if AI has waited long enough on patrol point
        {
            waitTimer = 0; //resets timer
            ChooseNextPatrolPoint(); // lets the AI choose the next patrol to move again
            _agent.isStopped = false;
            SetCurrentPatrolDestination();
        }


    }

    private void EnterChase()
    {
        _agent.isStopped = false;
        _agent.angularSpeed = runSpeed;
        _agent.stoppingDistance = chaseStoppingDistance;
        waitTimer = 0f;
    }
    private void UpdateChase()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        if (player == null) //if the player doesn't exist
        {
            if (HasPatrolPoints)
            {
                ChangeState(EnemyStates.Patrol);
            }
            else
            {
                ChangeState(EnemyStates.Idle);
            }
        }
       
        if (distanceToPlayer <= chaseStoppingDistance)
        {
            // Attack State
            _agent.isStopped = true;
            _agent.ResetPath();
        }
        else
        {
            _agent.isStopped = false;
            _agent.SetDestination(player.position);
        }
    }

    private void EnterAttack()
    {
        _agent.isStopped = true;
        _agent.ResetPath();
        waitTimer = 0f;
    }

    private void UpdateAttack()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer <= attackRange)
        {
            _agent.isStopped = true;
            ChangeState(EnemyStates.Attack);
            
        }
        else
        {
            _agent.isStopped = false;
            _agent.ResetPath();
        }

    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, loseRange);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

    private void UpdateAnimations()
    {
        float animationSpeed = 0;

        bool isMoving = _agent.velocity.magnitude > 0.05 && !_agent.isStopped; // bool if agent is moving

        if(currentState == EnemyStates.Patrol && isMoving)
        {
            animationSpeed = 0.5f;
        }
        else if (currentState == EnemyStates.Chase && isMoving)
        {
            animationSpeed = 1.0f;
        }

        //GUIDE
        // IDLE = 0
        // WALK = 0.5
        // RUN = 1
        _animator.SetFloat(speedParameter, animationSpeed, animationDampTimer, Time.deltaTime);
    }
}
