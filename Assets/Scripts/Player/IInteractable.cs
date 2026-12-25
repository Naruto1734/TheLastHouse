using UnityEngine;

namespace TheLastHouse.Player
{
    /// <summary>Implemented by keys, fuses, doors, puzzles, batteries and the escape gate.</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract(GameObject player);
        void Interact(GameObject player);
    }
}
