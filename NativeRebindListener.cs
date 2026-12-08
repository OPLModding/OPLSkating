using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OPLSkating;

public class NativeRebindListener : MonoBehaviour
{
    private static NativeRebindListener _instance;

    private Action<string> _onComplete;

    private bool _isListening;

    private bool _isRecording;

    private List<InputControl> _pressedControls = new List<InputControl>();

    public static void Cancel()
    {
        if (_instance == null) return;
        _instance._isListening = false;
        _instance._onComplete = null;
        UnityEngine.Object.Destroy(_instance.gameObject);
        _instance = null;
    }

    public static void StartRebind(Action<string> onComplete)
    {
        if (_instance == null)
        {
            GameObject gameObject = new GameObject("OPLSkating_RebindListener");
            UnityEngine.Object.DontDestroyOnLoad(gameObject);
            _instance = gameObject.AddComponent<NativeRebindListener>();
        }
        _instance._onComplete = onComplete;
        _instance._isListening = true;
        _instance._isRecording = false;
        _instance._pressedControls.Clear();
    }

    private void Update()
    {
        if (!_isListening)
        {
            return;
        }
        bool flag = false;
        List<InputControl> list = new List<InputControl>();
        if (Keyboard.current != null)
        {
            foreach (KeyControl allKey in Keyboard.current.allKeys)
            {
                if (allKey.isPressed)
                {
                    list.Add(allKey);
                }
                if (allKey.wasReleasedThisFrame)
                {
                    list.Add(allKey);
                    flag = true;
                }
            }
        }
        if (Mouse.current != null)
        {
            ButtonControl[] array = new ButtonControl[5]
            {
                Mouse.current.leftButton,
                Mouse.current.rightButton,
                Mouse.current.middleButton,
                Mouse.current.forwardButton,
                Mouse.current.backButton
            };
            ButtonControl[] array2 = array;
            foreach (ButtonControl buttonControl in array2)
            {
                if (buttonControl.isPressed)
                {
                    list.Add(buttonControl);
                }
                if (buttonControl.wasReleasedThisFrame)
                {
                    list.Add(buttonControl);
                    flag = true;
                }
            }
        }
        if (list.Count > 0)
        {
            _isRecording = true;
            foreach (InputControl item in list)
            {
                if (!_pressedControls.Contains(item))
                {
                    _pressedControls.Add(item);
                }
            }
        }
        if (!(_isRecording && flag))
        {
            return;
        }
        if (_pressedControls.Any((InputControl c) => c is KeyControl keyControl && keyControl.keyCode == Key.Escape))
        {
            FinishRebind("");
            return;
        }
        string path = string.Join(" + ", _pressedControls.Select((InputControl c) => c.path));
        FinishRebind(path);
    }

    private void FinishRebind(string path)
    {
        _isListening = false;
        _onComplete?.Invoke(path);
        UnityEngine.Object.Destroy(base.gameObject);
        _instance = null;
    }
}
