using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Watermelon.AI;

namespace Watermelon
{
    public class HelperBehavior : MonoBehaviour, INavMeshAgent, ICharacterGraphics<HelperGraphics>, IHitter, IResourceGiver, IResourceCarrier, IWorldElement, ICharacter, ICombatTarget, IGuardedRescueTarget, IRaftPassenger, IBarrierCrosser
    {
        private const int MAX_PATH_CORNERS = 16;
        private const float MIN_CROSSING_SPEED = 0.05f;

        private readonly Vector3[] pathCorners = new Vector3[MAX_PATH_CORNERS];

        public static readonly int MOVEMENT_MULTIPLIER_HASH = Animator.StringToHash("Movement Multiplier");

        public static readonly int WAITING_HASH = Animator.StringToHash("Opening");
        public static readonly int SITTING_HASH = Animator.StringToHash("Sitting");

        private const string SAVE_KEY_PREFIX = "helper_";

        public static string GetSaveKey(string helperId) => SAVE_KEY_PREFIX + helperId;

        public int InitialisationOrder => 10;

        [UniqueID, Order(-1)]
        [SerializeField] string id;
        public string ID => id;

        [Order(-1)]
        [SerializeField] HelperData helperData;
        public HelperData HelperData => helperData;

        [Order(-1)]
        [SerializeField] HelperGraphics defaultGraphics;

        [BoxGroup("Opening")]
        [SerializeField] Transform customRestPoint;

        [Space]
        [BoxGroup("Opening")]
        [SerializeField] bool specialOpeningLogic = false;

        [ShowIf("specialOpeningLogic")]
        [BoxGroup("Opening")]
        [SerializeField] bool disableObjectIfZoneIsLocked = false;

        [ShowIf("specialOpeningLogic")]
        [BoxGroup("Opening")]
        [SerializeField] GroundTileComplexBehavior[] linkedTiles;
        [ShowIf("specialOpeningLogic")]
        [BoxGroup("Opening")]
        [SerializeField] BuildingComplexBehavior[] linkedBuildings;

        [Space]
        [ShowIf("specialOpeningLogic")]
        [BoxGroup("Opening")]
        [SerializeField] AnimationClip openingAnimation;

        [ShowIf("specialOpeningLogic")]
        [BoxGroup("Opening")]
        [SerializeField] bool waitForExternalRelease;
        public bool WaitForExternalRelease => waitForExternalRelease;

        [BoxGroup("Settings")]
        [SerializeField] HelperTaskType availableTasks;
        public HelperTaskType AvailableTaskTypes => availableTasks;

        [BoxGroup("Settings")]
        [SerializeField] float tasksDistance = 0;
        public float TasksDistance => tasksDistance;

        [BoxGroup("Settings")]
        [SerializeField, Min(0f)] float idleUnitsPerMinute = 6f;
        public float IdleUnitsPerMinute => idleUnitsPerMinute;

        private int idleDeliveredUnits;
        private float idleMeasureStartTime;

        public int IdleDeliveredUnits => idleDeliveredUnits;

        public float IdleActiveMinutes => Mathf.Max(0f, (IdleClock.Now - idleMeasureStartTime) / 60f);

        public void ResetIdleMeasurement()
        {
            idleDeliveredUnits = 0;
            idleMeasureStartTime = IdleClock.Now;
        }

        [BoxGroup("Health")]
        [SerializeField, Min(1f)] float maxHealth = 100f;
        public float MaxHealth => isHealthInitialised ? healthBehavior.MaxHealth : maxHealth;

        [BoxGroup("Health")]
        [SerializeField] HealthBehavior healthBehavior;
        public HealthBehavior Health => healthBehavior;

        [BoxGroup("Health")]
        [SerializeField, Min(0f)] float regenerationDelay = 5f;

        [BoxGroup("Health")]
        [SerializeField, Min(0f)] float regenerationPerSecond = 10f;

        [BoxGroup("Health")]
        [SerializeField, Min(0f)] float recoveryDuration = 5f;

        [BoxGroup("Combat")]
        [SerializeField, Min(0f)] float combatDamage = 10f;
        public float CombatDamage => combatDamage;

