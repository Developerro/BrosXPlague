using UnityEngine;
using Plague.Core;

namespace Plague.Interaction
{
    public interface IInteractable
    {
        Transform Transform { get; }

        /// Esse papel pode usar isso? (ex: so o Examiner usa a bancada)
        bool CanInteract(PlayerRole role);

        /// Texto do balaozinho: "Examine", "Pick Up", "Drop"
        string PromptText { get; }

        void Interact(GameObject interactor);
    }
}