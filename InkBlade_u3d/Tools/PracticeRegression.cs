// Copy into Assets only in a disposable clone. Run using -executeMethod PracticeRegression.Run.
#if UNITY_EDITOR
using InkBlade;
using InkBlade.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(1000)]
public sealed class PracticeRegression : MonoBehaviour
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Entry.unity");
        SessionState.SetBool("InkBlade.PracticeRegression", true);
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void StartProbe()
    {
        if (!SessionState.GetBool("InkBlade.PracticeRegression", false)) return;
        SessionState.EraseBool("InkBlade.PracticeRegression");
        var host = new GameObject("Practice regression");
        DontDestroyOnLoad(host);
        host.AddComponent<PracticeRegression>();
    }

    // Release timestamp in seconds from the same origin as the 20 ms press.
    readonly (int rate, double release, int held, int tier, float scale)[] cases =
    {
        (30, .502, 29, 0, .8f), (60, .502, 29, 0, .8f), (120, .502, 29, 0, .8f),
        (60, 1.552, 92, 3, .8f), (60, 1.552, 92, 3, 1.25f),
        (30, .024, 0, 0, .8f),
        (30, .520, 30, 1, .8f), (60, .520, 30, 1, .8f), (120, .520, 30, 1, .8f)
    };
    int index, failures, frames, tick, startTick, endTick;
    double origin, deadline, pressOffset, releaseOffset;
    bool running;
    Mouse mouse;
    Keyboard keyboard;
    float startX;
    bool keyboardDone;
    int flightFrame;
    PracticeAttack attack;
    PracticeMovement player;
    PracticeTarget target;
    Transform body;
    int Rate => cases[index].rate;
    bool Flight => cases[index].tier == 3;
    float Scale => cases[index].scale;
    double Release => cases[index].release;

    void Start()
    {
        InputSystem.settings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        mouse = InputSystem.AddDevice<Mouse>();
        InputSystem.EnableDevice(mouse);
        keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard);
        Debug.Log("PRACTICE mode=" + InputSystem.settings.updateMode);
    }

    void FixedUpdate()
    {
        if (!running) return;
        ++tick;
        if (tick == 5)
        {
            // Use the live fixed clock after the scene load has settled.
            origin = Time.fixedUnscaledTimeAsDouble + 12 * (double)Time.fixedDeltaTime;
            if (!keyboardDone)
            {
                startX = player.transform.position.x;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D), origin - .14);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(), origin - .04);
            }
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left), origin + .020);
            InputSystem.QueueStateEvent(mouse, new MouseState(), origin + Release);
        }
        if (tick < 5) return;
        if (attack.SwordQiBox.HasValue && flightFrame == 0) flightFrame = player.Actions.Frame;
        var state = player.Actions.State;
        if (state == FighterAction.Charging && startTick == 0)
        {
            startTick = tick;
            pressOffset = Time.fixedUnscaledTimeAsDouble - origin;
        }
        if (endTick == 0 && (state == FighterAction.GroundNormal || state == FighterAction.ChargeRelease))
        {
            endTick = tick;
            releaseOffset = Time.fixedUnscaledTimeAsDouble - origin;
        }
    }

    void LateUpdate()
    {
        if (++frames > 2400) { Debug.LogError("PRACTICE TIMEOUT"); EditorApplication.Exit(2); return; }
        if (!running)
        {
            if (SceneManager.GetActiveScene().name != "Practice") return;
            player = FindObjectOfType<PracticeMovement>();
            if (!player) return;
            attack = player.GetComponent<PracticeAttack>();
            target = FindObjectOfType<PracticeTarget>();
            body = player.transform.Find("Body");
            target.transform.position = player.transform.position + Vector3.right * 3;
            deadline = Time.fixedUnscaledTimeAsDouble;
            origin = double.PositiveInfinity;
            tick = startTick = endTick = flightFrame = 0;
            pressOffset = releaseOffset = 0;
            running = true;
        }

        body.localScale = new Vector3(.8f, Scale, 1);
        // Input System timestamps are unscaled real time. Pace real frames instead of using captureDeltaTime.
        deadline += 1d / Rate;
        double next = deadline - origin;
        if (!keyboardDone && next >= .020)
        {
            keyboardDone = true;
            bool moved = player.transform.position.x > startX;
            Debug.Log($"PRACTICE keyboard moved={moved}");
            if (!moved) ++failures;
        }
        if (Time.fixedUnscaledTimeAsDouble < origin + Release + (Flight ? .72 : .12))
        {
            while (Time.realtimeSinceStartupAsDouble + .003 < deadline) System.Threading.Thread.Sleep(1);
            while (Time.realtimeSinceStartupAsDouble < deadline) System.Threading.Thread.SpinWait(50);
            return;
        }

        int tier = attack.InputState.ReleasedChargeLevel;
        int held = startTick == 0 ? 0 : endTick - startTick;
        float hp = target.State.Health;
        bool ok = endTick > 0 && held == cases[index].held && tier == cases[index].tier &&
            (!Flight || (flightFrame == 8 && Mathf.Abs(hp - 482.5f) < .01f));
        if (!ok) ++failures;
        Debug.Log($"PRACTICE case={index} hz={Rate} y={Scale} press=20ms release={Release*1000:F0}ms " +
            $"received={pressOffset*1000:F1}/{releaseOffset*1000:F1}ms held={held} tier={tier} launch={flightFrame} hp={hp} ok={ok}");
        running = false;
        if (++index == cases.Length)
        {
            Debug.Log($"PRACTICE failures={failures}");
            EditorApplication.Exit(failures == 0 ? 0 : 1);
            return;
        }
        SceneManager.LoadScene("Practice");
    }
}
#endif
