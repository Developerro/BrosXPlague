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

        // Provisorio: comeca o jogo direto ao dar play.
        // Na Etapa 2 quem chama isso e o host.
        private void Start()
        {
            SetState(GameState.Running);
        }
    }
}