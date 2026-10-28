using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Patients;
using Plague.Player;

namespace Plague.Gameplay
{
    // Quarentena ou Cidade: recebe quem chega de carroca ou fugindo
    [RequireComponent(typeof(Collider2D))]
    public class DeliveryZone : MonoBehaviourPun
    {
        [SerializeField] private ZoneType zoneType;

        [Header("Saida")]
        [SerializeField] private Vector2 exitDirection = Vector2.left; // pra onde ele anda depois de entregue
        [SerializeField] private float exitDistance = 3f;

        public ZoneType Type => zoneType;

        // Roda na maquina do Carregador, onde a carroca tem fisica
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out CartCargo cargo)) return;
            if (cargo != CartCargo.Local || !cargo.HasPatient) return;

            // Copia antes: a lista muda quando cada um desce
            int[] patientViewIds = new int[cargo.Count];
            for (int i = 0; i < patientViewIds.Length; i++)
                patientViewIds[i] = cargo.Patients[i].photonView.ViewID;

            // Cada paciente e pontuado separado
            for (int i = 0; i < patientViewIds.Length; i++)
                photonView.RPC(nameof(RpcRequestDelivery), RpcTarget.MasterClient, patientViewIds[i]);
        }

        [PunRPC]
        private void RpcRequestDelivery(int patientViewId)
        {
            if (!PhotonNetwork.IsMasterClient) return;

            PhotonView view = PhotonView.Find(patientViewId);
            if (view == null || !view.TryGetComponent(out Patient patient)) return;
            if (!patient.IsCarried) return;

            ResolveArrival(patient);
        }

        // So o host: pontua ou tira vida, e manda o paciente embora
        public void ResolveArrival(Patient patient)
        {
            if (!PhotonNetwork.IsMasterClient) return;

            GameConfig config = GameManager.Instance.Config;

            // Doente vai pra Quarentena, saudavel vai pra Cidade
            bool isCorrect = (zoneType == ZoneType.Quarantine) == patient.IsInfected;

            if (isCorrect)
                MatchScore.Instance.RegisterCorrect();
            else if (patient.IsInfected)
                MatchScore.Instance.RegisterMistake(config.livesLostInfectedInCity);
            else
                MatchScore.Instance.RegisterMistake(config.livesLostHealthyInQuarantine);

            Vector3 exitPosition = patient.transform.position + (Vector3)(exitDirection.normalized * exitDistance);
            patient.SendAway(exitPosition);
        }
    }
}