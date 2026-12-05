using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace TraverserProject
{

    public class EventTriggerLoadScene : MonoBehaviour
    {
        [Header("Area")]
        [SerializeField] WorldLocationSceneSet area;

        private void OnTriggerEnter(Collider other)
        {
            if (!NetworkManager.Singleton.IsServer)
                return;

            PlayerManager player = other.GetComponent<PlayerManager>();

            if (player == null)
                return;

            AddPlayerToArea(player);
        }

        private void AddPlayerToArea(PlayerManager player)
        {
            WorldLocationManager.Singleton.LoadAreaBasedOnAreaCurrentlyIn(area, player);
            CheckForFollowerBoundaries(player);
        }

        private void CheckForFollowerBoundaries(PlayerManager player)
        {
            if (player == null)
                return;

            for (int i = 0; i < player.playerCombatManager.followers.Count; i++)
            {
                if(player.playerCombatManager.followers[i] == null)
                    continue;

                if (!player.playerCombatManager.followers[i].aiCharacterCombatManager.allowedAreas.Contains(area))
                {
                    PlayerUIManager.Singleton.playerUIPopUpManager.SendTemporaryPopUp("Friendly Phantom " + player.playerCombatManager.followers[i].characterName + " Returned Home");
                    player.playerCombatManager.followers[i].aiCharacterCombatManager.SendFollowerHome();

                }
            }
        }

    }
}