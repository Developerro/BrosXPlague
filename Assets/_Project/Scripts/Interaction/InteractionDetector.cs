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
        private Transform origin;

        public PlayerRole Role => role;
        public IInteractable CurrentTarget => currentTarget;

        // A UI escuta isso pra mostrar/esconder o prompt
        public event Action<IInteractable> OnTargetChanged;

        private Vector3 OriginPosition => origin != null ? origin.position : transform.position;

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

        // Definido em runtime pelo PlayerNetworkController
        public void SetRole(PlayerRole newRole)
        {
            role = newRole;
        }

        // De onde o alcance e medido (o Carregador usa a carroca)
        public void SetOrigin(Transform newOrigin)
        {
            origin = newOrigin;
        }

        private void Update()
        {
            if (config == null) return;
            RefreshTarget();
        }

        // Pega o interagivel valido mais proximo da origem
        private void RefreshTarget()
        {
            Vector3 center = OriginPosition;

            Physics2D.OverlapCircle(
                center,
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

                float distance = (overlapResults[i].transform.position - center).sqrMagnitude;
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
            Gizmos.DrawWireSphere(OriginPosition, radius);
        }
    }
}