        [BoxGroup("Combat")]
        [SerializeField, Min(0f)] float combatRange = 1.25f;
        public float CombatRange => combatRange;

        [BoxGroup("Combat")]
        [SerializeField, Min(0f)] float combatCooldown = 1f;
        public float CombatCooldown => combatCooldown;

        [BoxGroup("Combat")]
        [SerializeField, Min(0f)] float aggroRadius = 6f;
        public float AggroRadius => aggroRadius;

        [Space]
        [BoxGroup("Settings")]
        [SerializeField] SimpleEmoteBehavior emoteBehavior;
        public SimpleEmoteBehavior EmoteBehavior => emoteBehavior;

        [Space]
        [BoxGroup("Settings")]
        [SerializeField] HelperInventory inventory;
        public HelperInventory Inventory => inventory;

        // Components
        protected NavMeshAgentBehaviour navMeshAgentBehaviour;
        public NavMeshAgentBehaviour NavMeshAgentBehaviour => navMeshAgentBehaviour;

        protected NavMeshAgent navMeshAgent;
        protected Rigidbody characterRigidbody;
        protected Animator characterAnimator;

        protected Collider characterCollider;
        public Collider CharacterCollider => characterCollider;

        public Transform Transform => transform;
        public Transform SnappingTransform => transform;
        public bool IsPlayer => false;
        public bool IsDead => healthBehavior != null && healthBehavior.IsDepleted;
        public bool IsRecovering { get; private set; }
        public CombatFaction Faction => CombatFaction.Friendly;
        public CombatTargetType TargetType => CombatTargetType.Helper;
        public bool CanBeTargeted => isInitialised && isOpeningCompleted && !IsDead && !IsRecovering &&
            isActiveAndEnabled && gameObject.activeInHierarchy && (characterCollider == null || characterCollider.enabled);

        // Graphics
        private CharacterGraphicsHolder<HelperGraphics> graphicsHolder;
        public HelperGraphics Graphics => graphicsHolder.CharacterGraphics;

        // State machine
        private HelperStateMachine stateMachine;

        // Gathering
        private AbstractHitableBehavior targetHitableBehavior;
        public AbstractHitableBehavior TtargetHitableBehavior => targetHitableBehavior;

        private ICombatTarget combatTarget;
        public ICombatTarget CombatTarget => combatTarget;

        private ActionContext actionContext;
        private float nextCombatAttackTime;
        private float defaultStoppingDistance;

        private CurrencyType resourceType;
        public CurrencyType ResourceType => resourceType;

        private HelperSave helperSave;

        private bool isStoringResourcesActive;
        public bool IsStoringResourcesActive => isStoringResourcesActive;

        private bool isSnappingActive;

        private BaseTask activeTask;
        public BaseTask ActiveTask => activeTask;

        private bool isRunning;
        public bool IsRunning => isRunning;

        public bool IsOpened => isPresent && !hasRelocated && helperSave != null && helperSave.IsOpened;

        private bool isPresent = true;

        public bool IsPresent => isPresent;

        private bool hasRelocated;

        public Vector3 FlyingResourceSpawnPosition => transform.position + new Vector3(0, 1, 0);

        public float LastTimeResourceGiven { get; protected set; }
        public bool IsResourceGivingBlocked => isRunning;

        public Transform CarrierTransform => transform;
        public bool IsCarrierActive => isActiveAndEnabled && !IsDead;

        public BaseWorldBehavior LinkedWorldBehavior { get; set; }

        public bool AutoPickResources => true;

        private Vector3 zoneRestPosition;

        private bool isInitialised;

        private bool isOpeningAreaUnlocked;
        public bool IsOpeningAreaUnlocked => isOpeningAreaUnlocked;

        private bool isOpeningCompleted;
        private bool isHealthInitialised;

        public event SimpleCallback HelperUnlocked;
        public event SimpleCallback OpeningAreaUnlocked;

        private readonly RescueAreaGate openingGate = new RescueAreaGate();

