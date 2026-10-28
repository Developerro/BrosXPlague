using UnityEngine;
using Plague.Core;
using Plague.Interaction;
using Plague.Player;

namespace Plague.Patients
{
    // Area da fila: o Carregador aperta E aqui pra devolver quem esta na carroca
    [RequireComponent(typeof(Collider2D))]
    public class QueueReturnZone : MonoBehaviour, IInteractable
    {
        public Transform Transform => transform;
        public string PromptText => "Devolver";

        // So quem nao foi examinado, e com espaco na fila
        public bool CanInteract(PlayerRole role)
        {
            if (role != PlayerRole.Carrier) return false;
            if (CartCargo.Local == null || CartCargo.Local.FirstUnassessed() == null) return false;

            return Patient.CountInState(PatientState.Queued) < PatientQueue.Instance.Capacity;
        }

        public void Interact(GameObject interactor)
        {
            // Com mais de um na carroca, devolve o primeiro nao examinado
            Patient patient = CartCargo.Local != null ? CartCargo.Local.FirstUnassessed() : null;
            if (patient != null)
                patient.RequestReturnToQueue();
        }
    }
}