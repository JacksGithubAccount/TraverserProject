using System.Globalization;
using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;
using System.Data;

namespace TraverserProject
{

    public class AICharacterManager : CharacterManager
    {
        [Header("Character Name")]
        public string characterName = "";
        public int spawnerID;
        [HideInInspector] public AICharacterSoundFXManager aiCharacterSoundFXManager;
        [HideInInspector] public AICharacterNetworkManager aiCharacterNetworkManager;
        [HideInInspector] public AICharacterCombatManager aiCharacterCombatManager;
        [HideInInspector] public AICharacterLocomotionManager aiCharacterLocomotionManager;
        [HideInInspector] public AICharacterInventoryManager aiCharacterInventoryManager;

        [Header("Current State")]
        public AIState currentState;
        [HideInInspector] public bool hasManuallySwitchedState = false;

        [Header("Navmesh Agent")]
        public NavMeshAgent navMeshAgent;

        [Header("States")]
        public IdleState idle;
        public PursueTargetState pursueTarget;
        public CombatStanceState combatStance;
        public AttackState attack;
        public InvestigateSoundState investigateSound;

        [Header("Activation Beacon")]
        protected AIActivationBeacon beacon;

        [Header("Interactions")]
        public bool isShop = false;
        public bool isBlacksmith = false;

        protected override void Awake()
        {
            base.Awake();

            aiCharacterSoundFXManager = GetComponent<AICharacterSoundFXManager>();
            aiCharacterNetworkManager = GetComponent<AICharacterNetworkManager>();
            aiCharacterCombatManager = GetComponent<AICharacterCombatManager>();
            aiCharacterLocomotionManager = GetComponent<AICharacterLocomotionManager>();
            aiCharacterInventoryManager = GetComponent<AICharacterInventoryManager>();

            navMeshAgent = GetComponentInChildren<NavMeshAgent>();


        }

        protected override void Start()
        {
            base.Start();

            // if animator or gameobject gets disabled, keeps current animation when re-enabled
            animator.keepAnimatorStateOnDisable = true;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            //use copy of scriptable objects so the original is not modified
            if (IsOwner)
            {
                idle = GetInstantiatedState(idle) as IdleState;
                pursueTarget = GetInstantiatedState(pursueTarget) as PursueTargetState;
                combatStance = GetInstantiatedState(combatStance) as CombatStanceState;
                attack = GetInstantiatedState(attack) as AttackState;
                investigateSound = GetInstantiatedState(investigateSound) as InvestigateSoundState;

                SetStates(idle, pursueTarget, combatStance, attack, investigateSound);
                aiCharacterCombatManager.CalculateEngagementDistances(combatStance);
            }
            aiCharacterNetworkManager.currentHealth.OnValueChanged += aiCharacterNetworkManager.CheckHealth;
            aiCharacterNetworkManager.isBlocking.OnValueChanged += aiCharacterNetworkManager.OnIsBlockingChanged;
            aiCharacterNetworkManager.isPoisoned.OnValueChanged += aiCharacterNetworkManager.OnIsPoisonedChanged;
            aiCharacterNetworkManager.isBloodLoss.OnValueChanged += aiCharacterNetworkManager.OnIsBloodLossChanged;
            aiCharacterNetworkManager.isFrostbite.OnValueChanged += aiCharacterNetworkManager.OnIsFrostbiteChanged;
            aiCharacterNetworkManager.isFrozen.OnValueChanged += aiCharacterNetworkManager.OnIsFrozenChanged;
            aiCharacterNetworkManager.isHoldingArrow.OnValueChanged += aiCharacterNetworkManager.OnIsHoldingArrowChanged;

            if (!aiCharacterNetworkManager.isAwake.Value)
                animator.Play(aiCharacterNetworkManager.sleepingAnimation.Value.ToString());

            if (isDead.Value)
                animator.Play("Dead_01");

            CreateActivationBeacon();

            if (!IsOwner)
            {
                aiCharacterNetworkManager.OnIsPoisonedChanged(false, aiCharacterNetworkManager.isPoisoned.Value);
            }

            //when intially spawning the character, ground and deactivate it unti lthe player passed through its beacon
            if (IsOwner)
            {
                aiCharacterLocomotionManager.isGrounded = true;
                DeactivateCharacter(PlayerUIManager.Singleton.localPlayer);
            }
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            aiCharacterNetworkManager.currentHealth.OnValueChanged -= aiCharacterNetworkManager.CheckHealth;
            aiCharacterNetworkManager.isBlocking.OnValueChanged -= aiCharacterNetworkManager.OnIsBlockingChanged;
            aiCharacterNetworkManager.isPoisoned.OnValueChanged -= aiCharacterNetworkManager.OnIsPoisonedChanged;
            aiCharacterNetworkManager.isBloodLoss.OnValueChanged -= aiCharacterNetworkManager.OnIsBloodLossChanged;
            aiCharacterNetworkManager.isFrostbite.OnValueChanged -= aiCharacterNetworkManager.OnIsFrostbiteChanged;
            aiCharacterNetworkManager.isFrozen.OnValueChanged -= aiCharacterNetworkManager.OnIsFrozenChanged;
            aiCharacterNetworkManager.isHoldingArrow.OnValueChanged -= aiCharacterNetworkManager.OnIsHoldingArrowChanged;

        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (characterUIManager.hasFloatingHPBar)
                characterNetworkManager.currentHealth.OnValueChanged += characterUIManager.OnHPChanged;

        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (characterUIManager.hasFloatingHPBar)
                characterNetworkManager.currentHealth.OnValueChanged -= characterUIManager.OnHPChanged;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();

            if (beacon != null)
                Destroy(beacon);
        }


