using System.Collections;
using System.Collections.Generic;
using TravserserProject;
using UnityEngine;
using UnityEngine.UIElements;

namespace TraverserProject
{
    public class PlayerCamera : MonoBehaviour
    {
        public static PlayerCamera Singleton;
        public Camera cameraObject;
        public PlayerManager player;
        public Transform cameraPivotTransform;
        public float cameraPivotYPositionOffset = 1.5f;

        [Header("Camera Settings")]
        [SerializeField] private float cameraSmoothSpeed = 0.1f; // biggest the numer, longer it takes for camera to move to its position during movement
        [SerializeField] float leftAndRightRotationSpeed = 220;
        [SerializeField] float upAndDownRotationSpeed = 220;
        [SerializeField] float minimumPivot = -30; //lowest point to look down
        [SerializeField] float maximumPivot = 60; //highest point to look up
        [SerializeField] float cameraCollisionRadius = 0.2f;
        [SerializeField] LayerMask collideWithLayers;


        [Header("Camera Values")]
        private Vector3 cameraVelocity;
        private Vector3 cameraObjectPosition;
        public float leftAndRightLookAngle;
        public float upAndDownLookAngle;
        private float cameraZPosition;
        private float targetCameraZPosition;

        [Header("Lock On")]
        [SerializeField] float lockOnRadius = 20;
        [SerializeField] float lockOnMainRotationSpeed = 0.2f;
        [SerializeField] float lockOnTargetPivotRotationSpeed = 0.2f;
        [SerializeField] float lockOnViewTiltAmount = 1; //tilting the camera towards lock on targets above or below
        [SerializeField] float lockOnPositionSmoothTime = 0.08f; //blending lock on position so camera does not snap
        [HideInInspector] public Vector3 smoothedLockOnPosition;
        [HideInInspector] public Vector3 lockOnPositionVelocity;


        [Header("Ranged Aim")]
        public Vector3 aimDirection;

