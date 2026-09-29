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
        private const int CarriedSortingOrder = -1; // atras da carroca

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
        public bool IsBeingExamined { get; private set; }
        public bool IsCarried => carrierCargo != null;

        public Transform Transform => transform;
        public string PromptText => "Examinar";

        private GameConfig config;
        private Vector3 targetPosition;
        private bool hasTarget;
        private Vector3 lastPosition;
        private CartCargo carrierCargo;

        private bool HasArrived => hasTarget && (transform.position - targetPosition).sqrMagnitude < 0.0025f;
        private bool IsAtFront => QueueIndex == 0 && HasArrived && !IsCarried;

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

        // ---------- Fila ----------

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

        // ---------- Interacao ----------

        public bool CanInteract(PlayerRole role)
        {
            if (!IsAtFront) return false;

            if (role == PlayerRole.Examiner)
                return Diagnosis == TagState.Unassessed;

            // Carregador: carroca vazia e ninguem examinando esse paciente
            return !IsBeingExamined && CartCargo.Local != null && !CartCargo.Local.HasPatient;
        }

        public void Interact(GameObject interactor)
        {
            if (!interactor.TryGetComponent(out InteractionDetector detector)) return;

            if (detector.Role == PlayerRole.Examiner)
                StartExam(interactor);
            else
                RequestPickup(interactor);
        }

        // ---------- Exame ----------

        // Trava o Examinador e abre o QTE
        private void StartExam(GameObject examiner)
        {
            if (ExamQTE.Instance == null || ExamQTE.Instance.IsRunning) return;

            PlayerInputReader input = examiner.GetComponent<PlayerInputReader>();
            if (input != null)
                input.SetLocked(true);

            // Avisa os dois que esse paciente esta sendo examinado
            photonView.RPC(nameof(RpcSetBeingExamined), RpcTarget.All, true);

            ExamQTE.Instance.Open(success =>
            {
                if (input != null)
                    input.SetLocked(false);

                photonView.RPC(nameof(RpcSetBeingExamined), RpcTarget.All, false);
                OnExamFinished(success);
            });
        }

        [PunRPC]
        private void RpcSetBeingExamined(bool value)
        {
            IsBeingExamined = value;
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

        // ---------- Carroca ----------

        private void RequestPickup(GameObject carrier)
        {
            PhotonView carrierView = carrier.GetComponent<PhotonView>();
            if (carrierView == null) return;

            photonView.RPC(nameof(RpcRequestPickup), RpcTarget.MasterClient, carrierView.ViewID);
        }

        // Roda so no host: confere, tira da fila e avisa os dois
        [PunRPC]
        private void RpcRequestPickup(int carrierViewId)
        {
            if (!PhotonNetwork.IsMasterClient) return;
            if (!IsAtFront || IsBeingExamined) return;

            CartCargo cargo = FindCargo(carrierViewId);
            if (cargo == null || cargo.HasPatient) return;

            PatientQueue.Instance.RemovePatient(this);
            photonView.RPC(nameof(RpcSetCarrier), RpcTarget.All, carrierViewId);
        }

        [PunRPC]
        private void RpcSetCarrier(int carrierViewId)
        {
            QueueIndex = -1;
            hasTarget = false;

            carrierCargo = FindCargo(carrierViewId);
            if (carrierCargo != null)
                carrierCargo.SetPatient(this);

            // Desenha atras da carroca, como se estivesse sentado dentro
            spriteRenderer.sortingOrder = CarriedSortingOrder;
        }

        // Chamado pela carroca: olha pro mesmo lado do Carregador
        public void SetCarriedFacing(bool facingLeft)
        {
            spriteRenderer.flipX = facingLeft;
        }

        private static CartCargo FindCargo(int carrierViewId)
        {
            PhotonView view = PhotonView.Find(carrierViewId);
            return view != null ? view.GetComponentInChildren<CartCargo>() : null;
        }

        // ---------- Movimento e animacao ----------

        private void Update()
        {
            // So o host move na fila; na carroca quem posiciona e a CartCargo
            if (photonView.IsMine && hasTarget && !IsCarried && config != null)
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

            // Sentado na carroca: fica em Idle, e o flip vem da carroca
            if (IsCarried)
            {
                if (animator.runtimeAnimatorController != null)
                    animator.SetFloat(SpeedHash, 0f);
                return;
            }

            if (Mathf.Abs(delta.x) > 0.001f)
                spriteRenderer.flipX = delta.x < 0f;

            if (animator.runtimeAnimatorController == null) return;

            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            animator.SetFloat(SpeedHash, speed);
        }
    }
}