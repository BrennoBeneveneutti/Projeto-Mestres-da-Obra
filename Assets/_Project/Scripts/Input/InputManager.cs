using UnityEngine;
using UnityEngine.EventSystems;
using MestreDaObra.Core;
using MestreDaObra.Gameplay;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MestreDaObra.Inputs
{
    /// <summary>
    /// Single Tap em qualquer área da tela.
    /// Compatível com Unity 2023/6: usa o Input System novo quando ativo (padrão),
    /// e o Input legacy caso o projeto use "Input Manager (Old)" ou "Both".
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TimingBarController timingBar;
        [SerializeField] private bool ignoreTapsOverUI = false;

        public void Bind(GameManager gm, TimingBarController bar) { gameManager = gm; timingBar = bar; }

        private void Update()
        {
            if (TryGetTap()) HandleTap();
        }

        private bool TryGetTap()
        {
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
                return !IsOverUI(ts.primaryTouch.touchId.ReadValue());

#if UNITY_EDITOR
            var mouse = Mouse.current;   // só para testar no Editor
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                return !IsOverUI(-1);
#endif
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
#if UNITY_EDITOR
            if (Input.GetMouseButtonDown(0)) return !IsOverUI(-1);   // só para testar no Editor
#endif
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began) return !IsOverUI(t.fingerId);
            }
            return false;
#else
            return false;
#endif
        }

        private bool IsOverUI(int id)
        {
            if (!ignoreTapsOverUI || EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(id);
        }

        private void HandleTap()
        {
            switch (gameManager.State)
            {
                case GameState.Preparacao:  gameManager.ConfirmPreparation(); break;
                case GameState.Argamassa:
                case GameState.Tijolos:
                case GameState.Reboco:      timingBar.RegisterTap(); break;
            }
        }
    }
}
