using Photon.Pun;
using UnityEngine;
using Plague.Core;

namespace Plague.Patients
{
    [RequireComponent(typeof(PhotonView))]
    public class Patient : MonoBehaviourPun, IPunInstantiateMagicCallback
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] archetypeSprites;

        public int ArchetypeCount => archetypeSprites.Length;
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

            if (ArchetypeIndex >= 0 && ArchetypeIndex < archetypeSprites.Length)
                spriteRenderer.sprite = archetypeSprites[ArchetypeIndex];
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

            UpdateFacing();
        }

        private void UpdateFacing()
        {
            float deltaX = transform.position.x - lastPosition.x;
            lastPosition = transform.position;

            if (Mathf.Abs(deltaX) > 0.001f)
                spriteRenderer.flipX = deltaX < 0f;
        }
    }
}