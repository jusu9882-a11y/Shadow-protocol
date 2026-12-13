using UnityEngine;

namespace ShadowProtocol.Missions
{
    [RequireComponent(typeof(Collider))]
    public sealed class ExtractionZone : MonoBehaviour
    {
        [SerializeField] private MissionObjective mission;
        [SerializeField] private string playerTag = "Player";
        private bool activated;

        private void Reset()
        {
            Collider zone = GetComponent<Collider>();
            zone.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (activated || !other.CompareTag(playerTag) || mission == null) return;
            mission.NotifyExtractionReached();
            activated = true;
        }

        public void SetMission(MissionObjective value) => mission = value;
    }
}
