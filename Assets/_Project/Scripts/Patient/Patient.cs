using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Interaction;
using Plague.Player;
using Plague.UI;

namespace Plague.Patients
{
    [RequireComponent(typeof(PhotonView))]
    public class Patient : MonoBehaviourPun, IPunInstantiateMagicCallback, IInteractable
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private RuntimeAnimatorController[] archetypeControllers;

        [Header("Status Icon")]
        [SerializeField] private SpriteRenderer statusIcon;
        [SerializeField] private Sprite healthyIcon;
        [SerializeField] private Sprite infectedIcon;

        public int ArchetypeCount => archetypeControllers.Length;
        public int ArchetypeIndex { get; private set; }
        public bool IsInfected { get; private set; }
        public int QueueIndex { get; private set; } = -1;
        public TagState Diagnosis { get; private set; } = TagState.Unassessed;

        public Transform Transform => transform;
        public string PromptText => "Examinar";

        private GameConfig config;
        private Vector3 targetPosition;
        private bool hasTarget;
        private Vector3 lastPosition;

        private bool HasArrived => hasTarget && (transform.position - targetPosition).sqrMagnitude < 0.0025f;

        private void Awake()
        {
            statusIcon.enabled = false;
        }

        // Recebe do host qual paciente e se esta doente
        public void OnPhotonInstantiate(PhotonMessageInfo info)
        {
            object[] data = info.photonView.InstantiationData;
            ArchetypeIndex = (int)data[0];
            IsInfected = (bool)data[1];

            gameObject.name = $"Patient_{ArchetypeIndex + 1}_{photonView.ViewID}";

            if (ArchetypeIndex >= 0 && ArchetypeIndex < archetypeControllers.Length)
                animator.runtimeAnimatorController = archetypeControllers[ArchetypeIndex];
        }

        private void Start()
        {
            config = GameManager.Instance.Config;
            lastPosition = transform.position;
        }

        // So o host chama; avisa os dois jogadores da posicao na fila
        public void SetQueueSlot(int index, Vector3 position)
        {
            photonView.RPC(nameof(RpcSetQueueSlot), RpcTarget.All, index, position);
        }

        [PunRPC]
        private void RpcSetQueueSlot(int index, Vector3 position)
        {
            QueueIndex = index;
            targetPosition = position;
            hasTarget = true;
        }

        // So o primeiro da fila, ja parado e ainda sem diagnostico
        public bool CanInteract(PlayerRole role)
        {
            return role == PlayerRole.Examiner
                && QueueIndex == 0
                && HasArrived
                && Diagnosis == TagState.Unassessed;
        }

        // Trava o Examinador e abre o QTE
        public void Interact(GameObject interactor)
        {
            if (ExamQTE.Instance == null || ExamQTE.Instance.IsRunning) return;

            PlayerInputReader input = interactor.GetComponent<PlayerInputReader>();
            if (input != null)
                input.SetLocked(true);

            ExamQTE.Instance.Open(success =>
            {
                if (input != null)
                    input.SetLocked(false);

                OnExamFinished(success);
            });
        }

        // Acertou: pede pro host registrar. Errou: pode tentar de novo
        private void OnExamFinished(bool success)
        {
            if (!success)
            {
                Debug.Log($"[Patient] {name}: errou o exame.");
                return;
            }

            photonView.RPC(nameof(RpcRequestDiagnosis), RpcTarget.MasterClient);
        }

        // Roda so no host: confere e avisa os dois
        [PunRPC]
        private void RpcRequestDiagnosis()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            if (Diagnosis != TagState.Unassessed) return;

            // Cleared = saudavel, Quarantined = doente
            TagState result = IsInfected ? TagState.Quarantined : TagState.Cleared;
            photonView.RPC(nameof(RpcSetDiagnosis), RpcTarget.All, (int)result);
        }

        [PunRPC]
        private void RpcSetDiagnosis(int result)
        {
            Diagnosis = (TagState)result;

            statusIcon.sprite = Diagnosis == TagState.Quarantined ? infectedIcon : healthyIcon;
            statusIcon.enabled = true;
        }

        private void Update()
        {
            // So o host move; o cliente recebe a posicao pela rede
            if (photonView.IsMine && hasTarget && config != null)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetPosition,
                    config.patientMoveSpeed * Time.deltaTime
                );
            }

            UpdateAnimation();
        }

        // Speed e flip calculados pela variacao de posicao
        private void UpdateAnimation()
        {
            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;

            if (Mathf.Abs(delta.x) > 0.001f)
                spriteRenderer.flipX = delta.x < 0f;

            if (animator.runtimeAnimatorController == null) return;

            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            animator.SetFloat(SpeedHash, speed);
        }
    }
}