using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using Plague.Core;
using Plague.Gameplay;
using Plague.Interaction;
using Plague.Player;
using Plague.UI;

namespace Plague.Patients
{
    [RequireComponent(typeof(PhotonView))]
    public class Patient : MonoBehaviourPun, IPunInstantiateMagicCallback, IInteractable
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsDizzyHash = Animator.StringToHash("IsDizzy");
        private const int CarriedSortingOrder = -1; // atras da carroca

        // Todos os pacientes existentes nesta maquina
        private static readonly List<Patient> all = new List<Patient>();
        public static IReadOnlyList<Patient> All => all;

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
        public PatientState State { get; private set; } = PatientState.Queued;
        public int SlotIndex { get; private set; } = -1;
        public TagState Diagnosis { get; private set; } = TagState.Unassessed;
        public bool IsBeingExamined { get; private set; }
        public bool IsStunned { get; private set; }
        public bool IsCarried => State == PatientState.Carried;

        public Transform Transform => transform;
        public string PromptText => "Examinar";

        private GameConfig config;
        private Vector3 targetPosition;
        private bool hasTarget;
        private Vector3 lastPosition;
        private CartCargo carrierCargo;
        private int defaultSortingOrder;
        private bool isBeingDestroyed;

        // Exame em andamento nesta maquina (so na do Examinador)
        private bool isExaminingHere;
        private PlayerInputReader examinerInput;

        // Fuga, contencao e carroca: so o host usa
        private readonly List<Vector3> fleePath = new List<Vector3>();
        private int fleePathIndex;
        private DeliveryZone fleeDestination;
        private float stunTimer;
        private bool wasFugitive;

        private bool HasArrived => hasTarget && (transform.position - targetPosition).sqrMagnitude < 0.0025f;
        private bool IsAtFront => State == PatientState.Queued && SlotIndex == 0 && HasArrived;
        private bool IsStunnedFugitive => State == PatientState.Fleeing && IsStunned;

        private void Awake()
        {
            statusIcon.enabled = false;
            defaultSortingOrder = spriteRenderer.sortingOrder;
        }

        private void OnEnable()
        {
            all.Add(this);
        }

        private void OnDisable()
        {
            all.Remove(this);
        }