        bool IGuardedRescueTarget.IsRescued => IsOpened;
        bool IGuardedRescueTarget.IsRescueAreaUnlocked => isOpeningAreaUnlocked;
        bool IGuardedRescueTarget.IsAwaitingRescue => isInitialised && isPresent && !hasRelocated && !IsOpened;
        event SimpleCallback IGuardedRescueTarget.RescueAreaUnlocked
        {
            add => OpeningAreaUnlocked += value;
            remove => OpeningAreaUnlocked -= value;
        }
        event SimpleCallback IGuardedRescueTarget.Rescued
        {
            add => HelperUnlocked += value;
            remove => HelperUnlocked -= value;
        }

        private void Awake()
        {
            navMeshAgent = GetComponent<NavMeshAgent>();
            navMeshAgent.avoidancePriority = Random.Range(30, 71);
            characterRigidbody = GetComponent<Rigidbody>();
            characterCollider = GetComponent<Collider>();

            if (healthBehavior == null)
                healthBehavior = GetComponent<HealthBehavior>();

            if (healthBehavior == null)
                healthBehavior = gameObject.AddComponent<HealthBehavior>();

            defaultStoppingDistance = navMeshAgent.stoppingDistance;

            navMeshAgentBehaviour = new NavMeshAgentBehaviour();
            navMeshAgentBehaviour.Initialise(this, navMeshAgent);
            navMeshAgentBehaviour.MovementStalled += OnNavigationStalled;

            stateMachine = GetComponent<HelperStateMachine>();
            stateMachine.enabled = false;
            stateMachine.Initialise(this, navMeshAgentBehaviour);

            emoteBehavior.Initialise();
        }

        public void SetupAsGuest(HelperData guestData)
        {
            helperData = guestData;
            id = guestData.GlobalId;

            customRestPoint = null;
        }

        public void OnWorldLoaded()
        {
            isPresent = ResolvePresence();

            if (!isPresent)
            {
                gameObject.SetActive(false);

                return;
            }

            isInitialised = true;
            isOpeningAreaUnlocked = false;
            isOpeningCompleted = false;

            graphicsHolder = new CharacterGraphicsHolder<HelperGraphics>();
            graphicsHolder.Initialise(this);
            graphicsHolder.LinkGraphics(defaultGraphics);

            inventory.Initialise(this);

            helperSave = SaveController.GetSaveObject<HelperSave>(LinkedWorldBehavior.WorldData.ID, GetSaveKey(id));

            isStoringResourcesActive = availableTasks.IsTypeAvailable(HelperTaskType.Storing);

            zoneRestPosition = LinkedWorldBehavior.GetHelperRestPosition();

            InitialiseHealth();
        }

        private bool ResolvePresence()
        {
            if (helperData == null)
                return true;

            return HelperRoster.IsInWorld(helperData, LinkedWorldBehavior.WorldData.ID);
        }

        public void OnNavMeshInitialised()
        {
            if (!isPresent)
                return;

            if (helperSave.IsOpened)
            {
                isOpeningAreaUnlocked = true;

                navMeshAgentBehaviour.Warp(GetRestPosition());

                CompleteOpening(false);
            }
            else
            {
                if (specialOpeningLogic && (!linkedTiles.IsNullOrEmpty() || !linkedBuildings.IsNullOrEmpty()))
                {
                    if(disableObjectIfZoneIsLocked)
                        gameObject.SetActive(false);

                    ActivateWaitingAnimation();

                    openingGate.Initialise(linkedTiles, linkedBuildings, OnOpeningAreaUnlocked);
                }
                else
                {
                    OnOpeningAreaUnlocked();
                }
            }
        }

        public void OnWorldUnloaded()
        {
            if (!isPresent)
                return;

            openingGate.Dispose();

            SaveHealth();
            CombatTargetRegistry.Unregister(this);
            ClearCombatTarget();

            StopSnapping();

            navMeshAgentBehaviour.Unload();

            emoteBehavior.Unload();

            stateMachine.StopMachine();

            if (healthBehavior != null)
            {
                healthBehavior.ConfigureRegeneration(false, regenerationDelay, regenerationPerSecond);
                healthBehavior.HealthChanged -= OnHealthChanged;
                healthBehavior.Depleted -= OnHealthDepleted;
            }

            isHealthInitialised = false;
            isInitialised = false;
        }