        protected override void Update()
        {
            base.Update();

            aiCharacterCombatManager.HandleActionRecovery(this);

            if (navMeshAgent == null)
                return;

            if (IsOwner)
                ProcessStateMachine();

            if (!navMeshAgent.enabled)
                return;

            Vector3 positionDifference = navMeshAgent.transform.position = transform.position;

            if (positionDifference.magnitude > 0.2f)
                navMeshAgent.transform.localPosition = Vector3.zero;
        }

        public AIState GetInstantiatedState(AIState state)
        {
            AIState instantiatedState = null;

            if (state != null)
                instantiatedState = Instantiate(state);

            return instantiatedState;
        }

        public void SetStates(IdleState idleState, PursueTargetState pursueTargetState, CombatStanceState combatStanceState, AttackState attackState, InvestigateSoundState investigateSoundState)
        {
            if (idleState != null)
                idle = idleState;
            if (pursueTargetState != null)
                pursueTarget = pursueTargetState;
            if (combatStanceState != null)
                combatStance = combatStanceState;
            if (attackState != null)
                attack = attackState;
            if (investigateSoundState != null)
                investigateSound = investigateSoundState;
            if (idleState != null)
                currentState = idle;
        }

        private void ProcessStateMachine()
        {
            AIState nextState = currentState?.Tick(this);

            if (nextState != null && !hasManuallySwitchedState)
            {
                currentState = nextState;
            }

            hasManuallySwitchedState = false;

            navMeshAgent.transform.localPosition = Vector3.zero;
            navMeshAgent.transform.localRotation = Quaternion.identity;

            if (aiCharacterCombatManager.currentTarget != null)
            {
                aiCharacterCombatManager.targetsDirection = aiCharacterCombatManager.currentTarget.transform.position - transform.position;
                aiCharacterCombatManager.viewableAngle = WorldUtilityManager.Singleton.GetAngleOfTarget(transform, aiCharacterCombatManager.targetsDirection);
                aiCharacterCombatManager.distanceFromTarget = Vector3.Distance(transform.position, aiCharacterCombatManager.currentTarget.transform.position);
            }

            if (navMeshAgent.enabled)
            {
                Vector3 agentDestination = navMeshAgent.destination;
                float remainingDistance = Vector3.Distance(agentDestination, transform.position);

                if (remainingDistance > navMeshAgent.stoppingDistance)
                {
                    aiCharacterNetworkManager.isMoving.Value = true;
                }
                else
                {
                    aiCharacterNetworkManager.isMoving.Value = false;
                }
            }
            else
            {
                aiCharacterNetworkManager.isMoving.Value = false;
            }
        }

        public virtual void ActivateCharacter(PlayerManager player)
        {
            aiCharacterCombatManager.AddPlayerToPlayersWithinRange(player);

            if (player.IsLocalPlayer)
            {
                //optionally enable renderers or disable for other players not near ai
            }

            if (!NetworkManager.Singleton.IsHost)
                return;

            if (aiCharacterCombatManager.playersWithinActivationRange.Count > 0)
            {
                aiCharacterNetworkManager.isActive.Value = true;
            }
            else
            {
                aiCharacterNetworkManager.isActive.Value = false;
            }
        }

        public virtual void DeactivateCharacter(PlayerManager player)
        {
            aiCharacterCombatManager.RemovePlayerFromPlayersWithinRange(player);

            if (player.IsLocalPlayer)
            {
                //optionally disable renderers or disable for other players not near ai
            }

            if (beacon != null)
            {
                beacon.gameObject.transform.position = transform.position;
                beacon.gameObject.SetActive(true);
            }

            if (!NetworkManager.Singleton.IsHost)
                return;

            if (aiCharacterCombatManager.playersWithinActivationRange.Count > 0)
            {
                aiCharacterNetworkManager.isActive.Value = true;
            }
            else
            {
                aiCharacterCombatManager.SetTarget(null);
                aiCharacterNetworkManager.isActive.Value = false;
            }
        }

        public void CreateActivationBeacon()
        {
            if (beacon == null)
            {
                GameObject beaconGameObject = Instantiate(WorldAIManager.Singleton.beaconGameObject);
                beaconGameObject.transform.position = transform.position;

                beacon = beaconGameObject.GetComponent<AIActivationBeacon>();
                beacon.SetOwnerOfBeacon(this);
            }
            else
            {
                beacon.transform.position = transform.position;
                beacon.gameObject.SetActive(true);
            }
        }

    }
}