using System;
using UnityEngine;

namespace Plague.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private GameConfig config;

        public GameConfig Config => config;
        public GameState State { get; private set; } = GameState.Lobby;

        public event Action<GameState> OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void SetState(GameState newState)
        {
            if (State == newState) return;

            State = newState;
            Debug.Log($"[GameManager] State -> {newState}");
            OnStateChanged?.Invoke(newState);
        }

        // Comeca direto, a nao ser que a intro ja tenha segurado a partida (Preparing)
        private void Start()
        {
            if (State == GameState.Lobby)
                SetState(GameState.Running);
        }
    }
}