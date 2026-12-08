using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace OPLSkating;

public sealed class UIBootstrapper : MonoBehaviour
{
    private float timer;
    private static readonly FieldInfo MainSettings = AccessTools.Field(typeof(UIMainMenu), "settingsButton");
    private static readonly FieldInfo PauseSettings = AccessTools.Field(typeof(UIPauseMenu), "settingsButton");

    private void Update()
    {
        if (!Plugin.IsEnabled) return;
        timer += Time.unscaledDeltaTime;
        if (timer < 0.5f) return;
        timer = 0f;
        TryInject(Object.FindAnyObjectByType<UIMainMenu>(), MainSettings);
        TryInject(Object.FindAnyObjectByType<UIPauseMenu>(), PauseSettings);
    }

    private static void TryInject(object menu, FieldInfo field)
    {
        if (menu == null || field == null) return;
        if (field.GetValue(menu) is Button button && button.parent != null &&
            button.parent.Q("OPLSkatingMenuBtn") == null)
        {
            VisualElement root = button.panel?.visualTree;
            if (root != null) CompSkatingUI.InjectMenuButton(button, root);
        }
    }
}
