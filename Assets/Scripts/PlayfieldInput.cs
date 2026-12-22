using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using Simulation = UnityEditor.DeviceSimulation;
#endif

namespace PocketArcade
{
#if UNITY_EDITOR
    // The legacy remote touch queue can drop entire taps before uGUI sees them.
    public sealed class ArcadeSimulatorInput : Simulation.DeviceSimulatorPlugin
    {
        public override string title => "Pocket Arcade input";
        internal static event Action<int,Simulation.TouchPhase,Vector2> Touch;
        public override void OnCreate() => deviceSimulator.touchScreenInput += Forward;
        public override void OnDestroy() => deviceSimulator.touchScreenInput -= Forward;

        private static void Forward(Simulation.TouchEvent e)
        {
            if (UnityEditor.EditorApplication.isPlaying && !UnityEditor.EditorApplication.isPaused)
                Touch?.Invoke(e.touchId,e.phase,e.position);
        }
    }
#endif

    // Touch and simulated pointers are delivered by uGUI. On desktop Unity can
    // deliver several IMGUI mouse edges for one frame of legacy mouse state.
    internal sealed class PlayfieldInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler
    {
        internal Action<Vector2> Press, Move, Release;
        internal Func<bool> EnabledForPlay;
        internal Camera Camera;
        private readonly HashSet<int> held = new();
        private int mousePresses;
        internal bool Holding => held.Count > 0 || mousePresses > 0;
        internal int PointerId { get; private set; }
        internal bool IsHeld(int id) => id == -1 ? mousePresses > 0 : held.Contains(id);
        private bool Inside(Vector2 p) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,p,Camera);

#if UNITY_EDITOR
        private bool simulatorInput;
        private void OnEnable() => ArcadeSimulatorInput.Touch += ReceiveSimulator;

        internal void ReceiveSimulator(int id,Simulation.TouchPhase phase,Vector2 position)
        {
            // Use the original stream exclusively, including when the legacy
            // copy arrives a frame later. The toolbar still uses normal uGUI.
            simulatorInput = true;
            switch (phase)
            {
                case Simulation.TouchPhase.Began:
                    if (Inside(position)) Begin(id,position);
                    break;
                case Simulation.TouchPhase.Moved:
                    MovePointer(id,position);
                    break;
                case Simulation.TouchPhase.Ended:
                    End(id,position);
                    break;
                case Simulation.TouchPhase.Canceled:
                    held.Remove(id);
                    break;
            }
        }
#else
        private const bool simulatorInput = false;
#endif

        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

        public void OnPointerDown(PointerEventData data)
        {
            if (simulatorInput || data.button != PointerEventData.InputButton.Left) return;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (data.pointerId == -1) { MouseEdge(true,data.position,false); return; }
#endif
            Begin(data.pointerId,data.position);
        }

        public void OnDrag(PointerEventData data)
        {
            if (!simulatorInput) MovePointer(data.pointerId,data.position);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (simulatorInput || data.button != PointerEventData.InputButton.Left) return;
#if UNITY_EDITOR || UNITY_STANDALONE
            if (data.pointerId == -1) { MouseEdge(false,data.position,false); return; }
#endif
            End(data.pointerId,data.position);
        }

        private void MovePointer(int id,Vector2 position)
        {
            if (!IsHeld(id) || !EnabledForPlay()) return;
            PointerId = id;
            Move?.Invoke(position);
        }

        private void Begin(int id,Vector2 position)
        {
            if (!EnabledForPlay()) return;
            // uGUI can report the next mouse down before the previous up.
            if (id == -1) mousePresses++;
            else held.Add(id);
            PointerId = id;
            Press?.Invoke(position);
        }

        private void End(int id,Vector2 position)
        {
            if (!IsHeld(id)) return;
            if (id == -1) mousePresses--;
            else held.Remove(id);
            PointerId = id;
            if (EnabledForPlay()) Release?.Invoke(position);
        }

        internal void Cancel()
        {
            held.Clear();
            mousePresses = 0;
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            ArcadeSimulatorInput.Touch -= ReceiveSimulator;
            simulatorInput = false;
#endif
            Cancel();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
#if UNITY_EDITOR
            simulatorInput = false;
#endif
            Cancel();
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        private int frame = -1;
        private int rawDown,rawUp,uiDown,uiUp;

        private void MouseEdge(bool down,Vector2 position,bool raw)
        {
            if (frame != Time.frameCount)
            {
                frame = Time.frameCount;
                rawDown = rawUp = uiDown = uiUp = 0;
            }
            // Match the nth event from one source with the nth from the other.
            // A second click in the same frame must never be filtered by time.
            if (down)
            {
                if (raw ? ++rawDown > uiDown : ++uiDown > rawDown) Begin(-1,position);
            }
            else if (raw ? ++rawUp > uiUp : ++uiUp > rawUp) End(-1,position);
        }

        private void OnGUI() => ReceiveMouse(Event.current);

        internal void ReceiveMouse(Event e)
        {
            if (simulatorInput || e.button != 0 || Input.touchCount > 0) return;
            if (e.rawType is not (EventType.MouseDown or EventType.MouseUp or EventType.MouseDrag)) return;
            var p = new Vector2(e.mousePosition.x,Screen.height-e.mousePosition.y);
            if (e.rawType == EventType.MouseDrag)
            {
                MovePointer(-1,p);
                return;
            }
            bool down = e.rawType == EventType.MouseDown;
            if (down && !Inside(p)) return;
            MouseEdge(down,p,true);
        }
#endif
    }

    public sealed partial class Arcade
    {
        private PlayfieldInput playInput;
        private RectTransform playTapArea;

        private RectTransform FullTapArea()
        {
            playTapArea = Element("Play input",page);
            playTapArea.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch(playTapArea);
            FitGameVeil(playTapArea);
            return playTapArea;
        }

        private void BindPlayInput(RectTransform area,Action<Vector2> press,
            Action<Vector2> move = null,Action<Vector2> release = null)
        {
            if (!area.TryGetComponent<Image>(out var surface))
            {
                surface = area.gameObject.AddComponent<Image>();
                surface.color = Color.clear;
            }
            surface.raycastTarget = true;
            playInput = area.gameObject.AddComponent<PlayfieldInput>();
            playInput.Camera = canvas.worldCamera;
            playInput.EnabledForPlay = () => inGame && tick != null && !ended && !GameplayPaused;
            playInput.Press = press;
            playInput.Move = move;
            playInput.Release = release;
        }
    }
}