        private void Awake()
        {
            if (Singleton == null)
            {
                Singleton = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }
        private void Start()
        {
            DontDestroyOnLoad(gameObject);
            cameraZPosition = cameraObject.transform.localPosition.z;
        }

        private void Update()
        {
            if (player == null)
                return;

            if (player.playerNetworkManager.isLockedOn.Value)
            {




            }
        }

        public void HandleAllCameraActions()
        {
            if (player != null)
            {
                HandleFollowTarget();
                HandleRotations();
                HandleCollisions();

                player.playerNetworkManager.cameraLookAngle.Value = cameraPivotTransform.localEulerAngles.x;

                if (player.playerNetworkManager.isAiming.Value)
                    player.playerNetworkManager.cameraLookAngle.Value = cameraObject.transform.parent.localEulerAngles.x;
            }
        }
        private void HandleFollowTarget()
        {
            if (player.playerNetworkManager.isAiming.Value)
            {
                Vector3 targetCameraPosition = Vector3.SmoothDamp(transform.position, player.playerCombatManager.lockOnTransform.position, ref cameraVelocity, cameraSmoothSpeed + Time.deltaTime);
                transform.position = targetCameraPosition;
            }
            else
            {
                Vector3 targetCameraPosition = Vector3.SmoothDamp(transform.position, player.transform.position, ref cameraVelocity, cameraSmoothSpeed + Time.deltaTime);
                transform.position = targetCameraPosition;
            }
        }

        private void HandleRotations()
        {
            if (player.playerNetworkManager.isAiming.Value && !player.playerNetworkManager.isHoldingArrow.Value)
            {
                HandleAimRotations();
            }
            else if (player.playerNetworkManager.isAiming.Value && player.playerNetworkManager.isHoldingArrow.Value)
            {
                HandleAimAndHoldingArrowRotations();
            }
            else
            {
                HandleStandardRotations();
            }
        }

        private void HandleAimRotations()
        {
            if (!player.playerLocomotionManager.isGrounded)
                player.playerNetworkManager.isAiming.Value = false;

            if (player.isPerformingAction)
                return;

            aimDirection = cameraObject.transform.forward.normalized;

            Vector3 cameraRotationY = Vector3.zero;
            Vector3 cameraRotationX = Vector3.zero;

            leftAndRightLookAngle += (PlayerInputManager.Singleton.cameraHorizontalInput * leftAndRightRotationSpeed) * Time.deltaTime;
            upAndDownLookAngle -= (PlayerInputManager.Singleton.cameraVerticalInput * upAndDownRotationSpeed) * Time.deltaTime;
            upAndDownLookAngle = Mathf.Clamp(upAndDownLookAngle, minimumPivot, maximumPivot);

            cameraRotationY.y = leftAndRightLookAngle;
            cameraRotationX.x = upAndDownLookAngle;

            cameraObject.transform.localEulerAngles = new Vector3(upAndDownLookAngle, leftAndRightLookAngle, 0);
        }

        private void HandleAimAndHoldingArrowRotations()
        {
            if (!player.playerLocomotionManager.isGrounded)
                player.playerNetworkManager.isAiming.Value = false;

            player.playerLocomotionManager.DisableCanRotate();

            aimDirection = cameraObject.transform.forward.normalized;

            Vector3 forwardXVector = cameraObject.transform.forward;
            forwardXVector.y = 0;
            PlayerUIManager.Singleton.localPlayer.transform.forward = forwardXVector;

            //rotates upperbody, but twists in strange ways
            //UpperBodyTransform upperbodyTransform = player.GetComponentInChildren<UpperBodyTransform>();
            //upperbodyTransform.transform.right = cameraObject.transform.forward;
            //upperbodyTransform.transform.rotation = cameraObject.transform.rotation;


            Vector3 cameraRotationY = Vector3.zero;
            Vector3 cameraRotationX = Vector3.zero;

            leftAndRightLookAngle += (PlayerInputManager.Singleton.cameraHorizontalInput * leftAndRightRotationSpeed) * Time.deltaTime;
            upAndDownLookAngle -= (PlayerInputManager.Singleton.cameraVerticalInput * upAndDownRotationSpeed) * Time.deltaTime;
            upAndDownLookAngle = Mathf.Clamp(upAndDownLookAngle, minimumPivot, maximumPivot);

            cameraRotationY.y = leftAndRightLookAngle;
            cameraRotationX.x = upAndDownLookAngle;

            cameraObject.transform.localEulerAngles = new Vector3(upAndDownLookAngle, leftAndRightLookAngle, 0);

        }

        private void HandleStandardRotations()
        {

            if (player.playerNetworkManager.isLockedOn.Value)
            {
                if (player.playerCombatManager.currentTarget == null && player.playerNetworkManager.isLockedOn.Value)
                    player.playerCombatManager.SetTarget(null);

                //tracks position of lock on target
                Vector3 targetPosition = player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position;
                smoothedLockOnPosition = Vector3.SmoothDamp(smoothedLockOnPosition, targetPosition, ref lockOnPositionVelocity, lockOnPositionSmoothTime);

                //main gameobject rotation
                Vector3 mainRotationDirection = smoothedLockOnPosition - transform.position;
                mainRotationDirection.y = 0;
                mainRotationDirection.Normalize();
                Quaternion mainTargetRotation = Quaternion.LookRotation(mainRotationDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, mainTargetRotation, lockOnMainRotationSpeed);

                //pivot gameobject rotation
                Vector3 pivotStartPosition = cameraPivotTransform.position;
                pivotStartPosition.y += lockOnViewTiltAmount;
                Vector3 pivotRotationDirection = smoothedLockOnPosition - pivotStartPosition;
                pivotRotationDirection.Normalize();
                Quaternion pivotTargetRotation = Quaternion.LookRotation(pivotRotationDirection);
                cameraPivotTransform.rotation = Quaternion.Slerp(cameraPivotTransform.rotation, pivotTargetRotation, lockOnTargetPivotRotationSpeed);

                //saves rotation to look angles so unlock doesnt snap too far away
                leftAndRightLookAngle = transform.eulerAngles.y;
                upAndDownLookAngle = cameraPivotTransform.eulerAngles.x;
            }
            else
            {
                leftAndRightLookAngle += (PlayerInputManager.Singleton.cameraHorizontalInput * leftAndRightRotationSpeed) * Time.deltaTime;
                upAndDownLookAngle -= (PlayerInputManager.Singleton.cameraVerticalInput * upAndDownRotationSpeed) * Time.deltaTime;
                upAndDownLookAngle = Mathf.Clamp(upAndDownLookAngle, minimumPivot, maximumPivot);

                Vector3 cameraRotation = Vector3.zero;
                Quaternion targetRotation;

                cameraRotation.y = leftAndRightLookAngle;
                targetRotation = Quaternion.Euler(cameraRotation);
                transform.rotation = targetRotation;


                cameraRotation = Vector3.zero;
                cameraRotation.x = upAndDownLookAngle;
                targetRotation = Quaternion.Euler(cameraRotation);
                cameraPivotTransform.localRotation = targetRotation;
            }
        }

        private void HandleCollisions()
        {
            targetCameraZPosition = cameraZPosition;
            RaycastHit hit;
            Vector3 direction = cameraObject.transform.position - cameraPivotTransform.position;
            direction.Normalize();

            if (Physics.SphereCast(cameraPivotTransform.position, cameraCollisionRadius, direction, out hit, Mathf.Abs(targetCameraZPosition), collideWithLayers))
            {
                float distanceFromHitObject = Vector3.Distance(cameraPivotTransform.position, hit.point);
                targetCameraZPosition = -(distanceFromHitObject - cameraCollisionRadius);
                if (Mathf.Abs(targetCameraZPosition) < cameraCollisionRadius)
                {
                    targetCameraZPosition = -cameraCollisionRadius;
                }

                if (player.playerNetworkManager.isAiming.Value)
                {
                    cameraObjectPosition.z = 0;
                    cameraObject.transform.localPosition = cameraObjectPosition;
                    return;
                }

                cameraObjectPosition.z = Mathf.Lerp(cameraObject.transform.localPosition.z, targetCameraZPosition, 0.2f);
                cameraObject.transform.localPosition = cameraObjectPosition;

            }
        }

        public bool TargetIsObstructed(CharacterManager target)
        {
            if (target == null)
                return false;

            RaycastHit hit;

            if (Physics.Linecast(player.playerCombatManager.lockOnTransform.position, target.characterCombatManager.lockOnTransform.position, out hit, WorldUtilityManager.Singleton.GetEnviroLayers()))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        public List<CharacterManager> HandleLocatingLockOnTargets()
        {
            List<CharacterManager> availableTargets = new List<CharacterManager>();

            Collider[] colliders = Physics.OverlapSphere(player.transform.position, lockOnRadius, WorldUtilityManager.Singleton.GetCharacterLayers());

            for (int i = 0; i < colliders.Length; i++)
            {
                CharacterManager lockOnTarget = colliders[i].GetComponent<CharacterManager>();

                if (lockOnTarget != null)
                    continue;

                if (lockOnTarget.isDead.Value)
                    continue;

                //if target is us, check next potential target
                if (lockOnTarget.transform.root == player.transform.root)
                    continue;

                if (!player.playerCombatManager.CanITargetThisTarget(lockOnTarget))
                    continue;

                //is target on your screen
                Vector3 viewPortPoint = cameraObject.WorldToViewportPoint(lockOnTarget.transform.position);
                bool targetIsVisibleToCamera = viewPortPoint.x >= 0 && viewPortPoint.x <= 1 && viewPortPoint.y >= 0 && viewPortPoint.y <= 1 && viewPortPoint.z > 0;

                if (!targetIsVisibleToCamera)
                    continue;

                if (TargetIsObstructed(lockOnTarget))
                    continue;

                availableTargets.Add(lockOnTarget);

            }
            return availableTargets;
        }        
		
		public CharacterManager HandleLocatingClosestLockOnTarget()
        {
            List<CharacterManager> availableTargets = HandleLocatingLockOnTargets();
            CharacterManager closestTarget = null;

            float shortestDistance = Mathf.Infinity;

            for (int i = 0; i < availableTargets.Count; i++)
            {
                if (availableTargets[i] == null)
                    continue;

                float distanceFromTarget = Vector3.Distance(player.transform.position, availableTargets[i].transform.position);

                if (distanceFromTarget < shortestDistance)
                {
                    shortestDistance = distanceFromTarget;
                    closestTarget = availableTargets[i];
                }
            }
            return closestTarget;
        }

        public CharacterManager HandleLocatingClosestLeftLockOnTarget()
        {
            List<CharacterManager> availableTargets = HandleLocatingLockOnTargets();
            CharacterManager closestTarget = null;

            float shortestDistance = Mathf.Infinity;

            for (int i = 0; i < availableTargets.Count; i++)
            {
                if (availableTargets[i] == null)
                    continue;

                Vector3 offset = player.playerCombatManager.currentTarget.transform.position - availableTargets[i].transform.position;
                float distanceFromTarget = Vector3.Dot(offset, cameraObject.transform.right);

                if (distanceFromTarget > 0 && distanceFromTarget < shortestDistance)
                {
                    shortestDistance = distanceFromTarget;
                    closestTarget = availableTargets[i];
                }
            }
            return closestTarget;
        }

        public CharacterManager HandleLocatingClosestRightLockOnTarget()
        {
            List<CharacterManager> availableTargets = HandleLocatingLockOnTargets();
            CharacterManager closestTarget = null;

            float shortestDistance = Mathf.Infinity;

            for (int i = 0; i < availableTargets.Count; i++)
            {
                if (availableTargets[i] == null)
                    continue;

                Vector3 offset = player.playerCombatManager.currentTarget.transform.position - availableTargets[i].transform.position;
                float distanceFromTarget = Vector3.Dot(offset, -cameraObject.transform.right);

                if (distanceFromTarget > 0 && distanceFromTarget < shortestDistance)
                {
                    shortestDistance = distanceFromTarget;
                    closestTarget = availableTargets[i];
                }
            }
            return closestTarget;
        }

        public void ResetCameraZPosition()
        {
            Vector3 position = cameraObject.transform.localPosition;
            position.z = cameraZPosition;
            cameraObject.transform.localPosition = position;
        }


        public IEnumerator WaitThenFindNewTarget()
        {
            while (player.isPerformingAction || player.playerNetworkManager.isAttacking.Value)
            {
                yield return null;
            }

            CharacterManager target = HandleLocatingClosestLockOnTarget();
            player.playerCombatManager.SetTarget(target);


            yield return null;
        }

    }
}