        // Quantos pacientes estao num estado (vale nas duas maquinas)
        public static int CountInState(PatientState state)
        {
            int count = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].State == state)
                    count++;
            }
            return count;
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

        // ---------- Posicao (fila ou espera) ----------

        // So o host chama; avisa os dois onde o paciente deve ficar
        public void SetSlot(PatientState state, int index, Vector3 position)
        {
            photonView.RPC(nameof(RpcSetSlot), RpcTarget.All, (int)state, index, position);
        }

        [PunRPC]
        private void RpcSetSlot(int state, int index, Vector3 position)
        {
            State = (PatientState)state;
            SlotIndex = index;
            targetPosition = position;
            hasTarget = true;
        }

        // ---------- Interacao ----------

        public bool CanInteract(PlayerRole role)
        {
            if (role == PlayerRole.Examiner)
            {
                if (Diagnosis != TagState.Unassessed) return false;

                // Fugitivo tonto: examina em qualquer lugar
                if (IsStunnedFugitive) return true;

                // Na fila, so o primeiro, e com lugar na espera
                return IsAtFront && WaitingArea.Instance != null && WaitingArea.Instance.HasRoom;
            }

            if (CartCargo.Local == null) return false;

            // Com alguem devolvivel na carroca, a fila e pra devolver, nao pra trocar
            bool holdingReturnable = CartCargo.Local.HasPatient
                && CartCargo.Local.CurrentPatient.Diagnosis == TagState.Unassessed;

            // Carregador: quem espera, largado, fugitivo tonto (fora de exame), ou o primeiro da fila
            return State == PatientState.Waiting
                || State == PatientState.Dropped
                || (IsStunnedFugitive && !IsBeingExamined)
                || (IsAtFront && !IsBeingExamined && !holdingReturnable);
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

        // Trava o Examinador e abre o QTE, mais rapido conforme a dificuldade
        private void StartExam(GameObject examiner)
        {
            if (ExamQTE.Instance == null || ExamQTE.Instance.IsRunning) return;

            examinerInput = examiner.GetComponent<PlayerInputReader>();
            if (examinerInput != null)
                examinerInput.SetLocked(true);

            isExaminingHere = true;

            // Avisa os dois que esse paciente esta sendo examinado
            photonView.RPC(nameof(RpcSetBeingExamined), RpcTarget.All, true);

            ExamQTE.Instance.Open(success =>
            {
                EndLocalExam();
                OnExamFinished(success);
            }, Difficulty.QteSpeedMultiplier);
        }

        // O fugitivo acordou no meio do QTE: fecha sem punicao
        private void CancelLocalExam()
        {
            if (!isExaminingHere) return;

            ExamQTE.Instance.Cancel();
            EndLocalExam();
        }

        // Destrava o Examinador e avisa os dois que o exame acabou
        private void EndLocalExam()
        {
            isExaminingHere = false;

            if (examinerInput != null)
                examinerInput.SetLocked(false);

            examinerInput = null;
            photonView.RPC(nameof(RpcSetBeingExamined), RpcTarget.All, false);
        }

        [PunRPC]
        private void RpcSetBeingExamined(bool value)
        {
            IsBeingExamined = value;
        }

        // Acertou: pede o diagnostico. Errou: pede a fuga
        private void OnExamFinished(bool success)
        {
            if (success)
                photonView.RPC(nameof(RpcRequestDiagnosis), RpcTarget.MasterClient);
            else
                photonView.RPC(nameof(RpcRequestFlee), RpcTarget.MasterClient);
        }

        // Roda so no host: registra e avisa os dois
        [PunRPC]
        private void RpcRequestDiagnosis()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            if (Diagnosis != TagState.Unassessed) return;

            bool fromQueue = State == PatientState.Queued;
            if (!fromQueue && !IsStunnedFugitive) return;
            if (fromQueue && !WaitingArea.Instance.HasRoom) return;

            // Cleared = saudavel, Quarantined = doente
            TagState result = IsInfected ? TagState.Quarantined : TagState.Cleared;
            photonView.RPC(nameof(RpcSetDiagnosis), RpcTarget.All, (int)result);

            // Da fila vai pra espera; o tonto continua tonto e depois volta a correr
            if (fromQueue)
            {
                PatientQueue.Instance.RemovePatient(this);
                WaitingArea.Instance.Add(this);
            }
        }

        [PunRPC]
        private void RpcSetDiagnosis(int result)
        {
            Diagnosis = (TagState)result;

            statusIcon.sprite = Diagnosis == TagState.Quarantined ? infectedIcon : healthyIcon;
            statusIcon.enabled = true;
        }

        // ---------- Carroca: pegar ----------

        private void RequestPickup(GameObject carrier)
        {
            PhotonView carrierView = carrier.GetComponent<PhotonView>();
            if (carrierView == null) return;

            photonView.RPC(nameof(RpcRequestPickup), RpcTarget.MasterClient, carrierView.ViewID);
        }

        // Roda so no host: confere de onde ele sai, troca se precisar e avisa os dois
        [PunRPC]
        private void RpcRequestPickup(int carrierViewId)
        {
            if (!PhotonNetwork.IsMasterClient) return;

            bool fromQueue = IsAtFront && !IsBeingExamined;
            bool fromWaiting = State == PatientState.Waiting;
            bool fromStun = IsStunnedFugitive && !IsBeingExamined;
            bool fromDropped = State == PatientState.Dropped;
            if (!fromQueue && !fromWaiting && !fromStun && !fromDropped) return;

            CartCargo cargo = FindCargo(carrierViewId);
            if (cargo == null) return;

            // Carroca cheia: larga quem esta nela e pega este
            if (cargo.HasPatient)
            {
                if (cargo.CurrentPatient == this) return;
                cargo.CurrentPatient.DropFromCart();
            }

            if (fromQueue)
                PatientQueue.Instance.RemovePatient(this);
            else if (fromWaiting)
                WaitingArea.Instance.Remove(this);

            wasFugitive = fromStun;
            photonView.RPC(nameof(RpcSetCarrier), RpcTarget.All, carrierViewId);
        }

        [PunRPC]
        private void RpcSetCarrier(int carrierViewId)
        {
            State = PatientState.Carried;
            SlotIndex = -1;
            hasTarget = false;

            // Se estava fugindo, a fuga acaba aqui
            fleePath.Clear();
            fleeDestination = null;
            SetStunned(false);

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

        // Desce da carroca e volta a ser desenhado normalmente
        private void ReleaseFromCart()
        {
            if (carrierCargo != null)
                carrierCargo.ClearPatient();

            carrierCargo = null;
            spriteRenderer.sortingOrder = defaultSortingOrder;
        }

        private static CartCargo FindCargo(int carrierViewId)
        {
            PhotonView view = PhotonView.Find(carrierViewId);
            return view != null ? view.GetComponentInChildren<CartCargo>() : null;
        }

        // ---------- Carroca: largar ----------

        // Chamado na maquina do Carregador (E sem nada por perto)
        public void RequestDrop()
        {
            photonView.RPC(nameof(RpcRequestDrop), RpcTarget.MasterClient);
        }

        [PunRPC]
        private void RpcRequestDrop()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            DropFromCart();
        }

        // So o host: ex-fugitivo volta a fugir; o resto fica parado onde caiu
        private void DropFromCart()
        {
            if (!IsCarried) return;

            photonView.RPC(nameof(RpcReleaseFromCart), RpcTarget.All);

            if (wasFugitive)
                StartFlee();
            else
                photonView.RPC(nameof(RpcSetDropped), RpcTarget.All, transform.position);
        }

        [PunRPC]
        private void RpcSetDropped(Vector3 position)
        {
            State = PatientState.Dropped;
            SlotIndex = -1;
            targetPosition = position;
            hasTarget = true;
        }

        // ---------- Carroca: devolver ----------

        // Chamado pela QueueReturnZone na maquina do Carregador
        public void RequestReturnToQueue()
        {
            photonView.RPC(nameof(RpcRequestReturn), RpcTarget.MasterClient);
        }

        // Roda so no host: so volta quem nao foi examinado, e com espaco na fila
        [PunRPC]
        private void RpcRequestReturn()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            if (!IsCarried || Diagnosis != TagState.Unassessed) return;
            if (!PatientQueue.Instance.HasRoom) return;

            photonView.RPC(nameof(RpcReleaseFromCart), RpcTarget.All);
            PatientQueue.Instance.AddToEnd(this);
        }

        [PunRPC]
        private void RpcReleaseFromCart()
        {
            ReleaseFromCart();
        }

        // ---------- Entrega ----------

        // So o host chama: desce da carroca e anda ate sumir
        public void SendAway(Vector3 exitPosition)
        {
            photonView.RPC(nameof(RpcLeave), RpcTarget.All, exitPosition);
        }

        [PunRPC]
        private void RpcLeave(Vector3 exitPosition)
        {
            ReleaseFromCart();

            State = PatientState.Leaving;
            SlotIndex = -1;
            targetPosition = exitPosition;
            hasTarget = true;
        }

        // ---------- Fuga ----------

        // Roda so no host: errou o QTE
        [PunRPC]
        private void RpcRequestFlee()
        {
            if (!PhotonNetwork.IsMasterClient) return;

            if (State == PatientState.Queued)
            {
                StartFlee();
                return;
            }

            // Fugitivo tonto: acorda na hora e volta a correr
            if (IsStunnedFugitive)
                photonView.RPC(nameof(RpcSetStunned), RpcTarget.All, false);
        }

        // So o host: sai de onde estiver e corre pra uma zona sorteada
        public void StartFlee()
        {
            if (!PhotonNetwork.IsMasterClient) return;

            // 50% pra cada lado: pode acertar a zona por sorte
            ZoneType zone = Random.value < 0.5f ? ZoneType.City : ZoneType.Quarantine;
            FleeRoute route = FleeRoute.Get(zone);
            if (route == null)
            {
                Debug.LogWarning($"[Patient] Sem rota de fuga pra {zone}.");
                return;
            }

            if (State == PatientState.Queued)
                PatientQueue.Instance.RemovePatient(this);
            else if (State == PatientState.Waiting)
                WaitingArea.Instance.Remove(this);

            fleeDestination = route.Zone;
            fleePath.Clear();
            fleePath.AddRange(route.BuildPath(transform.position));
            fleePathIndex = 0;

            photonView.RPC(nameof(RpcSetFleeing), RpcTarget.All);
        }

        [PunRPC]
        private void RpcSetFleeing()
        {
            State = PatientState.Fleeing;
            SlotIndex = -1;
            hasTarget = false;
        }

        // Segue o caminho sorteado, mais rapido conforme a dificuldade
        private void UpdateFlee()
        {
            if (fleePathIndex >= fleePath.Count) return;

            Vector3 waypoint = fleePath[fleePathIndex];
            transform.position = Vector3.MoveTowards(
                transform.position,
                waypoint,
                Difficulty.FleeSpeed * Time.deltaTime
            );

            if ((transform.position - waypoint).sqrMagnitude > 0.0025f) return;

            fleePathIndex++;
            if (fleePathIndex >= fleePath.Count && fleeDestination != null)
                fleeDestination.ResolveArrival(this);
        }

        // ---------- Contencao ----------

        // Chamado pelo tapa do Examinador
        public void RequestStun()
        {
            photonView.RPC(nameof(RpcRequestStun), RpcTarget.MasterClient);
        }

        // Roda so no host: atordoa quem esta fugindo
        [PunRPC]
        private void RpcRequestStun()
        {
            if (!PhotonNetwork.IsMasterClient) return;
            if (State != PatientState.Fleeing || IsStunned) return;

            stunTimer = config.stunDuration;
            photonView.RPC(nameof(RpcSetStunned), RpcTarget.All, true);
        }

        [PunRPC]
        private void RpcSetStunned(bool value)
        {
            SetStunned(value);
        }

        private void SetStunned(bool value)
        {
            IsStunned = value;

            if (animator.runtimeAnimatorController != null)
                animator.SetBool(IsDizzyHash, value);

            // Acordou no meio do exame: o QTE fecha sem punicao
            if (!value)
                CancelLocalExam();
        }

        // Host: conta o tempo tonto; acabou, volta a correr do mesmo ponto
        private void UpdateStun()
        {
            // Tontura eterna: so acorda quando for pego
            if (ShopManager.IsActive(BuffType.PermanentStun)) return;

            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f)
                photonView.RPC(nameof(RpcSetStunned), RpcTarget.All, false);
        }

        // ---------- Movimento e animacao ----------

        private void Update()
        {
            // So o host move; na carroca quem posiciona e a CartCargo
            if (photonView.IsMine && config != null && !isBeingDestroyed)
            {
                if (State == PatientState.Fleeing)
                {
                    if (IsStunned)
                        UpdateStun();
                    else
                        UpdateFlee();
                }
                else if (hasTarget && !IsCarried)
                {
                    UpdateWalk();
                }
            }

            UpdateAnimation();
        }

        // Fila, espera, largado e saida depois de entregue
        private void UpdateWalk()
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                config.patientMoveSpeed * Time.deltaTime
            );

            // Entregue: some quando chega no fim do caminho
            if (State == PatientState.Leaving && HasArrived)
            {
                isBeingDestroyed = true;
                PhotonNetwork.Destroy(gameObject);
            }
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
                {
                    animator.speed = 1f;
                    animator.SetFloat(SpeedHash, 0f);
                }
                return;
            }

            if (Mathf.Abs(delta.x) > 0.001f)
                spriteRenderer.flipX = delta.x < 0f;

            if (animator.runtimeAnimatorController == null) return;

            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            animator.SetFloat(SpeedHash, speed);

            // Fugindo (e nao tonto): a animacao acompanha a velocidade da fuga
            bool isRunning = State == PatientState.Fleeing && !IsStunned && config != null;
            animator.speed = isRunning ? Difficulty.FleeSpeed / config.patientMoveSpeed : 1f;
        }
    }
}