        private void OnEnable()
        {
            BarrierCrosserRegistry.Register(this);
        }

        private void OnDisable()
        {
            ResourceCarrierRegistry.Evict(this);

            BarrierCrosserRegistry.Unregister(this);
        }

        private void OnDestroy()
        {
            ResourceCarrierRegistry.Evict(this);

            CombatTargetRegistry.Unregister(this);
            BarrierCrosserRegistry.Unregister(this);
        }

        private void OnOpeningAreaUnlocked()
        {
            if (isOpeningAreaUnlocked)
                return;

            isOpeningAreaUnlocked = true;

            openingGate.Dispose();

            OpeningAreaUnlocked?.Invoke();

            if (!waitForExternalRelease)
                TryRelease();
        }

        public bool TryRelease()
        {
            if (isOpeningCompleted)
                return true;

            if (!isInitialised || helperSave == null || !isOpeningAreaUnlocked)
                return false;

            CompleteOpening(true);

            return true;
        }

        private void CompleteOpening(bool notify)
        {
            if (isOpeningCompleted)
                return;

            isOpeningCompleted = true;

            ResetIdleMeasurement();

            if (disableObjectIfZoneIsLocked)
            {
                gameObject.SetActive(true);

                graphicsHolder.PlaySpawnAnimation();
            }

            helperSave.IsOpened = true;

            stateMachine.enabled = true;

            if (IsRecovering)
            {
                CombatTargetRegistry.Unregister(this);
                navMeshAgentBehaviour.Warp(GetRestPosition());
                stateMachine.StartMachine(HelperStateMachine.State.RecoveringAtBase);
            }
            else
            {
                CombatTargetRegistry.Register(this);
                stateMachine.StartMachine(HelperStateMachine.State.WaitingForTask);
            }

            DisableWaitingAnimation();

            if (notify)
            {
                HelperUnlocked?.Invoke();

                GameTelemetry.HelperRescued(this);
            }
        }

        private void OnNavigationStalled()
        {
            GameTelemetry.HelperNavigationStalled(this, stateMachine != null ? stateMachine.CurrentState.ToString() : string.Empty);
        }

        private void InitialiseHealth()
        {
            if (isHealthInitialised)
                return;

            var savedHealth = helperSave.HasHealthData ? helperSave.CurrentHealth : maxHealth;
            var clampedMaxHealth = Mathf.Max(1f, maxHealth);

            IsRecovering = helperSave.HasHealthData &&
                (helperSave.IsRecovering || savedHealth <= 0f) &&
                savedHealth < clampedMaxHealth;

            healthBehavior.HealthChanged -= OnHealthChanged;
            healthBehavior.HealthChanged += OnHealthChanged;
            healthBehavior.Depleted -= OnHealthDepleted;
            healthBehavior.Depleted += OnHealthDepleted;

            healthBehavior.ShowOnChange = true;
            healthBehavior.HideOnFull = true;

            isHealthInitialised = true;

            healthBehavior.Initialise(clampedMaxHealth, savedHealth);
            healthBehavior.ConfigureRegeneration(!IsRecovering, regenerationDelay, regenerationPerSecond);

            if (!healthBehavior.IsDepleted && !healthBehavior.IsFull)
                healthBehavior.Show();
            else if (healthBehavior.IsDepleted)
                healthBehavior.ForceHide();

            SaveHealth();
        }

        private void OnHealthChanged()
        {
            SaveHealth();
        }

        private void SaveHealth()
        {
            if (!isHealthInitialised || helperSave == null || healthBehavior == null)
                return;

            helperSave.HasHealthData = true;
            helperSave.CurrentHealth = healthBehavior.CurrentHealth;
            helperSave.IsRecovering = IsRecovering;
        }

