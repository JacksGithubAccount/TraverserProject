using UnityEngine;
using System.Collections;

namespace TraverserProject
{

    public class AIActivationBeacon : MonoBehaviour
    {
        [SerializeField] AICharacterManager beaconOwner;
        private Coroutine reactionCoroutine;

        public void SetOwnerOfBeacon(AICharacterManager aiCharacter)
        {
            beaconOwner = aiCharacter;
        }

        public void ReactivateAICharacter(PlayerManager player)
        {
            if (beaconOwner == null)
                return;

            beaconOwner.ActivateCharacter(player);
        }

        private void OnTriggerEnter(Collider other)
        {
            BeaconDetector detector = other.GetComponent<BeaconDetector>();

            if (detector == null)
                return;

            if (beaconOwner.IsOwner)
            {
                if (reactionCoroutine != null)
                    StopCoroutine(reactionCoroutine);

                reactionCoroutine = StartCoroutine(WaitForGround(detector.player));
            }
            else
            {
                ReactivateAICharacter(detector.player);
            }
        }

        private IEnumerator WaitForGround(PlayerManager player)
        {
            bool currentlyGroundable = false;

            //if the ai was grounded when it was last active, do not proceed with reactivation until it is grounded again
            while (!beaconOwner.aiCharacterLocomotionManager.ignoreGravity && beaconOwner.aiCharacterLocomotionManager.isGrounded && !currentlyGroundable)
            {
                currentlyGroundable = Physics.CheckSphere(transform.position, 1, WorldUtilityManager.Singleton.GetEnviroLayers(), QueryTriggerInteraction.Ignore);
                yield return new WaitForEndOfFrame();

            }

            ReactivateAICharacter(player);
        }


    }
}