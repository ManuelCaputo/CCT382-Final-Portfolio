// EnemyAI.cs
using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public enum EnemyState { Patrol, Alert, Investigate, Chase, Attack }

// NIGHT: who this monster goes after.
public enum EnemyGoal { Player, Base }

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour, IDamageable
{
    // NIGHT: raised once when any enemy dies (NightManager counts kills with this).
    public static event Action<EnemyAI> Died;

    [Header("References")]
    [Tooltip("Leave empty to auto-find the player (the object with the Revolver).")]
    public Transform player;
    public Transform[] waypoints;
    [Tooltip("The enemy model's SkinnedMeshRenderer (used for the color swap).")]
    public Renderer bodyRenderer;
    [Tooltip("Which material slot on the renderer gets swapped. Usually 0.")]
    public int materialIndex = 0;
    [Tooltip("Leave empty to find the Animator on the model automatically.")]
    public Animator animator;

    [Header("Goal (night mode)")]
    [Tooltip("Player = detects and chases the player. Base = ignores the player and attacks the base camp. The spawner can override this.")]
    public EnemyGoal goal = EnemyGoal.Player;
    [Tooltip("Goal = Player only: knows where the player is from the moment it spawns, so it hunts without needing to see you first.")]
    public bool huntPlayerFromSpawn = false;

    [Header("Base camp attack (Goal = Base)")]
    [Tooltip("How close to the edge of the camp it must be to hit it. Use a larger value for a big boss.")]
    public float campAttackRange = 2.5f;
    [Tooltip("Damage per hit on the base camp. The hit rate is Attack Cooldown.")]
    public float campDamagePerHit = 10f;

    [Header("Animation state names (match your Animator Controller; leave blank or wrong if the model has no such clip)")]
    public string idleAnim = "Idle";
    public string walkAnim = "Walk";
    public string runAnim = "Run";
    public string jumpAnim = "Jump";
    public string attackAnim = "Attack";
    public string deathAnim = "Death";
    [Tooltip("Seconds to wait after dying before the enemy is removed (when a death animation exists).")]
    public float deathDestroyDelay = 3f;
    [Tooltip("Seconds before the enemy is removed when the model has NO death animation.")]
    public float noDeathAnimDelay = 0.5f;

    [Header("State colors (material swap)")]
    public Material patrolMaterial;   // green
    public Material alertMaterial;    // yellow (also used for Investigate)
    public Material chaseMaterial;    // red (also used for Attack)

    [Header("Indicator")]
    [Tooltip("Shows a yellow ? when alerted/investigating and a red ! when it finds you.")]
    public bool showIndicator = true;
    [Tooltip("How long the red ! stays visible after the enemy finds you.")]
    public float exclamationDuration = 1.5f;
    public float indicatorHeight = 2.3f;
    public float indicatorSize = 0.25f;

    [Header("Health bar (appears once the enemy has detected you)")]
    public bool showHealthBar = true;
    [Tooltip("Height above the enemy. Read once when the game starts.")]
    public float healthBarHeight = 2f;
    [Tooltip("Width of the bar in world units.")]
    public float healthBarWidth = 1f;
    public Color healthFullColor = new Color(0.25f, 0.85f, 0.3f);
    public Color healthLowColor = new Color(0.9f, 0.15f, 0.15f);
    public Color healthBackColor = new Color(0f, 0f, 0f, 0.7f);

    [Header("Idle behaviour")]
    [Tooltip("Tick = stand still at the starting spot (ignores waypoints). Untick = patrol between waypoints.")]
    public bool standStill = false;

    [Header("Detection (circle)")]
    [Tooltip("The enemy notices the player inside this radius (if nothing blocks the line of sight).")]
    public float detectionRadius = 15f;
    [Tooltip("Once chasing, the enemy only loses the player beyond this radius. Keep it bigger than Detection Radius.")]
    public float chaseLoseRadius = 25f;
    public float eyeHeight = 1f;
    public float playerAimHeight = 1f;
    [Tooltip("Layers the sight ray can hit. Walls must be included.")]
    public LayerMask visionMask = ~0;
    [Tooltip("Seconds the enemy knows exactly where the player is after being shot.")]
    public float hitTrackTime = 5f;

    [Header("Patrol")]
    public float patrolSpeed = 2f;
    public float waypointTolerance = 0.5f;
    public float waypointWait = 1f;

    [Header("Alert")]
    [Tooltip("Seconds the enemy freezes when it spots you. Set it to about the length of your Jump clip.")]
    public float alertTime = 1f;

    [Header("Movement feel")]
    [Tooltip("How fast the enemy turns (degrees per second). Higher = snappier.")]
    public float turnSpeed = 540f;
    [Tooltip("How quickly the enemy speeds up and slows down. Higher = less sliding.")]
    public float acceleration = 30f;

    [Header("Investigate")]
    public float investigateSpeed = 3.5f;
    [Tooltip("Seconds spent looking around at the last known position.")]
    public float investigateLookTime = 3f;
    public float lookSpinSpeed = 90f;

    [Header("Chase")]
    public float chaseSpeed = 4.5f;
    [Tooltip("Seconds without line of sight before giving up and investigating.")]
    public float loseSightTime = 4f;
    [Tooltip("How close the enemy runs up to the player.")]
    public float chaseStopDistance = 1.2f;

    [Header("Attack")]
    [Tooltip("Must be bigger than Chase Stop Distance.")]
    public float attackRange = 2f;
    [Tooltip("Set this to about the length of your Attack clip.")]
    public float attackCooldown = 1f;
    [Tooltip("Health removed from the player on each hit (player has 100 by default).")]
    public float damagePerHit = 20f;
    [Tooltip("Only used if no PlayerHealth script is found on the player.")]
    public int hitsToCatch = 3;

    [Header("Events (assets)")]
    [Tooltip("Raised when the player dies. Leave EMPTY in the night scene.")]
    public VoidEventChannel playerCaught;
    [Tooltip("Optional: raised when this enemy dies. Leave EMPTY in the night scene.")]
    public VoidEventChannel onDeath;

    [Header("Health")]
    public float health = 50f;

    public EnemyState State { get; private set; }

    NavMeshAgent agent;
    PlayerHealth playerHealth;
    TextMesh label;
    string currentAnim;
    int waypointIndex;
    bool waiting;
    float waitTimer;

    // Guard post (used when Stand Still is ticked)
    Vector3 homePos;
    Quaternion homeRot;
    bool atPost;

    float stateTimer;
    float lastSeenTime;
    float nextAttackTime;
    float exclamationTimer;
    float provokedUntil;
    float nextRetarget;          // NIGHT: how often a base monster refreshes its path
    Vector3 lastKnownPos;
    bool arrived;
    int hitsLanded;
    bool caught;
    bool dead;

    float maxHealth;
    GameObject healthBarRoot;
    RectTransform healthFillRect;
    Image healthFillImage;

    // NIGHT: called by the spawner right after it creates the monster.
    public void Configure(EnemyGoal newGoal, bool hunt)
    {
        goal = newGoal;
        huntPlayerFromSpawn = hunt;
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
        if (animator != null) animator.applyRootMotion = false; // the NavMeshAgent moves the enemy

        agent.angularSpeed = turnSpeed;
        agent.acceleration = acceleration;

        homePos = transform.position;
        homeRot = transform.rotation;

        CreateLabel();
        maxHealth = health;
        CreateHealthBar();
    }

    void Start()
    {
        if (player == null)
        {
            var rev = FindFirstObjectByType<Revolver>();
            if (rev != null) player = rev.transform;
        }

        if (player != null) playerHealth = player.GetComponentInParent<PlayerHealth>();
        if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth == null)
            Debug.LogWarning("EnemyAI: no PlayerHealth found, falling back to counting hits.");

        // NIGHT: base monsters head straight for the camp.
        if (goal == EnemyGoal.Base)
        {
            SetState(EnemyState.Chase);
            return;
        }

        SetState(EnemyState.Patrol);

        // NIGHT: player-goal monsters can hunt the player from the moment they spawn.
        if (huntPlayerFromSpawn && player != null)
        {
            provokedUntil = Time.time + 8f;
            lastKnownPos = player.position;
            lastSeenTime = Time.time;
            SetState(EnemyState.Chase);
        }
    }

    void Update()
    {
        if (dead || caught) return;

        // NIGHT: base monsters ignore the player and go after the camp.
        if (goal == EnemyGoal.Base)
        {
            BaseUpdate();
            return;
        }

        // While chasing or attacking, the bigger radius applies so the enemy doesn't drop the player easily.
        bool engaged = State == EnemyState.Chase || State == EnemyState.Attack;
        bool sees = player != null && CanSeePlayer(engaged ? chaseLoseRadius : detectionRadius);

        // Recently shot: the enemy knows where the player is, whatever the distance or walls.
        if (player != null && Time.time < provokedUntil) sees = true;

        if (sees)
        {
            lastKnownPos = player.position;
            lastSeenTime = Time.time;
        }

        switch (State)
        {
            case EnemyState.Patrol: PatrolUpdate(sees); break;
            case EnemyState.Alert: AlertUpdate(sees); break;
            case EnemyState.Investigate: InvestigateUpdate(sees); break;
            case EnemyState.Chase: ChaseUpdate(sees); break;
            case EnemyState.Attack: AttackUpdate(); break;
        }
    }

    // Runs every frame: health bar, symbol, "!" timer, and keeps them facing the camera.
    void LateUpdate()
    {
        UpdateHealthBar();

        if (label == null) return;

        if (exclamationTimer > 0f) exclamationTimer -= Time.deltaTime;

        bool found = exclamationTimer > 0f;
        bool alerted = State == EnemyState.Alert || State == EnemyState.Investigate;
        bool show = showIndicator && !dead && (found || alerted);

        label.gameObject.SetActive(show);
        if (!show) return;

        label.text = found ? "!" : "?";
        label.color = found ? Color.red : Color.yellow;

        if (Camera.main != null)
            label.transform.rotation = Camera.main.transform.rotation; // billboard
    }

    // ================= NIGHT: attack the base camp =================
    void BaseUpdate()
    {
        var camp = BaseCamp.Instance;
        if (camp == null || camp.IsDestroyed)
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
            PlayAnim(idleAnim);
            return;
        }

        float d = camp.DistanceFrom(transform.position);

        // In range, or stuck right next to the camp because the NavMesh ends a bit short of it.
        bool inRange = d <= campAttackRange
                    || (d <= campAttackRange + 3f && !agent.pathPending && agent.velocity.sqrMagnitude < 0.05f);

        if (inRange)
        {
            if (State != EnemyState.Attack) SetState(EnemyState.Attack);
            agent.isStopped = true;
            FaceTowards(camp.Center);
            PlayAnim(attackAnim, 0.15f, idleAnim);

            if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                camp.TakeDamage(campDamagePerHit);
            }
            return;
        }

        if (State != EnemyState.Chase) SetState(EnemyState.Chase);
        agent.isStopped = false;

        if (Time.time >= nextRetarget)
        {
            nextRetarget = Time.time + 0.3f;
            agent.SetDestination(camp.ApproachPoint(transform.position));
        }

        PlayAnim(runAnim, 0.15f, walkAnim);
    }

    // ================= State changes =================
    void SetState(EnemyState newState)
    {
        EnemyState old = State;
        State = newState;
        stateTimer = 0f;

        // Show the "!" only when the enemy first locks onto the player (not when switching Chase <-> Attack).
        bool wasEngaged = old == EnemyState.Chase || old == EnemyState.Attack;
        if (newState == EnemyState.Chase && !wasEngaged && goal == EnemyGoal.Player)
            exclamationTimer = exclamationDuration;
        if (newState == EnemyState.Patrol || newState == EnemyState.Investigate) exclamationTimer = 0f;

        switch (newState)
        {
            case EnemyState.Patrol:
                agent.isStopped = false;
                agent.stoppingDistance = 0f;
                agent.autoBraking = true;
                agent.speed = patrolSpeed;
                waiting = false;
                atPost = false;
                SetMaterial(patrolMaterial);
                if (standStill)
                {
                    agent.SetDestination(homePos);   // walk back to the guard post
                    PlayAnim(walkAnim);
                }
                else
                {
                    PlayAnim(walkAnim);
                    GoToWaypoint();
                }
                break;

            case EnemyState.Alert:
                agent.isStopped = true;
                stateTimer = alertTime;
                SetMaterial(alertMaterial);
                PlayAnim(jumpAnim, 0.05f, idleAnim);   // "I spotted you!"
                break;

            case EnemyState.Investigate:
                agent.isStopped = false;
                agent.stoppingDistance = 0f;
                agent.autoBraking = true;
                agent.speed = investigateSpeed;
                arrived = false;
                stateTimer = investigateLookTime;
                agent.SetDestination(lastKnownPos);
                SetMaterial(alertMaterial);
                PlayAnim(walkAnim);
                break;

            case EnemyState.Chase:
                agent.isStopped = false;
                agent.stoppingDistance = chaseStopDistance;
                agent.autoBraking = false;   // no slowing down at each new destination
                agent.speed = chaseSpeed;
                SetMaterial(chaseMaterial);
                PlayAnim(runAnim, 0.15f, walkAnim);
                break;

            case EnemyState.Attack:
                agent.isStopped = false;     // never freeze: keep following the player
                agent.stoppingDistance = chaseStopDistance;
                agent.autoBraking = false;
                agent.speed = chaseSpeed;
                nextAttackTime = Time.time + 0.4f; // short wind-up before the first hit
                SetMaterial(chaseMaterial);
                break;
        }
    }

    // ================= PATROL / STAND STILL =================
    void PatrolUpdate(bool sees)
    {
        if (sees) { SetState(EnemyState.Alert); return; }

        if (standStill) { GuardUpdate(); return; }

        if (waypoints == null || waypoints.Length == 0) return;

        if (waiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                waiting = false;
                waypointIndex = (waypointIndex + 1) % waypoints.Length;
                GoToWaypoint();
                PlayAnim(walkAnim);
            }
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= waypointTolerance)
        {
            waiting = true;
            waitTimer = waypointWait;
            PlayAnim(idleAnim);
        }
    }

    // Stand at the starting spot, idle, facing the starting direction.
    void GuardUpdate()
    {
        Vector3 flat = homePos - transform.position;
        flat.y = 0f;

        // Not at the post yet (just spawned away from it, or came back from a chase): walk there.
        if (flat.magnitude > waypointTolerance + 0.3f)
        {
            if (atPost)
            {
                atPost = false;
                agent.isStopped = false;
                agent.SetDestination(homePos);
                PlayAnim(walkAnim);
            }
            return;
        }

        // Arrived: stop, idle, and turn back to the original facing.
        if (!atPost)
        {
            atPost = true;
            agent.isStopped = true;
            PlayAnim(idleAnim);
        }
        transform.rotation = Quaternion.RotateTowards(transform.rotation, homeRot, turnSpeed * Time.deltaTime);
    }

    void GoToWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        agent.SetDestination(waypoints[waypointIndex].position);
    }

    // ================= ALERT =================
    void AlertUpdate(bool sees)
    {
        FaceTowards(lastKnownPos);
        stateTimer -= Time.deltaTime;

        if (stateTimer > 0f) return;

        // Alert time is over: still sees the player -> chase, otherwise go check the spot.
        SetState(sees ? EnemyState.Chase : EnemyState.Investigate);
    }

    // ================= INVESTIGATE =================
    void InvestigateUpdate(bool sees)
    {
        if (sees) { SetState(EnemyState.Chase); return; }

        if (!arrived)
        {
            if (!agent.pathPending && agent.remainingDistance <= waypointTolerance)
            {
                arrived = true;
                agent.isStopped = true;
                PlayAnim(idleAnim);
            }
            return;
        }

        // Look around at the last known position, then give up.
        transform.Rotate(0f, lookSpinSpeed * Time.deltaTime, 0f);
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f) SetState(EnemyState.Patrol);
    }

    // ================= CHASE =================
    void ChaseUpdate(bool sees)
    {
        float dist = Vector3.Distance(transform.position, player.position);

        // Re-target every frame: follow the player exactly, or head to the last spot seen if hidden.
        agent.SetDestination(sees ? player.position : lastKnownPos);

        if (!sees && Time.time - lastSeenTime > loseSightTime)
        {
            SetState(EnemyState.Investigate);
            return;
        }

        if (dist <= attackRange) SetState(EnemyState.Attack);
    }

    // ================= ATTACK =================
    void AttackUpdate()
    {
        float dist = Vector3.Distance(transform.position, player.position);

        // Player got away: straight back to chasing (no stopping).
        if (dist > attackRange * 1.3f)
        {
            SetState(EnemyState.Chase);
            return;
        }

        // Keep following the player, so sidestepping doesn't make the enemy stand still.
        agent.SetDestination(player.position);

        // Moving = run animation. Standing in range = attack animation (falls back if the model has none).
        if (agent.velocity.magnitude > 0.6f) PlayAnim(runAnim, 0.15f, walkAnim);
        else { FaceTowards(player.position); PlayAnim(attackAnim, 0.15f, idleAnim); }

        if (Time.time >= nextAttackTime && dist <= attackRange)
        {
            nextAttackTime = Time.time + attackCooldown;
            DoAttack();
        }
    }

    void DoAttack()
    {
        bool playerDead;

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damagePerHit);
            Debug.Log($"EnemyAI: hit the player, health now {playerHealth.CurrentHealth}");
            playerDead = playerHealth.IsDead;
        }
        else
        {
            hitsLanded++;
            Debug.Log($"EnemyAI: hit the player ({hitsLanded}/{hitsToCatch})");
            playerDead = hitsLanded >= hitsToCatch;
        }

        if (playerDead)
        {
            caught = true;
            agent.isStopped = true;
            PlayAnim(idleAnim);
            if (playerCaught != null) playerCaught.Raise();
        }
    }

    // ================= VISION (circle + line of sight) =================
    bool CanSeePlayer(float radius)
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * playerAimHeight;
        Vector3 toPlayer = target - eye;

        // 1. Inside the circle?
        if (toPlayer.magnitude > radius) return false;

        // 2. Nothing in the way?
        if (Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, radius,
                            visionMask, QueryTriggerInteraction.Ignore))
        {
            return hit.transform.root == player.root;
        }
        return false;
    }

    // ================= HELPERS =================
    void FaceTowards(Vector3 worldPos)
    {
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    // True if the Animator Controller has a state with this name.
    bool HasAnim(string stateName)
    {
        return animator != null
            && animator.runtimeAnimatorController != null
            && !string.IsNullOrEmpty(stateName)
            && animator.HasState(0, Animator.StringToHash(stateName));
    }

    // Plays an animator state by name. If the model doesn't have it, tries the fallback, then Idle.
    void PlayAnim(string stateName, float fade = 0.15f, string fallback = null)
    {
        if (animator == null) return;

        string use = null;
        if (HasAnim(stateName)) use = stateName;
        else if (HasAnim(fallback)) use = fallback;
        else if (HasAnim(idleAnim)) use = idleAnim;

        if (use == null || use == currentAnim) return;

        currentAnim = use;
        animator.CrossFadeInFixedTime(use, fade);
    }

    void SetMaterial(Material m)
    {
        if (bodyRenderer == null || m == null) return;

        var mats = bodyRenderer.materials;           // copy of this enemy's materials
        if (materialIndex < 0 || materialIndex >= mats.Length) return;
        mats[materialIndex] = m;
        bodyRenderer.materials = mats;
    }

    void CreateLabel()
    {
        var go = new GameObject("AlertIndicator");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * indicatorHeight;
        label = go.AddComponent<TextMesh>();
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontStyle = FontStyle.Bold;
        label.characterSize = indicatorSize;
        label.fontSize = 100;
        go.SetActive(false);
    }

    void CreateHealthBar()
    {
        healthBarRoot = new GameObject("EnemyHealthBar", typeof(RectTransform));
        healthBarRoot.transform.SetParent(transform, false);
        healthBarRoot.transform.localPosition = Vector3.up * healthBarHeight;

        var canvas = healthBarRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var rootRect = healthBarRoot.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(100f, 12f);
        rootRect.localScale = Vector3.one * (healthBarWidth / 100f);

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(healthBarRoot.transform, false);
        var bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = bgRect.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = healthBackColor;

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg.transform, false);
        healthFillRect = fill.GetComponent<RectTransform>();
        healthFillImage = fill.GetComponent<Image>();
        healthFillRect.anchorMin = Vector2.zero;
        healthFillRect.offsetMin = new Vector2(2f, 2f);
        healthFillRect.offsetMax = new Vector2(-2f, -2f);

        healthBarRoot.SetActive(false);
    }

    // Shows the bar only after the enemy has detected the player, and keeps it facing the camera.
    void UpdateHealthBar()
    {
        if (healthBarRoot == null) return;

        bool show = showHealthBar && !dead && State != EnemyState.Patrol;
        healthBarRoot.SetActive(show);
        if (!show) return;

        float fraction = maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
        healthFillRect.anchorMax = new Vector2(fraction, 1f);
        healthFillImage.color = Color.Lerp(healthLowColor, healthFullColor, fraction);

        if (Camera.main != null)
            healthBarRoot.transform.rotation = Camera.main.transform.rotation; // billboard
    }

    // ================= DAMAGE / DEATH (revolver bullets call TakeDamage) =================
    public void TakeDamage(float amount)
    {
        if (dead) return;

        health -= amount;
        if (health <= 0f) { Die(); return; }

        NoticeAttacker();
    }

    // Being shot reveals the player, even from far outside the detection radius.
    void NoticeAttacker()
    {
        if (goal == EnemyGoal.Base) return;   // NIGHT: base monsters ignore the player, even when shot
        if (player == null || caught) return;

        provokedUntil = Time.time + hitTrackTime;
        lastKnownPos = player.position;
        lastSeenTime = Time.time;

        if (State != EnemyState.Chase && State != EnemyState.Attack)
            SetState(EnemyState.Chase);
    }

    void Die()
    {
        dead = true;

        if (agent.isOnNavMesh) agent.isStopped = true;
        agent.enabled = false;

        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (label != null) label.gameObject.SetActive(false);
        if (healthBarRoot != null) healthBarRoot.SetActive(false);

        // Models without a death animation just disappear quickly instead of freezing in place.
        bool hasDeathAnim = HasAnim(deathAnim);
        if (hasDeathAnim) PlayAnim(deathAnim, 0.1f);

        if (onDeath != null) onDeath.Raise();
        Died?.Invoke(this);   // NIGHT: lets the NightManager count this kill

        Destroy(gameObject, hasDeathAnim ? deathDestroyDelay : noDeathAnimDelay);
    }

    // ================= DEBUG GIZMOS (select the enemy to see the circles) =================
    void OnDrawGizmosSelected()
    {
        Vector3 c = transform.position + Vector3.up * 0.1f;

        Gizmos.color = Color.yellow;
        DrawCircle(c, detectionRadius);

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        DrawCircle(c, chaseLoseRadius);

        Gizmos.color = Color.magenta;
        DrawCircle(c, attackRange);

        Gizmos.color = Color.cyan;
        DrawCircle(c, campAttackRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(lastKnownPos, 0.5f);
    }

    void DrawCircle(Vector3 center, float radius)
    {
        const int segments = 48;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 next = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}