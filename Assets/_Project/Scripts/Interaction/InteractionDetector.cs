using System;
using System.Collections.Generic;
using UnityEngine;
using Plague.Core;

namespace Plague.Interaction
{
    public class InteractionDetector : MonoBehaviour
    {
        [SerializeField] private LayerMask interactableLayer;

        private readonly List<Collider2D> overlapResults = new List<Collider2D>(10);
        private ContactFilter2D contactFilter;
        private IInteractable currentTarget;
        private GameConfig config;
        private PlayerRole role;

        public PlayerRole Role => role;
        public IInteractable CurrentTarget => currentTarget;

        /// A UI escuta isso pra mostrar/esconder o prompt
        public event Action<IInteractable> OnTargetChanged;

        private void Start()
        {
            config = GameManager.Instance.Config;

            contactFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = interactableLayer,
                useTriggers = true
            };
        }

        /// Definido em runtime pelo PlayerNetworkController, com base em quem e host.
        public void SetRole(PlayerRole newRole)
        {
            role = newRole;
        }

        private void Update()
        {
            if (config == null) return;
            RefreshTarget();
        }

        private void RefreshTarget()
        {
            Physics2D.OverlapCircle(
                transform.position,
                config.interactionRadius,
                contactFilter,
                overlapResults
            );

            IInteractable best = null;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < overlapResults.Count; i++)
            {
                if (!overlapResults[i].TryGetComponent(out IInteractable candidate)) continue;
                if (!candidate.CanInteract(role)) continue;

                float distance = (overlapResults[i].transform.position - transform.position).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    best = candidate;
                }
            }

            if (!ReferenceEquals(best, currentTarget))
            {
                currentTarget = best;
                OnTargetChanged?.Invoke(currentTarget);
            }
        }

        public void TryInteract()
        {
            currentTarget?.Interact(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            float radius = config != null ? config.interactionRadius : 0.8f;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}