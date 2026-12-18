using System.Collections;
using System.Collections.Generic;
using TravserserProject;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TraverserProject
{
    public class PlayerManager : CharacterManager
    {
        [Header("DEBUG MENU")]
        [SerializeField] bool respawnCharacter = false;
        [SerializeField] bool switchRightWeapon = false;

        [HideInInspector] public PlayerAnimatorManager playerAnimatorManager;
        [HideInInspector] public PlayerLocomotionManager playerLocomotionManager;
        [HideInInspector] public PlayerNetworkManager playerNetworkManager;
        [HideInInspector] public PlayerStatsManager playerStatsManager;
        [HideInInspector] public PlayerInventoryManager playerInventoryManager;
        [HideInInspector] public PlayerEquipmentManager playerEquipmentManager;
        [HideInInspector] public PlayerCombatManager playerCombatManager;
        [HideInInspector] public PlayerInteractionManager playerInteractionManager;
        [HideInInspector] public PlayerEffectsManager playerEffectsManager;
        [HideInInspector] public PlayerBodyManager playerBodyManager;
        [HideInInspector] public PlayerRecipeManager playerRecipeManager;

        [Header("Area")]
        public WorldLocationSceneSet areaCurrentlyIn;

        [Header("Time Played")]
        [SerializeField] float timePlayed = 0;

        protected override void Awake()
        {
            base.Awake();

            playerLocomotionManager = GetComponent<PlayerLocomotionManager>();
            playerAnimatorManager = GetComponent<PlayerAnimatorManager>();
            playerNetworkManager = GetComponent<PlayerNetworkManager>();
            playerStatsManager = GetComponent<PlayerStatsManager>();
            playerInventoryManager = GetComponent<PlayerInventoryManager>();
            playerEquipmentManager = GetComponent<PlayerEquipmentManager>();
            playerCombatManager = GetComponent<PlayerCombatManager>();
            playerInteractionManager = GetComponent<PlayerInteractionManager>();
            playerEffectsManager = GetComponent<PlayerEffectsManager>();
            playerBodyManager = GetComponent<PlayerBodyManager>();
            playerRecipeManager = GetComponent<PlayerRecipeManager>();
        }

        protected override void Update()
        {
            timePlayed += Time.deltaTime;
            base.Update();

            if (!IsOwner)
                return;


            playerLocomotionManager.HandleAllMovement();

            playerStatsManager.RegenerateStamina();

            DebugMenu();
        }
        protected override void LateUpdate()
        {

            base.LateUpdate();
            PlayerCamera.Singleton.HandleAllCameraActions();
        }

        protected override void OnEnable()
        {
            base.OnEnable();


        }

        protected override void OnDisable()
        {
            base.OnDisable();



        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnectedCallback;

            if (IsOwner)
            {
                PlayerCamera.Singleton.player = this;
                PlayerInputManager.Singleton.player = this;
                PlayerUIManager.Singleton.localPlayer = this;
                WorldSaveGameManager.Singleton.player = this;

                //updates health or stamina when the stat linked to it changes
                playerNetworkManager.vigor.OnValueChanged += playerNetworkManager.SetNewMaxHealthValue;
                playerNetworkManager.endurance.OnValueChanged += playerNetworkManager.SetNewMaxStaminaValue;
                playerNetworkManager.mind.OnValueChanged += playerNetworkManager.SetNewMaxFocusPointValue;

                //updates health/stam/fp when the max is changed ie through equipment/buffs or otherwise
                playerNetworkManager.maxHealth.OnValueChanged += playerNetworkManager.ChangeMaxHealthValue;
                playerNetworkManager.maxStamina.OnValueChanged += playerNetworkManager.ChangeMaxStaminaValue;
                playerNetworkManager.maxFocusPoints.OnValueChanged += playerNetworkManager.ChangeMaxFocusPointValue;

                //updates build up capacity when certain stats change
                playerNetworkManager.vigor.OnValueChanged += playerNetworkManager.SetNewMaxImmunityBuildUpCapacityValue;
                playerNetworkManager.endurance.OnValueChanged += playerNetworkManager.SetNewMaxRobustnessBuildUpCapacityValue;
                playerNetworkManager.mind.OnValueChanged += playerNetworkManager.SetNewMaxFocusBuildUpCapacityValue;

                //updates ui stat bars when a stat changes
                playerNetworkManager.currentHealth.OnValueChanged += PlayerUIManager.Singleton.playerUIHudManager.SetNewHealthValue;
                playerNetworkManager.currentStamina.OnValueChanged += PlayerUIManager.Singleton.playerUIHudManager.SetNewStaminaValue;
                playerNetworkManager.currentFocusPoints.OnValueChanged += PlayerUIManager.Singleton.playerUIHudManager.SetNewFocusPointValue;
                playerNetworkManager.currentStamina.OnValueChanged += playerStatsManager.ResetStaminaRegenTimer;

                //updates ui build up bars when build up changes
                playerNetworkManager.poisonBuildUp.OnValueChanged += PlayerUIManager.Singleton.playerUIHudManager.SetNewPoisonBuildUpAmount;
                playerNetworkManager.bleedBuildUp.OnValueChanged += PlayerUIManager.Singleton.playerUIHudManager.SetNewBleedBuildUpAmount;
                playerNetworkManager.frostBuildUp.OnValueChanged += PlayerUIManager.Singleton.playerUIHudManager.SetNewFrostBuildUpAmount;


                playerNetworkManager.SetNewMaxHealthValue(0, playerNetworkManager.vigor.Value);
                playerNetworkManager.SetNewMaxStaminaValue(0, playerNetworkManager.endurance.Value);
                playerNetworkManager.SetNewMaxFocusPointValue(0, playerNetworkManager.mind.Value);

                playerNetworkManager.isAiming.OnValueChanged += playerNetworkManager.OnIsAimingChanged;
            }

            if (!IsOwner)
                characterNetworkManager.currentHealth.OnValueChanged += characterUIManager.OnHPChanged;

            //body type
            playerNetworkManager.isMale.OnValueChanged += playerNetworkManager.OnIsMaleChanged;

            //stats
            playerNetworkManager.currentHealth.OnValueChanged += playerNetworkManager.CheckHealth;
            playerNetworkManager.currentFocusPoints.OnValueChanged += playerNetworkManager.OnFocusPointsChanged;
            playerNetworkManager.maxFocusPoints.OnValueChanged += playerNetworkManager.OnMaxFocusPointsChanged;

            //status effects
            playerNetworkManager.isPoisoned.OnValueChanged += playerNetworkManager.OnIsPoisonedChanged;
            playerNetworkManager.isBloodLoss.OnValueChanged += playerNetworkManager.OnIsBloodLossChanged;
            playerNetworkManager.isFrostbite.OnValueChanged += playerNetworkManager.OnIsFrostbiteChanged;
            playerNetworkManager.isFrozen.OnValueChanged += playerNetworkManager.OnIsFrozenChanged;

            //lock on
            playerNetworkManager.isLockedOn.OnValueChanged += playerNetworkManager.OnIsLockedOnChanged;
            playerNetworkManager.currentTargetNetworkObjectID.OnValueChanged += playerNetworkManager.OnLockOnTargetIDChange;

            //body
            playerNetworkManager.hairStyleID.OnValueChanged += playerNetworkManager.OnHairStyleIDChange;
            playerNetworkManager.hairColorRed.OnValueChanged += playerNetworkManager.OnHairColorRedChange;
            playerNetworkManager.hairColorGreen.OnValueChanged += playerNetworkManager.OnHairColorGreenChange;
            playerNetworkManager.hairColorBlue.OnValueChanged += playerNetworkManager.OnHairColorBlueChange;

            //equipment
            playerNetworkManager.currentRightHandWeaponID.OnValueChanged += playerNetworkManager.OnCurrentRightHandWeaponIDChange;
            playerNetworkManager.currentLeftHandWeaponID.OnValueChanged += playerNetworkManager.OnCurrentLeftHandWeaponIDChange;
            playerNetworkManager.currentWeaponBeingUsed.OnValueChanged += playerNetworkManager.OnCurrentWeaponBeingUsedIDChange;
            playerNetworkManager.currentQuickSlotItemID.OnValueChanged += playerNetworkManager.OnCurrentQuickSlotItemIDChange;
            playerNetworkManager.currentSpellID.OnValueChanged += playerNetworkManager.OnCurrentSpellIDChange;
            playerNetworkManager.isBlocking.OnValueChanged += playerNetworkManager.OnIsBlockingChanged;
            playerNetworkManager.headEquipmentID.OnValueChanged += playerNetworkManager.OnHeadEquipmentChanged;
            playerNetworkManager.bodyEquipmentID.OnValueChanged += playerNetworkManager.OnBodyEquipmentChanged;
            playerNetworkManager.handEquipmentID.OnValueChanged += playerNetworkManager.OnHandEquipmentChanged;
            playerNetworkManager.legEquipmentID.OnValueChanged += playerNetworkManager.OnLegEquipmentChanged;
            playerNetworkManager.accessoryEquipment01ID.OnValueChanged += playerNetworkManager.OnAccessory01Changed;
            playerNetworkManager.accessoryEquipment02ID.OnValueChanged += playerNetworkManager.OnAccessory02Changed;
            playerNetworkManager.accessoryEquipment03ID.OnValueChanged += playerNetworkManager.OnAccessory03Changed;
            playerNetworkManager.accessoryEquipment04ID.OnValueChanged += playerNetworkManager.OnAccessory04Changed;
            playerNetworkManager.mainProjectileID.OnValueChanged += playerNetworkManager.OnMainProjectileIDChange;
            playerNetworkManager.secondaryProjectileID.OnValueChanged += playerNetworkManager.OnSecondaryProjectileIDChange;
            playerNetworkManager.isHoldingArrow.OnValueChanged += playerNetworkManager.OnIsHoldingArrowChanged;
            playerNetworkManager.isChugging.OnValueChanged += playerNetworkManager.OnIsChuggingChanged;

            //spells
            playerNetworkManager.isChargingRightSpell.OnValueChanged += playerNetworkManager.OnIsChargingRightSpellChanged;
            playerNetworkManager.isChargingLeftSpell.OnValueChanged += playerNetworkManager.OnIsChargingLeftSpellChanged;

            //twohanding
            playerNetworkManager.isTwoHandingWeapon.OnValueChanged += playerNetworkManager.OnIsTwoHandingWeaponChanged;
            playerNetworkManager.isTwoHandingRightWeapon.OnValueChanged += playerNetworkManager.OnIsTwoHandingRightWeaponChanged;
            playerNetworkManager.isTwoHandingLeftWeapon.OnValueChanged += playerNetworkManager.OnIsTwoHandingLeftWeaponChanged;
            //flags
            playerNetworkManager.isChargingAttack.OnValueChanged += playerNetworkManager.OnIsChargingAttackChanged;
            playerNetworkManager.isSneaking.OnValueChanged += playerNetworkManager.OnIsSneakingChanged;
            playerNetworkManager.isClimbingLadder.OnValueChanged += playerNetworkManager.OnIsClimbingLadderChanged;
            playerNetworkManager.isSlidingDownLadder.OnValueChanged += playerNetworkManager.OnIsSlidingDownLadderChanged;

            if (IsOwner && !IsServer)
            {
                LoadGameDataFromCurrentCharacterData(ref WorldSaveGameManager.Singleton.currentCharacterData);
            }

        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnectedCallback;

            if (IsOwner)
            {
                playerNetworkManager.vigor.OnValueChanged -= playerNetworkManager.SetNewMaxHealthValue;
                playerNetworkManager.endurance.OnValueChanged -= playerNetworkManager.SetNewMaxStaminaValue;
                playerNetworkManager.mind.OnValueChanged -= playerNetworkManager.SetNewMaxFocusPointValue;

                playerNetworkManager.maxHealth.OnValueChanged -= playerNetworkManager.ChangeMaxHealthValue;
                playerNetworkManager.maxStamina.OnValueChanged -= playerNetworkManager.ChangeMaxStaminaValue;
                playerNetworkManager.maxFocusPoints.OnValueChanged -= playerNetworkManager.ChangeMaxFocusPointValue;

                playerNetworkManager.vigor.OnValueChanged -= playerNetworkManager.SetNewMaxImmunityBuildUpCapacityValue;
                playerNetworkManager.endurance.OnValueChanged -= playerNetworkManager.SetNewMaxRobustnessBuildUpCapacityValue;
                playerNetworkManager.mind.OnValueChanged -= playerNetworkManager.SetNewMaxFocusBuildUpCapacityValue;

                playerNetworkManager.currentHealth.OnValueChanged -= PlayerUIManager.Singleton.playerUIHudManager.SetNewHealthValue;
                playerNetworkManager.currentStamina.OnValueChanged -= PlayerUIManager.Singleton.playerUIHudManager.SetNewStaminaValue;
                playerNetworkManager.currentFocusPoints.OnValueChanged -= PlayerUIManager.Singleton.playerUIHudManager.SetNewFocusPointValue;
                playerNetworkManager.currentStamina.OnValueChanged -= playerStatsManager.ResetStaminaRegenTimer;

                playerNetworkManager.poisonBuildUp.OnValueChanged -= PlayerUIManager.Singleton.playerUIHudManager.SetNewPoisonBuildUpAmount;
                playerNetworkManager.bleedBuildUp.OnValueChanged -= PlayerUIManager.Singleton.playerUIHudManager.SetNewBleedBuildUpAmount;
                playerNetworkManager.frostBuildUp.OnValueChanged -= PlayerUIManager.Singleton.playerUIHudManager.SetNewFrostBuildUpAmount;


                playerNetworkManager.isAiming.OnValueChanged -= playerNetworkManager.OnIsAimingChanged;
            }

            if (!IsOwner)
                characterNetworkManager.currentHealth.OnValueChanged -= characterUIManager.OnHPChanged;

            //body type
            playerNetworkManager.isMale.OnValueChanged -= playerNetworkManager.OnIsMaleChanged;

            //stats
            playerNetworkManager.currentHealth.OnValueChanged -= playerNetworkManager.CheckHealth;
            playerNetworkManager.currentFocusPoints.OnValueChanged -= playerNetworkManager.OnFocusPointsChanged;
            playerNetworkManager.maxFocusPoints.OnValueChanged -= playerNetworkManager.OnMaxFocusPointsChanged;

            //status effects
            playerNetworkManager.isPoisoned.OnValueChanged -= playerNetworkManager.OnIsPoisonedChanged;
            playerNetworkManager.isBloodLoss.OnValueChanged -= playerNetworkManager.OnIsBloodLossChanged;
            playerNetworkManager.isFrostbite.OnValueChanged -= playerNetworkManager.OnIsFrostbiteChanged;
            playerNetworkManager.isFrozen.OnValueChanged -= playerNetworkManager.OnIsFrozenChanged;

            //lock on
            playerNetworkManager.isLockedOn.OnValueChanged -= playerNetworkManager.OnIsLockedOnChanged;
            playerNetworkManager.currentTargetNetworkObjectID.OnValueChanged -= playerNetworkManager.OnLockOnTargetIDChange;

            //body
            playerNetworkManager.hairStyleID.OnValueChanged -= playerNetworkManager.OnHairStyleIDChange;
            playerNetworkManager.hairColorRed.OnValueChanged -= playerNetworkManager.OnHairColorRedChange;
            playerNetworkManager.hairColorGreen.OnValueChanged -= playerNetworkManager.OnHairColorGreenChange;
            playerNetworkManager.hairColorBlue.OnValueChanged -= playerNetworkManager.OnHairColorBlueChange;

            //equipment
            playerNetworkManager.currentRightHandWeaponID.OnValueChanged -= playerNetworkManager.OnCurrentRightHandWeaponIDChange;
            playerNetworkManager.currentLeftHandWeaponID.OnValueChanged -= playerNetworkManager.OnCurrentLeftHandWeaponIDChange;
            playerNetworkManager.currentWeaponBeingUsed.OnValueChanged -= playerNetworkManager.OnCurrentWeaponBeingUsedIDChange;
            playerNetworkManager.currentQuickSlotItemID.OnValueChanged -= playerNetworkManager.OnCurrentQuickSlotItemIDChange;
            playerNetworkManager.currentSpellID.OnValueChanged -= playerNetworkManager.OnCurrentSpellIDChange;
            playerNetworkManager.isBlocking.OnValueChanged -= playerNetworkManager.OnIsBlockingChanged;
            playerNetworkManager.headEquipmentID.OnValueChanged -= playerNetworkManager.OnHeadEquipmentChanged;
            playerNetworkManager.bodyEquipmentID.OnValueChanged -= playerNetworkManager.OnBodyEquipmentChanged;
            playerNetworkManager.handEquipmentID.OnValueChanged -= playerNetworkManager.OnHandEquipmentChanged;
            playerNetworkManager.legEquipmentID.OnValueChanged -= playerNetworkManager.OnLegEquipmentChanged;
            playerNetworkManager.accessoryEquipment01ID.OnValueChanged -= playerNetworkManager.OnAccessory01Changed;
            playerNetworkManager.accessoryEquipment02ID.OnValueChanged -= playerNetworkManager.OnAccessory02Changed;
            playerNetworkManager.accessoryEquipment03ID.OnValueChanged -= playerNetworkManager.OnAccessory03Changed;
            playerNetworkManager.accessoryEquipment04ID.OnValueChanged -= playerNetworkManager.OnAccessory04Changed;
            playerNetworkManager.mainProjectileID.OnValueChanged -= playerNetworkManager.OnMainProjectileIDChange;
            playerNetworkManager.secondaryProjectileID.OnValueChanged -= playerNetworkManager.OnSecondaryProjectileIDChange;
            playerNetworkManager.isHoldingArrow.OnValueChanged -= playerNetworkManager.OnIsHoldingArrowChanged;
            playerNetworkManager.isChugging.OnValueChanged -= playerNetworkManager.OnIsChuggingChanged;

            //spells
            playerNetworkManager.isChargingRightSpell.OnValueChanged -= playerNetworkManager.OnIsChargingRightSpellChanged;
            playerNetworkManager.isChargingLeftSpell.OnValueChanged -= playerNetworkManager.OnIsChargingLeftSpellChanged;

            //twohanding
            playerNetworkManager.isTwoHandingWeapon.OnValueChanged -= playerNetworkManager.OnIsTwoHandingWeaponChanged;
            playerNetworkManager.isTwoHandingRightWeapon.OnValueChanged -= playerNetworkManager.OnIsTwoHandingRightWeaponChanged;
            playerNetworkManager.isTwoHandingLeftWeapon.OnValueChanged -= playerNetworkManager.OnIsTwoHandingLeftWeaponChanged;

            //flags
            playerNetworkManager.isChargingAttack.OnValueChanged -= playerNetworkManager.OnIsChargingAttackChanged;
            playerNetworkManager.isSneaking.OnValueChanged -= playerNetworkManager.OnIsSneakingChanged;
            playerNetworkManager.isClimbingLadder.OnValueChanged -= playerNetworkManager.OnIsClimbingLadderChanged;
            playerNetworkManager.isSlidingDownLadder.OnValueChanged -= playerNetworkManager.OnIsSlidingDownLadderChanged;

        }

        private void OnClientConnectedCallback(ulong clientID)
        {
            WorldGameSessionManager.Singleton.AddPlayerToActivePlayersList(this);
            if (!IsServer && IsOwner)
            {
                foreach (var player in WorldGameSessionManager.Singleton.players)
                {
                    if (player != this)
                    {
                        player.LoadOtherPlayerCharacterWhenJoiningServer();
                    }
                }

                StartCoroutine(EmergeAtMostRecentSiteOfGrace());
            }
        }

        private IEnumerator EmergeAtMostRecentSiteOfGrace()
        {
            PlayerManager hostPlayer = null;

            while (hostPlayer == null)
            {
                for (int i = 0; i < WorldGameSessionManager.Singleton.players.Count; i++)
                {
                    if (WorldGameSessionManager.Singleton.players[i].IsHost)
                    {
                        hostPlayer = WorldGameSessionManager.Singleton.players[i];
                    }

                }
                yield return null;
            }

            WorldObjectManager.Singleton.sitesOfGrace[hostPlayer.playerNetworkManager.lastSiteOfGraceUsed.Value].TeleportToSiteOfGrace();
        }

        public override IEnumerator ProcessDeathEvent(bool manuallySelectDeathAnimation = false)
        {
            if (IsOwner)
            {
                PlayerUIManager.Singleton.playerUIPopUpManager.SendYouDiedPopUp();
            }

            WorldGameSessionManager.Singleton.WaitThenReviveHost();

            return base.ProcessDeathEvent(manuallySelectDeathAnimation);
        }
        public override void ReviveCharacter()
        {
            base.ReviveCharacter();

            if (IsOwner)
            {
                isDead.Value = false;
                playerNetworkManager.currentHealth.Value = playerNetworkManager.maxHealth.Value;
                playerNetworkManager.currentStamina.Value = playerNetworkManager.maxStamina.Value;

                playerAnimatorManager.PlayTargetActionAnimation("Empty", false);
            }
        }

        public void SaveGameDataToCurrentCharacterData(ref CharacterSaveData currentCharacterData)
        {
            currentCharacterData.sceneIndex = SceneManager.GetActiveScene().buildIndex;
            currentCharacterData.characterName = playerNetworkManager.characterName.Value.ToString();
            currentCharacterData.isMale = playerNetworkManager.isMale.Value;
            currentCharacterData.xPosition = transform.position.x;
            currentCharacterData.yPosition = transform.position.y;
            currentCharacterData.zPosition = transform.position.z;
            currentCharacterData.secondsPlayed = timePlayed;

            //stats
            currentCharacterData.currentHealth = playerNetworkManager.currentHealth.Value;
            currentCharacterData.currentStamina = playerNetworkManager.currentStamina.Value;
            currentCharacterData.currentFocusPoints = playerNetworkManager.currentFocusPoints.Value;

            currentCharacterData.vigor = playerNetworkManager.vigor.Value;
            currentCharacterData.endurance = playerNetworkManager.endurance.Value;
            currentCharacterData.mind = playerNetworkManager.mind.Value;
            currentCharacterData.strength = playerNetworkManager.strength.Value;
            currentCharacterData.dexterity = playerNetworkManager.dexterity.Value;
            currentCharacterData.intelligence = playerNetworkManager.intelligence.Value;
            currentCharacterData.faith = playerNetworkManager.faith.Value;
            currentCharacterData.luck = playerNetworkManager.luck.Value;

            currentCharacterData.bubbles = playerStatsManager.bubbles;

            //recipes
            currentCharacterData.recipesLearnt = playerRecipeManager.recipesLearnt;

            //body
            currentCharacterData.hairStyleID = playerNetworkManager.hairStyleID.Value;
            currentCharacterData.hairColorRed = playerNetworkManager.hairColorRed.Value;
            currentCharacterData.hairColorGreen = playerNetworkManager.hairColorGreen.Value;
            currentCharacterData.hairColorBlue = playerNetworkManager.hairColorBlue.Value;

            currentCharacterData.currentHealthFlaskRemaining = playerNetworkManager.remainingHealthFlasks.Value;
            currentCharacterData.currentFocusPointsFlaskRemaining = playerNetworkManager.remainingFocusPointsFlasks.Value;

            //equipment
            currentCharacterData.headEquipment = playerNetworkManager.headEquipmentID.Value;
            currentCharacterData.bodyEquipment = playerNetworkManager.bodyEquipmentID.Value;
            currentCharacterData.handEquipment = playerNetworkManager.handEquipmentID.Value;
            currentCharacterData.legEquipment = playerNetworkManager.legEquipmentID.Value;
            currentCharacterData.accessory01 = playerNetworkManager.accessoryEquipment01ID.Value;
            currentCharacterData.accessory02 = playerNetworkManager.accessoryEquipment02ID.Value;
            currentCharacterData.accessory03 = playerNetworkManager.accessoryEquipment03ID.Value;
            currentCharacterData.accessory04 = playerNetworkManager.accessoryEquipment04ID.Value;

            currentCharacterData.rightWeaponIndex = playerInventoryManager.rightHandWeaponIndex;
            currentCharacterData.rightWeapon01 = WorldSaveGameManager.Singleton.GetSerializableWeaponFromWeaponItem(playerInventoryManager.weaponsInRightHandSlots[0]);
            currentCharacterData.rightWeapon02 = WorldSaveGameManager.Singleton.GetSerializableWeaponFromWeaponItem(playerInventoryManager.weaponsInRightHandSlots[1]);
            currentCharacterData.rightWeapon03 = WorldSaveGameManager.Singleton.GetSerializableWeaponFromWeaponItem(playerInventoryManager.weaponsInRightHandSlots[2]);

            currentCharacterData.leftWeaponIndex = playerInventoryManager.leftHandWeaponIndex;
            currentCharacterData.leftWeapon01 = WorldSaveGameManager.Singleton.GetSerializableWeaponFromWeaponItem(playerInventoryManager.weaponsInLeftHandSlots[0]);
            currentCharacterData.leftWeapon02 = WorldSaveGameManager.Singleton.GetSerializableWeaponFromWeaponItem(playerInventoryManager.weaponsInLeftHandSlots[1]);
            currentCharacterData.leftWeapon03 = WorldSaveGameManager.Singleton.GetSerializableWeaponFromWeaponItem(playerInventoryManager.weaponsInLeftHandSlots[2]);

            currentCharacterData.spellIndex = playerInventoryManager.quickSlotItemIndex;
            currentCharacterData.spell01 = WorldSaveGameManager.Singleton.GetSerializableSpellFromSpellItem(playerInventoryManager.spellItemsInQuickSlots[0]);
            currentCharacterData.spell02 = WorldSaveGameManager.Singleton.GetSerializableSpellFromSpellItem(playerInventoryManager.spellItemsInQuickSlots[1]);
            currentCharacterData.spell03 = WorldSaveGameManager.Singleton.GetSerializableSpellFromSpellItem(playerInventoryManager.spellItemsInQuickSlots[2]);


            currentCharacterData.quickSlotIndex = playerInventoryManager.quickSlotItemIndex;
            currentCharacterData.quickSlotItem01 = WorldSaveGameManager.Singleton.GetSerializableQuickSlotItemFromQuickSlotItem(playerInventoryManager.quickSlotItemsInQuickSlots[0]);
            currentCharacterData.quickSlotItem02 = WorldSaveGameManager.Singleton.GetSerializableQuickSlotItemFromQuickSlotItem(playerInventoryManager.quickSlotItemsInQuickSlots[1]);
            currentCharacterData.quickSlotItem03 = WorldSaveGameManager.Singleton.GetSerializableQuickSlotItemFromQuickSlotItem(playerInventoryManager.quickSlotItemsInQuickSlots[2]);

            currentCharacterData.mainProjectile = WorldSaveGameManager.Singleton.GetSerializableRangedProjectileFromRangedProjectileItem(playerInventoryManager.mainProjectile);
            currentCharacterData.secondaryProjectile = WorldSaveGameManager.Singleton.GetSerializableRangedProjectileFromRangedProjectileItem(playerInventoryManager.secondaryProjectile);

            if (playerInventoryManager.currentSpell != null)
                currentCharacterData.currentSpell = playerInventoryManager.currentSpell.itemID;

            currentCharacterData.weaponsInInventory = new List<SerializableWeapon>();
            currentCharacterData.projectilesInInventory = new List<SerializableRangedProjectile>();
            currentCharacterData.quickSlotItemsInInventory = new List<SerializableQuickSlotItem>();
            currentCharacterData.headEquipmentInInventory = new List<int>();
            currentCharacterData.bodyEquipmentInInventory = new List<int>();
            currentCharacterData.handEquipmentInInventory = new List<int>();
            currentCharacterData.legEquipmentInInventory = new List<int>();
            currentCharacterData.accessoryEquipmentInInventory = new List<int>();
            currentCharacterData.spellItemInInventory = new List<int>();
            currentCharacterData.ashesOfWarItemInInventory = new List<int>();
            currentCharacterData.keyItemsInInventory = new List<SerializableKeyItem>();
            currentCharacterData.upgradeMaterialInInventory = new List<SerializableUpgradeMaterial>();
            currentCharacterData.craftingMaterialInInventory = new List<SerializableCraftingMaterial>();
            currentCharacterData.weaponsInStorage = new List<SerializableWeapon>();
            currentCharacterData.projectilesInStorage = new List<SerializableRangedProjectile>();
            currentCharacterData.quickSlotItemsInStorage = new List<SerializableQuickSlotItem>();
            currentCharacterData.headEquipmentInStorage = new List<int>();
            currentCharacterData.bodyEquipmentInStorage = new List<int>();
            currentCharacterData.handEquipmentInStorage = new List<int>();
            currentCharacterData.legEquipmentInStorage = new List<int>();
            currentCharacterData.accessoryEquipmentInStorage = new List<int>();
            currentCharacterData.spellItemInStorage = new List<int>();
            currentCharacterData.ashesOfWarItemInStorage = new List<int>();
            currentCharacterData.keyItemsInStorage = new List<SerializableKeyItem>();
            currentCharacterData.upgradeMaterialInStorage = new List<SerializableUpgradeMaterial>();
            currentCharacterData.craftingMaterialInStorage = new List<SerializableCraftingMaterial>();
            currentCharacterData.recipesLearnt = new List<Recipe>();
            currentCharacterData.staticEffects = new List<int>();
            currentCharacterData.timedEffects = new List<SerializableTimedEffect>();

            for (int i = 0; i < playerInventoryManager.itemsInInventory.Count; i++)
            {
                if (playerInventoryManager.itemsInInventory[i] == null)
                    continue;

                WeaponItem weaponInInventory = playerInventoryManager.itemsInInventory[i] as WeaponItem;
                HeadEquipmentItem headEquipmentInInventory = playerInventoryManager.itemsInInventory[i] as HeadEquipmentItem;
                BodyEquipmentItem bodyEquipmentInInventory = playerInventoryManager.itemsInInventory[i] as BodyEquipmentItem;
                HandEquipmentItem handEquipmentInInventory = playerInventoryManager.itemsInInventory[i] as HandEquipmentItem;
                LegEquipmentItem legEquipmentInInventory = playerInventoryManager.itemsInInventory[i] as LegEquipmentItem;
                AccessoryEquipmentItem accessoryInInventory = playerInventoryManager.itemsInInventory[i] as AccessoryEquipmentItem;
                SpellItem spellInInventory = playerInventoryManager.itemsInInventory[i] as SpellItem;
                AshOfWar ashOfWarInInventory = playerInventoryManager.itemsInInventory[i] as AshOfWar;

                QuickSlotItem quickSlotItemInInventory = playerInventoryManager.itemsInInventory[i] as QuickSlotItem;
                RangedProjectileItem projectileInInventory = playerInventoryManager.itemsInInventory[i] as RangedProjectileItem;

                UpgradeMaterial upgradeMaterial = playerInventoryManager.itemsInInventory[i] as UpgradeMaterial;
                CraftingMaterial craftingMaterial = playerInventoryManager.itemsInInventory[i] as CraftingMaterial;
                KeyItem keyItem = playerInventoryManager.itemsInInventory[i] as KeyItem;



                if (weaponInInventory != null)
                    currentCharacterData.weaponsInInventory.Add(WorldSaveGameManager.Singleton.GetSerializableWeaponFromWeaponItem(weaponInInventory));

                if (headEquipmentInInventory != null)
                    currentCharacterData.headEquipmentInInventory.Add(headEquipmentInInventory.itemID);
                if (bodyEquipmentInInventory != null)
                    currentCharacterData.bodyEquipmentInInventory.Add(bodyEquipmentInInventory.itemID);
                if (handEquipmentInInventory != null)
                    currentCharacterData.handEquipmentInInventory.Add(handEquipmentInInventory.itemID);
                if (legEquipmentInInventory != null)
                    currentCharacterData.legEquipmentInInventory.Add(legEquipmentInInventory.itemID);
                if (accessoryInInventory != null)
                    currentCharacterData.accessoryEquipmentInInventory.Add(accessoryInInventory.itemID);
                if (spellInInventory != null)
                    currentCharacterData.spellItemInInventory.Add(spellInInventory.itemID);
                if (ashOfWarInInventory != null)
                    currentCharacterData.ashesOfWarItemInInventory.Add(ashOfWarInInventory.itemID);

                if (projectileInInventory != null)
                    currentCharacterData.projectilesInInventory.Add(WorldSaveGameManager.Singleton.GetSerializableRangedProjectileFromRangedProjectileItem(projectileInInventory));
                if (quickSlotItemInInventory != null)
                    currentCharacterData.quickSlotItemsInInventory.Add(WorldSaveGameManager.Singleton.GetSerializableQuickSlotItemFromQuickSlotItem(quickSlotItemInInventory));

                if (upgradeMaterial != null)
                    currentCharacterData.upgradeMaterialInInventory.Add(WorldSaveGameManager.Singleton.GetSerializableUpgradeMaterialFromUpgradeMaterial(upgradeMaterial));
                if (craftingMaterial != null)
                    currentCharacterData.craftingMaterialInInventory.Add(WorldSaveGameManager.Singleton.GetSerializableCraftingMaterialFromCraftingMaterial(craftingMaterial));
                if (keyItem != null)
                    currentCharacterData.keyItemsInInventory.Add(WorldSaveGameManager.Singleton.GetSerializableKeyItemFromKeyItem(keyItem));

            }

            for (int i = 0; i < playerInventoryManager.itemsInStorage.Count; i++)
            {
                if (playerInventoryManager.itemsInStorage[i] == null)
                    continue;

                WeaponItem weaponInStorage = playerInventoryManager.itemsInStorage[i] as WeaponItem;
                HeadEquipmentItem headEquipmentInStorage = playerInventoryManager.itemsInStorage[i] as HeadEquipmentItem;
                BodyEquipmentItem bodyEquipmentInStorage = playerInventoryManager.itemsInStorage[i] as BodyEquipmentItem;
                HandEquipmentItem handEquipmentInStorage = playerInventoryManager.itemsInStorage[i] as HandEquipmentItem;
                LegEquipmentItem legEquipmentInStorage = playerInventoryManager.itemsInStorage[i] as LegEquipmentItem;
                AccessoryEquipmentItem accessoryInStorage = playerInventoryManager.itemsInStorage[i] as AccessoryEquipmentItem;
                SpellItem spellInStorage = playerInventoryManager.itemsInStorage[i] as SpellItem;
                AshOfWar ashOfWarInStorage = playerInventoryManager.itemsInStorage[i] as AshOfWar;

                QuickSlotItem quickSlotItemInStorage = playerInventoryManager.itemsInStorage[i] as QuickSlotItem;
                RangedProjectileItem projectileInStorage = playerInventoryManager.itemsInStorage[i] as RangedProjectileItem;

                UpgradeMaterial upgradeMaterial = playerInventoryManager.itemsInStorage[i] as UpgradeMaterial;
                CraftingMaterial craftingMaterial = playerInventoryManager.itemsInStorage[i] as CraftingMaterial;
                KeyItem keyItem = playerInventoryManager.itemsInStorage[i] as KeyItem;



                if (weaponInStorage != null)
                    currentCharacterData.weaponsInStorage.Add(WorldSaveGameManager.Singleton.GetSerializableWeaponFromWeaponItem(weaponInStorage));

                if (headEquipmentInStorage != null)
                    currentCharacterData.headEquipmentInStorage.Add(headEquipmentInStorage.itemID);
                if (bodyEquipmentInStorage != null)
                    currentCharacterData.bodyEquipmentInStorage.Add(bodyEquipmentInStorage.itemID);
                if (handEquipmentInStorage != null)
                    currentCharacterData.handEquipmentInStorage.Add(handEquipmentInStorage.itemID);
                if (legEquipmentInStorage != null)
                    currentCharacterData.legEquipmentInStorage.Add(legEquipmentInStorage.itemID);
                if (accessoryInStorage != null)
                    currentCharacterData.accessoryEquipmentInStorage.Add(accessoryInStorage.itemID);
                if (spellInStorage != null)
                    currentCharacterData.spellItemInStorage.Add(spellInStorage.itemID);
                if (ashOfWarInStorage != null)
                    currentCharacterData.ashesOfWarItemInStorage.Add(ashOfWarInStorage.itemID);

                if (projectileInStorage != null)
                    currentCharacterData.projectilesInStorage.Add(WorldSaveGameManager.Singleton.GetSerializableRangedProjectileFromRangedProjectileItem(projectileInStorage));
                if (quickSlotItemInStorage != null)
                    currentCharacterData.quickSlotItemsInStorage.Add(WorldSaveGameManager.Singleton.GetSerializableQuickSlotItemFromQuickSlotItem(quickSlotItemInStorage));

                if (upgradeMaterial != null)
                    currentCharacterData.upgradeMaterialInStorage.Add(WorldSaveGameManager.Singleton.GetSerializableUpgradeMaterialFromUpgradeMaterial(upgradeMaterial));
                if (craftingMaterial != null)
                    currentCharacterData.craftingMaterialInStorage.Add(WorldSaveGameManager.Singleton.GetSerializableCraftingMaterialFromCraftingMaterial(craftingMaterial));
                if (keyItem != null)
                    currentCharacterData.keyItemsInStorage.Add(WorldSaveGameManager.Singleton.GetSerializableKeyItemFromKeyItem(keyItem));

            }

            //effects
            foreach (var staticEffect in playerEffectsManager.staticEffects)
            {
                currentCharacterData.staticEffects.Add(staticEffect.staticEffectID);
            }
            foreach (var timedEffect in playerEffectsManager.timedEffects)
            {
                currentCharacterData.timedEffects.Add(WorldSaveGameManager.Singleton.GetSerializableTimedEffectFromTimedEffect(timedEffect));
            }
        }
        public void LoadGameDataFromCurrentCharacterData(ref CharacterSaveData currentCharacterData)
        {
            playerNetworkManager.characterName.Value = currentCharacterData.characterName;
            playerNetworkManager.isMale.Value = currentCharacterData.isMale;
            playerBodyManager.ToggleBodyType(currentCharacterData.isMale);
            timePlayed = currentCharacterData.secondsPlayed;

            //Stats
            playerNetworkManager.vigor.Value = currentCharacterData.vigor;
            playerNetworkManager.endurance.Value = currentCharacterData.endurance;
            playerNetworkManager.mind.Value = currentCharacterData.mind;
            playerNetworkManager.strength.Value = currentCharacterData.strength;
            playerNetworkManager.dexterity.Value = currentCharacterData.dexterity;
            playerNetworkManager.intelligence.Value = currentCharacterData.intelligence;
            playerNetworkManager.faith.Value = currentCharacterData.faith;
            playerNetworkManager.luck.Value = currentCharacterData.luck;



            //moved with implement save/load
            playerNetworkManager.maxHealth.Value = playerStatsManager.CalculateHealthBasedOnVitalityLevel(playerNetworkManager.vigor.Value);
            playerNetworkManager.currentHealth.Value = currentCharacterData.currentHealth;
            playerNetworkManager.maxStamina.Value = playerStatsManager.CalculateStaminaBasedOnEnduranceLevel(playerNetworkManager.endurance.Value);
            playerNetworkManager.currentStamina.Value = currentCharacterData.currentStamina;
            playerNetworkManager.maxFocusPoints.Value = playerStatsManager.CalculateFocusPointsBasedOnMindLevel(playerNetworkManager.mind.Value);
            playerNetworkManager.currentFocusPoints.Value = currentCharacterData.currentFocusPoints;
            playerNetworkManager.immunityBuildUpCapacity.Value = playerStatsManager.CalculateBuildUpCapacityBasedOnVigorLevelAndEquipment(playerNetworkManager.vigor.Value);
            playerNetworkManager.robustnessBuildUpCapacity.Value = playerStatsManager.CalculateBuildUpCapacityBasedOnEnduranceLevelAndEquipment(playerNetworkManager.endurance.Value);
            playerNetworkManager.focusBuildUpCapacity.Value = playerStatsManager.CalculateBuildUpCapacityBasedOnMindLevelAndEquipment(playerNetworkManager.mind.Value);

            playerStatsManager.AddBubbles(currentCharacterData.bubbles);

            playerNetworkManager.remainingHealthFlasks.Value = currentCharacterData.currentHealthFlaskRemaining;
            playerNetworkManager.remainingFocusPointsFlasks.Value = currentCharacterData.currentFocusPointsFlaskRemaining;

            //recipes
            playerRecipeManager.recipesLearnt = currentCharacterData.recipesLearnt;

            //body
            playerNetworkManager.hairStyleID.Value = currentCharacterData.hairStyleID;
            playerNetworkManager.hairColorRed.Value = currentCharacterData.hairColorRed;
            playerNetworkManager.hairColorGreen.Value = currentCharacterData.hairColorGreen;
            playerNetworkManager.hairColorBlue.Value = currentCharacterData.hairColorBlue;


            //equipment
            if (WorldItemDatabase.Singleton.GetHeadEquipmentByID(currentCharacterData.headEquipment))
            {
                HeadEquipmentItem headEquipment = Instantiate(WorldItemDatabase.Singleton.GetHeadEquipmentByID(currentCharacterData.headEquipment));
                playerInventoryManager.headEquipment = headEquipment;
            }
            else
            {
                playerInventoryManager.headEquipment = null;
            }

            if (WorldItemDatabase.Singleton.GetBodyEquipmentByID(currentCharacterData.bodyEquipment))
            {
                BodyEquipmentItem bodyEquipment = Instantiate(WorldItemDatabase.Singleton.GetBodyEquipmentByID(currentCharacterData.bodyEquipment));
                playerInventoryManager.bodyEquipment = bodyEquipment;
            }
            else
            {
                playerInventoryManager.bodyEquipment = null;
            }

            if (WorldItemDatabase.Singleton.GetHandEquipmentByID(currentCharacterData.handEquipment))
            {
                HandEquipmentItem handEquipment = Instantiate(WorldItemDatabase.Singleton.GetHandEquipmentByID(currentCharacterData.handEquipment));
                playerInventoryManager.handEquipment = handEquipment;
            }
            else
            {
                playerInventoryManager.handEquipment = null;
            }

            if (WorldItemDatabase.Singleton.GetLegEquipmentByID(currentCharacterData.legEquipment))
            {
                LegEquipmentItem legEquipment = Instantiate(WorldItemDatabase.Singleton.GetLegEquipmentByID(currentCharacterData.legEquipment));
                playerInventoryManager.legEquipment = legEquipment;
            }
            else
            {
                playerInventoryManager.legEquipment = null;
            }

            if (WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessory01))
            {
                AccessoryEquipmentItem accessory = Instantiate(WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessory01));
                playerInventoryManager.accessoryEquipment[0] = accessory;
            }
            else
            {
                playerInventoryManager.accessoryEquipment[0] = null;
            }

            if (WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessory02))
            {
                AccessoryEquipmentItem accessory = Instantiate(WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessory02));
                playerInventoryManager.accessoryEquipment[1] = accessory;
            }
            else
            {
                playerInventoryManager.accessoryEquipment[1] = null;
            }

            if (WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessory03))
            {
                AccessoryEquipmentItem accessory = Instantiate(WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessory03));
                playerInventoryManager.accessoryEquipment[2] = accessory;
            }
            else
            {
                playerInventoryManager.accessoryEquipment[2] = null;
            }

            if (WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessory04))
            {
                AccessoryEquipmentItem accessory = Instantiate(WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessory04));
                playerInventoryManager.accessoryEquipment[3] = accessory;
            }
            else
            {
                playerInventoryManager.accessoryEquipment[3] = null;
            }

            //weapons
            playerInventoryManager.weaponsInRightHandSlots[0] = currentCharacterData.rightWeapon01.GetWeapon();
            playerInventoryManager.weaponsInRightHandSlots[1] = currentCharacterData.rightWeapon02.GetWeapon();
            playerInventoryManager.weaponsInRightHandSlots[2] = currentCharacterData.rightWeapon03.GetWeapon();
            playerInventoryManager.weaponsInLeftHandSlots[0] = currentCharacterData.leftWeapon01.GetWeapon();
            playerInventoryManager.weaponsInLeftHandSlots[1] = currentCharacterData.leftWeapon02.GetWeapon();
            playerInventoryManager.weaponsInLeftHandSlots[2] = currentCharacterData.leftWeapon03.GetWeapon();

            //spells
            playerInventoryManager.quickSlotSpellIndex = currentCharacterData.spellIndex;
            playerInventoryManager.spellItemsInQuickSlots[0] = currentCharacterData.spell01.GetSpell();
            playerInventoryManager.spellItemsInQuickSlots[1] = currentCharacterData.spell02.GetSpell();
            playerInventoryManager.spellItemsInQuickSlots[2] = currentCharacterData.spell03.GetSpell();
            playerEquipmentManager.LoadSpellItemEquipment(playerInventoryManager.spellItemsInQuickSlots[playerInventoryManager.quickSlotSpellIndex]); //refreshes hud


            //quickslots
            playerInventoryManager.quickSlotItemIndex = currentCharacterData.quickSlotIndex;
            playerInventoryManager.quickSlotItemsInQuickSlots[0] = currentCharacterData.quickSlotItem01.GetQuickSlotItem();
            playerInventoryManager.quickSlotItemsInQuickSlots[1] = currentCharacterData.quickSlotItem02.GetQuickSlotItem();
            playerInventoryManager.quickSlotItemsInQuickSlots[2] = currentCharacterData.quickSlotItem03.GetQuickSlotItem();
            playerEquipmentManager.LoadQuickSlotItemEquipment(playerInventoryManager.quickSlotItemsInQuickSlots[playerInventoryManager.quickSlotItemIndex]); //refreshes hud


            playerInventoryManager.rightHandWeaponIndex = currentCharacterData.rightWeaponIndex;
            if (currentCharacterData.rightWeaponIndex >= 0)
            {
                playerNetworkManager.currentRightHandWeaponID.Value = playerInventoryManager.weaponsInRightHandSlots[currentCharacterData.rightWeaponIndex].itemID;
                playerInventoryManager.currentRightHandWeapon = playerInventoryManager.weaponsInRightHandSlots[currentCharacterData.rightWeaponIndex];
            }
            else
            {
                playerNetworkManager.currentRightHandWeaponID.Value = WorldItemDatabase.Singleton.unarmedWeapon.itemID;
            }

            playerInventoryManager.leftHandWeaponIndex = currentCharacterData.leftWeaponIndex;
            if (currentCharacterData.leftWeaponIndex >= 0)
            {
                playerNetworkManager.currentLeftHandWeaponID.Value = playerInventoryManager.weaponsInLeftHandSlots[currentCharacterData.leftWeaponIndex].itemID;
                playerInventoryManager.currentLeftHandWeapon = playerInventoryManager.weaponsInLeftHandSlots[currentCharacterData.leftWeaponIndex];
            }
            else
            {
                playerNetworkManager.currentLeftHandWeaponID.Value = WorldItemDatabase.Singleton.unarmedWeapon.itemID;
            }


            if (WorldItemDatabase.Singleton.GetSpellByID(currentCharacterData.currentSpell))
            {
                SpellItem currentSpell = Instantiate(WorldItemDatabase.Singleton.GetSpellByID(currentCharacterData.currentSpell));
                playerNetworkManager.currentSpellID.Value = currentSpell.itemID;
            }
            else
            {
                playerNetworkManager.currentSpellID.Value = -1;
            }

            //Inventory
            for (int i = 0; i < currentCharacterData.weaponsInInventory.Count; i++)
            {
                WeaponItem weapon = currentCharacterData.weaponsInInventory[i].GetWeapon();
                playerInventoryManager.AddItemToInventory(weapon);
            }

            for (int i = 0; i < currentCharacterData.headEquipmentInInventory.Count; i++)
            {
                HeadEquipmentItem equipment = WorldItemDatabase.Singleton.GetHeadEquipmentByID(currentCharacterData.headEquipmentInInventory[i]);
                playerInventoryManager.AddItemToInventory(equipment);
            }

            for (int i = 0; i < currentCharacterData.bodyEquipmentInInventory.Count; i++)
            {
                BodyEquipmentItem equipment = WorldItemDatabase.Singleton.GetBodyEquipmentByID(currentCharacterData.bodyEquipmentInInventory[i]);
                playerInventoryManager.AddItemToInventory(equipment);
            }

            for (int i = 0; i < currentCharacterData.legEquipmentInInventory.Count; i++)
            {
                LegEquipmentItem equipment = WorldItemDatabase.Singleton.GetLegEquipmentByID(currentCharacterData.legEquipmentInInventory[i]);
                playerInventoryManager.AddItemToInventory(equipment);
            }

            for (int i = 0; i < currentCharacterData.handEquipmentInInventory.Count; i++)
            {
                HandEquipmentItem equipment = WorldItemDatabase.Singleton.GetHandEquipmentByID(currentCharacterData.handEquipmentInInventory[i]);
                playerInventoryManager.AddItemToInventory(equipment);
            }

            for (int i = 0; i < currentCharacterData.projectilesInInventory.Count; i++)
            {
                RangedProjectileItem projectile = currentCharacterData.projectilesInInventory[i].GetProjectile();
                playerInventoryManager.AddItemToInventory(projectile);
            }

            for (int i = 0; i < currentCharacterData.quickSlotItemsInInventory.Count; i++)
            {
                QuickSlotItem quickSlotItem = currentCharacterData.quickSlotItemsInInventory[i].GetQuickSlotItem();
                playerInventoryManager.AddItemToInventory(quickSlotItem);
            }

            for (int i = 0; i < currentCharacterData.accessoryEquipmentInInventory.Count; i++)
            {
                AccessoryEquipmentItem accessoryItem = WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessoryEquipmentInInventory[i]);
                playerInventoryManager.AddItemToInventory(accessoryItem);
            }

            for (int i = 0; i < currentCharacterData.spellItemInInventory.Count; i++)
            {
                SpellItem spellItem = WorldItemDatabase.Singleton.GetSpellByID(currentCharacterData.spellItemInInventory[i]);
                playerInventoryManager.AddItemToInventory(spellItem);
            }

            for (int i = 0; i < currentCharacterData.ashesOfWarItemInInventory.Count; i++)
            {
                AshOfWar ashesOfWarItem = WorldItemDatabase.Singleton.GetAshOfWarByID(currentCharacterData.ashesOfWarItemInInventory[i]);
                playerInventoryManager.AddItemToInventory(ashesOfWarItem);
            }

            for (int i = 0; i < currentCharacterData.upgradeMaterialInInventory.Count; i++)
            {
                UpgradeMaterial upgradeMaterial = currentCharacterData.upgradeMaterialInInventory[i].GetUpgradeMaterialItem();
                playerInventoryManager.AddItemToInventory(upgradeMaterial);
            }

            for (int i = 0; i < currentCharacterData.craftingMaterialInInventory.Count; i++)
            {
                CraftingMaterial CraftingMaterial = currentCharacterData.craftingMaterialInInventory[i].GetCraftingMaterialItem();
                playerInventoryManager.AddItemToInventory(CraftingMaterial);
            }

            for (int i = 0; i < currentCharacterData.keyItemsInInventory.Count; i++)
            {
                KeyItem KeyItem = currentCharacterData.keyItemsInInventory[i].GetKeyItem();
                playerInventoryManager.AddItemToInventory(KeyItem);
            }

            //Storage
            for (int i = 0; i < currentCharacterData.weaponsInStorage.Count; i++)
            {
                WeaponItem weapon = currentCharacterData.weaponsInStorage[i].GetWeapon();
                playerInventoryManager.AddItemToStorage(weapon);
            }

            for (int i = 0; i < currentCharacterData.headEquipmentInStorage.Count; i++)
            {
                HeadEquipmentItem equipment = WorldItemDatabase.Singleton.GetHeadEquipmentByID(currentCharacterData.headEquipmentInStorage[i]);
                playerInventoryManager.AddItemToStorage(equipment);
            }

            for (int i = 0; i < currentCharacterData.bodyEquipmentInStorage.Count; i++)
            {
                BodyEquipmentItem equipment = WorldItemDatabase.Singleton.GetBodyEquipmentByID(currentCharacterData.bodyEquipmentInStorage[i]);
                playerInventoryManager.AddItemToStorage(equipment);
            }

            for (int i = 0; i < currentCharacterData.legEquipmentInStorage.Count; i++)
            {
                LegEquipmentItem equipment = WorldItemDatabase.Singleton.GetLegEquipmentByID(currentCharacterData.legEquipmentInStorage[i]);
                playerInventoryManager.AddItemToStorage(equipment);
            }

            for (int i = 0; i < currentCharacterData.handEquipmentInStorage.Count; i++)
            {
                HandEquipmentItem equipment = WorldItemDatabase.Singleton.GetHandEquipmentByID(currentCharacterData.handEquipmentInStorage[i]);
                playerInventoryManager.AddItemToStorage(equipment);
            }

            for (int i = 0; i < currentCharacterData.projectilesInStorage.Count; i++)
            {
                RangedProjectileItem projectile = currentCharacterData.projectilesInStorage[i].GetProjectile();
                playerInventoryManager.AddItemToStorage(projectile);
            }

            for (int i = 0; i < currentCharacterData.quickSlotItemsInStorage.Count; i++)
            {
                QuickSlotItem quickSlotItem = currentCharacterData.quickSlotItemsInStorage[i].GetQuickSlotItem();
                playerInventoryManager.AddItemToStorage(quickSlotItem);
            }

            for (int i = 0; i < currentCharacterData.accessoryEquipmentInStorage.Count; i++)
            {
                AccessoryEquipmentItem accessoryItem = WorldItemDatabase.Singleton.GetAccessoryByID(currentCharacterData.accessoryEquipmentInStorage[i]);
                playerInventoryManager.AddItemToStorage(accessoryItem);
            }

            for (int i = 0; i < currentCharacterData.spellItemInStorage.Count; i++)
            {
                SpellItem spellItem = WorldItemDatabase.Singleton.GetSpellByID(currentCharacterData.spellItemInStorage[i]);
                playerInventoryManager.AddItemToStorage(spellItem);
            }

            for (int i = 0; i < currentCharacterData.ashesOfWarItemInStorage.Count; i++)
            {
                AshOfWar ashesOfWarItem = WorldItemDatabase.Singleton.GetAshOfWarByID(currentCharacterData.ashesOfWarItemInStorage[i]);
                playerInventoryManager.AddItemToStorage(ashesOfWarItem);
            }

            for (int i = 0; i < currentCharacterData.upgradeMaterialInStorage.Count; i++)
            {
                UpgradeMaterial upgradeMaterial = currentCharacterData.upgradeMaterialInStorage[i].GetUpgradeMaterialItem();
                playerInventoryManager.AddItemToStorage(upgradeMaterial);
            }

            for (int i = 0; i < currentCharacterData.craftingMaterialInStorage.Count; i++)
            {
                CraftingMaterial CraftingMaterial = currentCharacterData.craftingMaterialInStorage[i].GetCraftingMaterialItem();
                playerInventoryManager.AddItemToStorage(CraftingMaterial);
            }

            for (int i = 0; i < currentCharacterData.keyItemsInStorage.Count; i++)
            {
                KeyItem KeyItem = currentCharacterData.keyItemsInStorage[i].GetKeyItem();
                playerInventoryManager.AddItemToStorage(KeyItem);
            }

            playerEquipmentManager.EquipArmor();

            playerEquipmentManager.LoadMainProjectileEquipment(currentCharacterData.mainProjectile.GetProjectile());
            playerEquipmentManager.LoadSecondaryProjectileEquipment(currentCharacterData.secondaryProjectile.GetProjectile());


            //effects
            foreach (var staticEffect in currentCharacterData.staticEffects)
            {
                if (WorldCharacterEffectsManager.Singleton.GetStaticEffectByID(staticEffect))
                {
                    StaticCharacterEffect staticEffectCopy = Instantiate(WorldCharacterEffectsManager.Singleton.GetStaticEffectByID(staticEffect));
                    playerEffectsManager.AddStaticEffect(staticEffectCopy);
                }
            }

            foreach (var timedEffect in currentCharacterData.timedEffects)
            {
                if (WorldCharacterEffectsManager.Singleton.GetTimedEffectByID(timedEffect.effectID))
                {
                    TimedCharacterEffect timedEffectCopy = timedEffect.GetTimedEffect();
                    playerEffectsManager.AddTimedEffect(timedEffectCopy);
                }
            }
            StartCoroutine(WaitForWorldToLoadThenPositionPlayer(currentCharacterData));
        }

        private void LoadOtherPlayerCharacterWhenJoiningServer()
        {
            //sync body type
            playerNetworkManager.OnIsMaleChanged(false, playerNetworkManager.isMale.Value);
            playerNetworkManager.OnHairStyleIDChange(0, playerNetworkManager.hairStyleID.Value);
            playerNetworkManager.OnHairColorRedChange(0, playerNetworkManager.hairColorRed.Value);
            playerNetworkManager.OnHairColorGreenChange(0, playerNetworkManager.hairColorGreen.Value);
            playerNetworkManager.OnHairColorBlueChange(0, playerNetworkManager.hairColorBlue.Value);

            //sync weapons
            playerNetworkManager.OnCurrentRightHandWeaponIDChange(0, playerNetworkManager.currentRightHandWeaponID.Value);
            playerNetworkManager.OnCurrentLeftHandWeaponIDChange(0, playerNetworkManager.currentLeftHandWeaponID.Value);
            playerNetworkManager.OnCurrentSpellIDChange(0, playerNetworkManager.currentSpellID.Value);

            //Sync armors
            playerNetworkManager.OnHeadEquipmentChanged(0, playerNetworkManager.headEquipmentID.Value);
            playerNetworkManager.OnBodyEquipmentChanged(0, playerNetworkManager.bodyEquipmentID.Value);
            playerNetworkManager.OnHandEquipmentChanged(0, playerNetworkManager.handEquipmentID.Value);
            playerNetworkManager.OnLegEquipmentChanged(0, playerNetworkManager.legEquipmentID.Value);
            playerNetworkManager.OnAccessory01Changed(0, playerNetworkManager.accessoryEquipment01ID.Value);
            playerNetworkManager.OnAccessory02Changed(0, playerNetworkManager.accessoryEquipment02ID.Value);
            playerNetworkManager.OnAccessory03Changed(0, playerNetworkManager.accessoryEquipment03ID.Value);
            playerNetworkManager.OnAccessory04Changed(0, playerNetworkManager.accessoryEquipment04ID.Value);

            //sync projectiles
            playerNetworkManager.OnMainProjectileIDChange(0, playerNetworkManager.mainProjectileID.Value);
            playerNetworkManager.OnSecondaryProjectileIDChange(0, playerNetworkManager.secondaryProjectileID.Value);
            playerNetworkManager.OnIsHoldingArrowChanged(false, playerNetworkManager.isHoldingArrow.Value);

            //sync two hand status
            playerNetworkManager.OnIsTwoHandingRightWeaponChanged(false, playerNetworkManager.isTwoHandingRightWeapon.Value);
            playerNetworkManager.OnIsTwoHandingLeftWeaponChanged(false, playerNetworkManager.isTwoHandingLeftWeapon.Value);

            //sync status effects
            playerNetworkManager.OnIsPoisonedChanged(false, playerNetworkManager.isPoisoned.Value);
            playerNetworkManager.OnIsFrostbiteChanged(false, playerNetworkManager.isFrostbite.Value);

            //sync block status
            playerNetworkManager.OnIsBlockingChanged(false, playerNetworkManager.isBlocking.Value);

            playerNetworkManager.OnIsClimbingLadderChanged(false, playerNetworkManager.isClimbingLadder.Value);

            //lock on
            if (playerNetworkManager.isLockedOn.Value)
            {
                playerNetworkManager.OnLockOnTargetIDChange(0, playerNetworkManager.currentTargetNetworkObjectID.Value);
            }            

        }

        private void DebugMenu()
        {
            if (respawnCharacter)
            {
                respawnCharacter = false;
                ReviveCharacter();
            }
            if (switchRightWeapon)
            {
                switchRightWeapon = false;
                playerEquipmentManager.SwitchRightWeapon();
            }
        }

        private IEnumerator WaitForWorldToLoadThenPositionPlayer(CharacterSaveData currentCharacterData)
        {
            //ignores gravity to halt falling through world
            playerLocomotionManager.ignoreGravity = true;

            //zeroes out any built up falling force before positioning player
            playerLocomotionManager.yVelocity.y = 0;

            //move to saved position(this will activate the scene "ontriggerenter" loading the world area as your character moves through it
            Vector3 myPosition = new Vector3(currentCharacterData.xPosition, currentCharacterData.yPosition, currentCharacterData.zPosition);
            transform.position = myPosition;

            //wait for a frame after the player is moved into the trigger
            yield return new WaitForEndOfFrame();
            //wait for another frame so the scene "ontriggerenter" logic fires and we queue up scenes to load
            yield return new WaitForEndOfFrame();

            while (WorldSceneManager.Singleton.queuedScenesToLoad > 0)
            {
                yield return new WaitForEndOfFrame();
            }

            // reset ignore gravity
            playerLocomotionManager.ignoreGravity = false;
        }
    }
}