        private void OnHealthDepleted()
        {
            if (IsRecovering)
                return;

            IsRecovering = true;
            healthBehavior.ConfigureRegeneration(false, regenerationDelay, regenerationPerSecond);
            healthBehavior.ForceHide();

            CombatTargetRegistry.Unregister(this);
            ClearCombatTarget();

            stateMachine.StopMachine();
            UnlinkActiveTask();

            targetHitableBehavior = null;
            actionContext = ActionContext.None;

            Graphics.InteractionAnimations.Disable();
            DisableSittingAnimation();
            emoteBehavior.Hide();

            StopSnapping();

            navMeshAgentBehaviour.Stop();
            navMeshAgent.stoppingDistance = defaultStoppingDistance;
            navMeshAgentBehaviour.Warp(GetRestPosition());

            SaveHealth();
            stateMachine.StartMachine(HelperStateMachine.State.RecoveringAtBase);
        }

        public void ShowRecoveryHealthbar()
        {
            if (IsRecovering && healthBehavior.CurrentHealth > 0f)
                healthBehavior.Show();
        }

        public bool UpdateRecovery(float deltaTime)
        {
            if (!IsRecovering)
                return true;

            if (!healthBehavior.IsFull)
            {
                var wasDepleted = healthBehavior.IsDepleted;

                if (recoveryDuration <= 0f)
                    healthBehavior.Restore();
                else if (deltaTime > 0f)
                    healthBehavior.Add(healthBehavior.MaxHealth / recoveryDuration * deltaTime);

                if (wasDepleted && !healthBehavior.IsDepleted)
                    healthBehavior.Show();
            }

            if (!healthBehavior.IsFull)
                return false;

            IsRecovering = false;
            healthBehavior.Hide();
            healthBehavior.ConfigureRegeneration(true, regenerationDelay, regenerationPerSecond);

            SaveHealth();

            if (isOpeningCompleted)
                CombatTargetRegistry.Register(this);

            return true;
        }

        private void Update()
        {
            if (!isInitialised) return;

            navMeshAgentBehaviour.Update();
            emoteBehavior.Update();

            if (isRunning)
            {
                characterAnimator.SetFloat(MOVEMENT_MULTIPLIER_HASH, navMeshAgent.velocity.magnitude / navMeshAgent.speed);
            }
        }

        public void SnapToHittable(IHitable hitableTarget)
        {
            if (hitableTarget == null)
                return;

            var lookAt = (hitableTarget.SnappingTransform.position - transform.position).SetY(0).normalized;

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAt), Time.deltaTime * hitableTarget.SnappingSpeedMultiplier);

            if (!hitableTarget.HasSnappingDistance)
                return;

            if (!isSnappingActive)
            {
                isSnappingActive = true;

                navMeshAgentBehaviour.SetTransformDrivenExternally(true);
            }

