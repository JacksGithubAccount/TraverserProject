using UnityEngine;

namespace TraverserProject
{

    public class AIBossCharacterNetworkManager : AICharacterNetworkManager
    {
        AIBossCharacterManager aiBossCharacter;

        protected override void Awake()
        {
            base.Awake();

            aiBossCharacter = GetComponent<AIBossCharacterManager>();
        }

        public override void OnIsDeadChanged(bool oldStatus, bool newStatus)
        {
            base.OnIsDeadChanged(oldStatus, newStatus);

            if (aiBossCharacter.isDead.Value)
            {
                for (int i = 0; i < WorldGameSessionManager.Singleton.players.Count; i++)
                {
                    if (WorldGameSessionManager.Singleton.players[i] == null)
                        continue;

                    WorldGameSessionManager.Singleton.players[i].playerCombatManager.SendAllFriendlyPhantomsHome();
                }
            }
        }


        public override void CheckHealth(int oldValue, int newValue)
        {
            base.CheckHealth(oldValue, newValue);

            if (aiBossCharacter.IsOwner)
            {

                if (currentHealth.Value <= 0)
                    return;

                float healthNeededForShift = maxHealth.Value * (aiBossCharacter.minimumHealthPercentageToShift / 100);
                if (currentHealth.Value <= healthNeededForShift)
                {
                    aiBossCharacter.PhaseShift();
                }
            }
        }

    }
}