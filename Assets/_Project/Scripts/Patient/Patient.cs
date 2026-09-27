using Photon.Pun;
using UnityEngine;
using Plague.Core;

namespace Plague.Patients
{
    [RequireComponent(typeof(PhotonView))]
    public class Patient : MonoBehaviourPun, IPunInstantiateMagicCallback
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private RuntimeAnimatorController[] archetypeControllers;

        public int ArchetypeCount => archetypeControllers.Length;
        public int ArchetypeIndex { get; private set; }
        public bool IsInfected { get; private set; }

        private GameConfig config;
        private Vector3 targetPosition;
        private bool hasTarget;
        private Vector3 lastPosition;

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

        // So o host chama
        public void SetTarget(Vector3 position)
        {
            targetPosition = position;
            hasTarget = true;
        }

        private void Update()
        {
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