            transform.position = Vector3.Lerp(transform.position, hitableTarget.SnappingTransform.position.SetY(transform.position.y) - lookAt * hitableTarget.SnappingDistance, Time.deltaTime * hitableTarget.SnappingSpeedMultiplier);
        }

        public void StopSnapping()
        {
            if (!isSnappingActive)
                return;

            isSnappingActive = false;

            navMeshAgentBehaviour.SetTransformDrivenExternally(false);
        }

        public void ReportTaskUnreachable()
        {
            if (activeTask != null && LinkedWorldBehavior != null && LinkedWorldBehavior.TaskHandler != null)
                LinkedWorldBehavior.TaskHandler.SuppressTask(this, activeTask);

            UnlinkActiveTask();
        }

        #region Graphics
        public void OnGraphicsUpdated(HelperGraphics characterGraphics)
        {
            characterGraphics.Inititalise(this);

            characterAnimator = characterGraphics.Animator;
        }

        public void OnGraphicsUnloaded(HelperGraphics currentGraphics)
        {

        }
        #endregion

        #region NavMesh
        public void OnNavMeshWaypointChanged(Vector3 targetPoint)
        {

        }

        public void OnNavMeshAgentStartedMovement(Vector3 targetPoint)
        {
            isRunning = true;

            StopSnapping();

            characterAnimator.SetFloat(MOVEMENT_MULTIPLIER_HASH, navMeshAgent.velocity.magnitude / navMeshAgent.speed);
        }

        public void OnNavMeshAgentStopped()
        {
            isRunning = false;

            characterAnimator.SetFloat(MOVEMENT_MULTIPLIER_HASH, 0);
        }

        public void OnNavMeshWarpStarted()
        {

        }

        public void OnNavMeshWarpFinished()
        {

        }
        #endregion

        #region Combat
        public void TakeDamage(DamageSource source, Vector3 position, bool shouldFlash = false)
        {
            if (!CanBeTargeted || source == null || source.Damage <= 0f)
                return;

            healthBehavior.Subtract(source.Damage);
        }

        public Vector3 GetAttackPosition(Vector3 attackerPosition)
        {
            if (characterCollider != null && characterCollider.enabled)
                return characterCollider.ClosestPoint(attackerPosition);

            return transform.position;
        }

        public bool SetCombatTarget(ICombatTarget target)
        {
            if (!IsCombatTargetValid(target))
            {
                ClearCombatTarget();
                return false;
            }

            combatTarget = target;
            return true;
        }

        public void ClearCombatTarget()
        {
            combatTarget = null;
            navMeshAgent.stoppingDistance = defaultStoppingDistance;

            if (actionContext != ActionContext.Combat)
                return;

            actionContext = ActionContext.None;

            if (Graphics != null)
                Graphics.InteractionAnimations.Disable();
        }

        public bool IsCombatTargetValid(ICombatTarget target)
        {
            if (target == null || ReferenceEquals(target, this) || target.Faction != CombatFaction.Hostile || !target.CanBeTargeted)
                return false;

            if (target is Object unityObject && unityObject == null)
                return false;

            return target.Transform != null && !target.IsDead;
        }

        public bool HasHostileInAggroRange()
        {
            return FindNearestHostile(transform.position, aggroRadius) != null;
        }

        public bool CanAttack(ICombatTarget target)
        {
            if (IsDead || IsRecovering || !IsCombatTargetValid(target))
                return false;

            var attackPosition = target.GetAttackPosition(transform.position);

            return IsWithinCombatRange(attackPosition) && AttackLineOfSight.IsClear(transform.position, attackPosition);
        }

        private bool IsWithinCombatRange(Vector3 attackPosition)
        {
            var offset = attackPosition - transform.position;
            offset.y = 0f;

            return offset.sqrMagnitude <= combatRange * combatRange;
        }

        #region Barrier crossing

        Vector3 IBarrierCrosser.Position => transform.position;

        public bool TryGetCrossing(IBarrier barrier, out BarrierCrossing crossing)
        {
            crossing = default;

            if (barrier == null || IsDead || !isActiveAndEnabled)
                return false;

            if (navMeshAgent == null || !navMeshAgent.isActiveAndEnabled || !navMeshAgent.hasPath)
                return false;

            var cornersAmount = navMeshAgent.path.GetCornersNonAlloc(pathCorners);

            if (cornersAmount < 2 || !barrier.Project(pathCorners[0], out _, out var previousSide))
                return false;

            var walked = 0f;

            for (var i = 1; i < cornersAmount; i++)
            {
                var from = pathCorners[i - 1];
                var to = pathCorners[i];

                if (!barrier.Project(to, out _, out var side))
                    return false;

                if (previousSide * side < 0f)
                {
                    var blend = Mathf.Abs(previousSide) / Mathf.Max(Mathf.Abs(previousSide) + Mathf.Abs(side), Mathf.Epsilon);
                    var point = Vector3.Lerp(from, to, blend);

                    if (!barrier.Project(point, out var alongPath, out _))
                        return false;

                    var distance = walked + Vector3.Distance(from, point);

                    crossing = new BarrierCrossing(alongPath, distance / Mathf.Max(navMeshAgent.speed, MIN_CROSSING_SPEED), Mathf.Sign(side));
                    return true;
                }

                walked += Vector3.Distance(from, to);
                previousSide = side;
            }

            return false;
        }

        #endregion

        public ICombatTarget FindNearestHostile(Vector3 origin, float radius)
        {
            CombatTargetRegistry.RemoveInvalidTargets();

            ICombatTarget nearestTarget = null;
            var nearestDistanceSqr = radius * radius;

            for (var i = 0; i < CombatTargetRegistry.Count; i++)
            {
                var target = CombatTargetRegistry.GetTarget(i);
                if (!IsCombatTargetValid(target))
                    continue;

                var offset = target.Transform.position - origin;
                offset.y = 0f;

                var distanceSqr = offset.sqrMagnitude;
                if (distanceSqr > nearestDistanceSqr)
                    continue;

                nearestDistanceSqr = distanceSqr;
                nearestTarget = target;
            }

            return nearestTarget;
        }

        public bool MoveToCombatTarget()
        {
            if (IsDead || IsRecovering || !IsCombatTargetValid(combatTarget))
            {
                ClearCombatTarget();
                return false;
            }

            var attackPosition = combatTarget.GetAttackPosition(transform.position);
            var lineIsClear = AttackLineOfSight.IsClear(transform.position, attackPosition);

            if (lineIsClear && IsWithinCombatRange(attackPosition))
            {
                navMeshAgentBehaviour.Stop();
                return true;
            }

            if (!navMeshAgentBehaviour.PathExists(attackPosition))
                return false;

            navMeshAgent.stoppingDistance = lineIsClear ? combatRange : 0f;

            return navMeshAgentBehaviour.SetWaypoints(attackPosition);
        }

        public bool MoveToCombatPosition(Vector3 position)
        {
            if (IsDead || IsRecovering || !IsCombatTargetValid(combatTarget))
            {
                ClearCombatTarget();
                return false;
            }

            if (!navMeshAgentBehaviour.PathExists(position))
                return false;

            navMeshAgent.stoppingDistance = 0f;

            return navMeshAgentBehaviour.SetWaypoints(position);
        }

        public bool TryAttack()
        {
            if (IsDead || IsRecovering || Time.time < nextCombatAttackTime || !IsCombatTargetValid(combatTarget))
            {
                if (!IsCombatTargetValid(combatTarget))
                    ClearCombatTarget();

                return false;
            }

            if (!CanAttack(combatTarget))
                return false;

            var attackPosition = combatTarget.GetAttackPosition(transform.position);
            var direction = attackPosition - transform.position;
            direction.y = 0f;

            navMeshAgentBehaviour.Stop();

            if (direction.sqrMagnitude > Mathf.Epsilon)
                transform.rotation = Quaternion.LookRotation(direction.normalized);

            actionContext = ActionContext.Combat;
            nextCombatAttackTime = Time.time + combatCooldown;

            Graphics.InteractionAnimations.Activate(InteractionAnimationType.Chopping);

            var interactionsLayer = characterAnimator.GetLayerIndex("Interactions");
            if (interactionsLayer >= 0)
                characterAnimator.Play("Interaction", interactionsLayer, 0f);

            return true;
        }

        public void OnAnimationHit()
        {
            if (actionContext == ActionContext.Combat)
            {
                OnCombatHit();
                return;
            }

            if (actionContext == ActionContext.Resource)
                OnResourceHit();
        }

        private void OnCombatHit()
        {
            if (!IsCombatTargetValid(combatTarget))
            {
                ClearCombatTarget();
                return;
            }

            if (!CanAttack(combatTarget))
                return;

            var target = combatTarget;
            target.TakeDamage(new DamageSource(combatDamage, this), transform.position, true);

            if (!IsCombatTargetValid(target))
                ClearCombatTarget();
        }
        #endregion

        #region Animations
        private void ActivateWaitingAnimation()
        {
            defaultGraphics.InteractionAnimations.OverrideAnimation("Opening", openingAnimation);

            characterAnimator.SetBool(WAITING_HASH, true);
        }

        private void DisableWaitingAnimation()
        {
            characterAnimator.SetBool(WAITING_HASH, false);
        }

        public void ActivateSittingAnimation()
        {
            characterAnimator.SetBool(SITTING_HASH, true);
        }

        public void MarkAsRelocated()
        {
            hasRelocated = true;
        }

        public void OnBoardRaft(Transform seatTransform)
        {
            UnlinkActiveTask();
            stateMachine.StopMachine();

            CombatTargetRegistry.Unregister(this);
            ClearCombatTarget();

            StopSnapping();

            navMeshAgentBehaviour.Stop();
            navMeshAgent.enabled = false;

            if (characterCollider != null)
                characterCollider.enabled = false;

            Graphics.InteractionAnimations.Disable();
            emoteBehavior.Hide();

            transform.SetParent(seatTransform);
            transform.ResetLocal();

            ActivateSittingAnimation();

            isInitialised = false;
        }

        public void DisableSittingAnimation()
        {
            characterAnimator.SetBool(SITTING_HASH, false);
        }
        #endregion

        #region Task
        public bool TryStartBaseDefense(DefendBaseTask task)
        {
            if (task == null || !task.Validate(this) || IsDead || IsRecovering)
                return false;

            if (activeTask == task && stateMachine.CurrentState == HelperStateMachine.State.DefendingBase)
                return true;

            if (stateMachine.IsPlaying)
                stateMachine.StopMachine();

            UnlinkActiveTask();
            SetActiveTask(task);
            stateMachine.StartMachine(HelperStateMachine.State.DefendingBase);

            return true;
        }

        public void SetActiveTask(BaseTask task)
        {
            UnlinkActiveTask();

            activeTask = task;
            activeTask.Take(this);
        }

        public void UnlinkActiveTask()
        {
            if (activeTask == null) return;

            activeTask.Reset();
            activeTask = null;
        }

        public BaseTask FindAvailableTask()
        {
            return LinkedWorldBehavior.TaskHandler.GetAvailableTask(this);
        }
        #endregion

        #region Gathering
        public void SetTargetHitableObject(AbstractHitableBehavior hitableBehavior)
        {
            targetHitableBehavior = hitableBehavior;

            if (hitableBehavior != null)
                actionContext = ActionContext.Resource;
            else if (actionContext == ActionContext.Resource)
                actionContext = ActionContext.None;
        }

        public void OnResourceHit()
        {
            if (targetHitableBehavior != null)
            {
                if (isStoringResourcesActive)
                {
                    targetHitableBehavior.GetHit(transform.position, true, this);
                }
                else
                {
                    targetHitableBehavior.GetHit(transform.position, true);
                }

                if (!targetHitableBehavior.IsActive)
                {
                    targetHitableBehavior = null;
                    actionContext = ActionContext.None;
                }
            }
        }

        public void OnResourcePickPerformed(ResourceDropBehavior dropBehavior)
        {
            if(!inventory.IsFull)
            {
                inventory.TryToAdd(dropBehavior.CurrencyType, dropBehavior.DropAmount);
            }

            dropBehavior.OnObjectPicked(this, true);
        }

        public bool HasResource(Resource resource)
        {
            return inventory.HasResource(resource.currency, resource.amount);
        }

        public bool HasResources()
        {
            return inventory.CurrentCapacity > 0;
        }

        public int GetResourceCount(CurrencyType currencyType)
        {
            return inventory.GetResourceCount(currencyType);
        }

        public void GiveResource(Resource resource)
        {
            HelperInventory.Slot resourceSlot = inventory.GetResource(resource.currency);
            if(resourceSlot != null)
            {
                resourceSlot.Substract(resource.amount);
            }

            idleDeliveredUnits += resource.amount;

            LastTimeResourceGiven = Time.time;
        }
        #endregion

        public Vector3 GetRestPosition()
        {
            if (customRestPoint != null)
                return customRestPoint.position;

            return zoneRestPosition;
        }

        public void SetCustomResetPoint(Transform customRestPoint)
        {
            this.customRestPoint = customRestPoint;
        }

        private void OnDrawGizmosSelected()
        {
            if (Application.isPlaying) return;

            if (!linkedTiles.IsNullOrEmpty())
            {
                foreach (GroundTileComplexBehavior linkedTile in linkedTiles)
                {
                    if(linkedTile != null)
                    {
                        Gizmos.DrawLine(transform.position, linkedTile.transform.position);
                    }
                }
            }

            if (!linkedBuildings.IsNullOrEmpty())
            {
                foreach (BuildingComplexBehavior linkedBuilding in linkedBuildings)
                {
                    if(linkedBuilding != null)
                    {
                        Gizmos.DrawLine(transform.position, linkedBuilding.transform.position);
                    }
                }
            }
        }

        private enum ActionContext
        {
            None = 0,
            Resource = 1,
            Combat = 2,
        }
    }
}
