using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OPLSkating;

public static class CompSkatingUI
{
    private static VisualElement _rootContainer;
    private static readonly System.Collections.Generic.List<Button> MenuButtons = new System.Collections.Generic.List<Button>();

    public static void Shutdown()
    {
        _rootContainer?.RemoveFromHierarchy();
        _rootContainer = null;
        _activeTabBtn = null;
        foreach (Button button in MenuButtons) button.RemoveFromHierarchy();
        MenuButtons.Clear();
    }


    private static Button _activeTabBtn;

    private static VisualElement _keybindsContent;

    private static VisualElement _aboutContent;

    private static readonly Color Color_Background = new Color(0.08f, 0.08f, 0.1f, 0.98f);

    private static readonly Color Color_Panel = new Color(0.14f, 0.14f, 0.16f, 1f);

    private static readonly Color Color_TabActive = Color_Panel;

    private static readonly Color Color_TabInactive = new Color(0.1f, 0.1f, 0.12f, 1f);

    private static readonly Color Color_Border = new Color(0.25f, 0.25f, 0.28f, 1f);

    private static readonly Color Color_Row = new Color(0.18f, 0.18f, 0.2f, 1f);

    private static readonly Color Color_RowHover = new Color(0.22f, 0.22f, 0.25f, 1f);

    public static void InjectMenuButton(Button settingsBtn, VisualElement root)
    {
        if (settingsBtn == null || settingsBtn.parent == null || settingsBtn.parent.Q("OPLSkatingMenuBtn") != null)
        {
            return;
        }
        Button modBtn = new Button();
        modBtn.name = "OPLSkatingMenuBtn";
        MenuButtons.Add(modBtn);
        modBtn.text = "OPL SKATING";
        foreach (string @class in settingsBtn.GetClasses())
        {
            modBtn.AddToClassList(@class);
        }
        modBtn.style.backgroundColor = new StyleColor(new Color(0.25f, 0.25f, 0.25f, 1f));
        modBtn.style.color = Color.white;
        modBtn.style.unityTextAlign = TextAnchor.MiddleLeft;
        modBtn.style.width = settingsBtn.style.width;
        modBtn.style.minWidth = settingsBtn.style.minWidth;
        modBtn.style.maxWidth = settingsBtn.style.maxWidth;
        modBtn.style.height = settingsBtn.style.height;
        modBtn.style.paddingLeft = 15f;
        modBtn.RegisterCallback<MouseEnterEvent>(delegate
        {
            modBtn.style.backgroundColor = Color.white;
            modBtn.style.color = Color.black;
        });
        modBtn.RegisterCallback<MouseLeaveEvent>(delegate
        {
            modBtn.style.backgroundColor = new StyleColor(new Color(0.25f, 0.25f, 0.25f, 1f));
            modBtn.style.color = Color.white;
        });
        modBtn.clicked += delegate
        {
            Show(root);
        };
        settingsBtn.parent.Insert(settingsBtn.parent.IndexOf(settingsBtn) + 1, modBtn);
    }

    public static void Show(VisualElement documentRoot)
    {
        if (_rootContainer == null)
        {
            CreateUI();
        }
        if (_rootContainer.parent != documentRoot)
        {
            _rootContainer.parent?.Remove(_rootContainer);
            documentRoot.Add(_rootContainer);
        }
        _rootContainer.style.display = DisplayStyle.Flex;
        SwitchToTab(_activeTabBtn);
        Button button = documentRoot.Q<Button>("SettingsButton");
        if (button != null && button.resolvedStyle != null)
        {
            FontDefinition fontDef = button.resolvedStyle.unityFontDefinition;
            Font font = button.resolvedStyle.unityFont;
            _rootContainer.Query<TextElement>().ForEach(delegate (TextElement t)
            {
                t.style.unityFontDefinition = fontDef;
                t.style.unityFont = font;
            });
        }
    }

    private static void SetBorderRadius(VisualElement el, float radius)
    {
        el.style.borderTopLeftRadius = radius;
        el.style.borderTopRightRadius = radius;
        el.style.borderBottomLeftRadius = radius;
        el.style.borderBottomRightRadius = radius;
    }

    private static void CreateUI()
    {
        _rootContainer = new VisualElement
        {
            name = "OPLSkatingMenuRoot"
        };
        _rootContainer.style.position = Position.Absolute;
        _rootContainer.style.top = 0f;
        _rootContainer.style.bottom = 0f;
        _rootContainer.style.left = 0f;
        _rootContainer.style.right = 0f;
        _rootContainer.style.backgroundColor = new StyleColor(Color_Background);
        _rootContainer.style.alignItems = Align.Center;
        _rootContainer.style.justifyContent = Justify.Center;
        VisualElement visualElement = new VisualElement();
        visualElement.style.width = new StyleLength(new Length(40f, LengthUnit.Percent));
        visualElement.style.alignItems = Align.Center;
        Label label = new Label("OPL SKATING");
        label.style.fontSize = 24f;
        label.style.color = Color.white;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.marginBottom = 20f;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        visualElement.Add(label);
        VisualElement visualElement2 = new VisualElement();
        visualElement2.style.flexDirection = FlexDirection.Row;
        visualElement2.style.width = new StyleLength(new Length(100f, LengthUnit.Percent));
        visualElement2.style.justifyContent = Justify.FlexStart;
        visualElement2.style.paddingLeft = 10f;
        Button bindsTabBtn = CreateTabButton("KEYBINDS", isActive: true);
        Button aboutTabBtn = CreateTabButton("ABOUT", isActive: false);
        bindsTabBtn.clicked += delegate
        {
            SwitchToTab(bindsTabBtn);
        };
        aboutTabBtn.clicked += delegate
        {
            SwitchToTab(aboutTabBtn);
        };
        visualElement2.Add(bindsTabBtn);
        visualElement2.Add(aboutTabBtn);
        visualElement.Add(visualElement2);
        _activeTabBtn = bindsTabBtn;
        VisualElement visualElement3 = new VisualElement();
        visualElement3.style.width = new StyleLength(new Length(100f, LengthUnit.Percent));
        visualElement3.style.backgroundColor = new StyleColor(Color_Panel);
        visualElement3.style.paddingTop = 25f;
        visualElement3.style.paddingBottom = 25f;
        visualElement3.style.paddingLeft = 30f;
        visualElement3.style.paddingRight = 30f;
        visualElement3.style.borderTopWidth = 2f;
        visualElement3.style.borderBottomWidth = 2f;
        visualElement3.style.borderLeftWidth = 2f;
        visualElement3.style.borderRightWidth = 2f;
        visualElement3.style.borderTopColor = new StyleColor(Color_Border);
        visualElement3.style.borderBottomColor = new StyleColor(Color_Border);
        visualElement3.style.borderLeftColor = new StyleColor(Color_Border);
        visualElement3.style.borderRightColor = new StyleColor(Color_Border);
        visualElement3.style.borderBottomLeftRadius = 10f;
        visualElement3.style.borderBottomRightRadius = 10f;
        _keybindsContent = new VisualElement();
        _keybindsContent.Add(CreateBindRow("CARVE", Plugin.CarveBind, delegate (string b)
        {
            Plugin.CarveBind = b;
            PlayerPrefs.SetString("OPLSkating_CarveBind", b);
        }));
        _keybindsContent.Add(CreateBindRow("LEFT LATERAL SKATE", Plugin.LeftBind, delegate (string b)
        {
            Plugin.LeftBind = b;
            PlayerPrefs.SetString("OPLSkating_LeftBind", b);
        }));
        _keybindsContent.Add(CreateBindRow("RIGHT LATERAL SKATE", Plugin.RightBind, delegate (string b)
        {
            Plugin.RightBind = b;
            PlayerPrefs.SetString("OPLSkating_RightBind", b);
        }));
        visualElement3.Add(_keybindsContent);
        _aboutContent = new VisualElement();
        _aboutContent.style.display = DisplayStyle.None;
        Label label2 = new Label("OPLSkating - Competitive Skating v1041 physics, updated for Puck.\n\nThis mod provides an enhanced, momentum-based physics model designed strictly for Skaters. (Goalies remain on vanilla physics).\n\n• Momentum Preservation: Speed is carried authentically through turns. Precise 'carving' is required to maintain maximum velocity.\n• Split Lateral System: Forward lateral bursts are highly explosive for attacking play. Backward lateral speed is controlled for strategic containment.\n• Isolated Anti-Exploit: Re-tuned collision meshes prevent skaters from artificially bouncing off walls or hooking opponents.\n• Combo Keybinds: Actions can be bound to key combinations (e.g., L-SHIFT + C).\n\nHOW TO USE COMBO BINDS:\nClick the desired bind button. Hold down all the keys/mouse buttons you wish to combine. To lock in the binding, simply release the keys simultaneously.");
        label2.style.whiteSpace = WhiteSpace.Normal;
        label2.style.color = new StyleColor(new Color(0.9f, 0.9f, 0.9f, 1f));
        label2.style.fontSize = 14f;
        label2.style.unityTextAlign = TextAnchor.UpperLeft;
        _aboutContent.Add(label2);
        visualElement3.Add(_aboutContent);
        visualElement.Add(visualElement3);
        Button closeBtn = new Button
        {
            text = "BACK"
        };
        closeBtn.style.marginTop = 25f;
        closeBtn.style.width = new StyleLength(new Length(60f, LengthUnit.Percent));
        closeBtn.style.height = 45f;
        closeBtn.style.fontSize = 18f;
        closeBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        closeBtn.style.color = Color.white;
        closeBtn.style.backgroundColor = new StyleColor(Color_Row);
        closeBtn.style.borderTopColor = new StyleColor(Color_Border);
        closeBtn.style.borderTopWidth = 1f;
        closeBtn.style.borderBottomColor = new StyleColor(Color_Border);
        closeBtn.style.borderBottomWidth = 1f;
        closeBtn.style.borderLeftColor = new StyleColor(Color_Border);
        closeBtn.style.borderLeftWidth = 1f;
        closeBtn.style.borderRightColor = new StyleColor(Color_Border);
        closeBtn.style.borderRightWidth = 1f;
        closeBtn.style.unityTextAlign = TextAnchor.MiddleCenter;
        SetBorderRadius(closeBtn, 8f);
        closeBtn.RegisterCallback<MouseEnterEvent>(delegate
        {
            closeBtn.style.backgroundColor = Color.white;
            closeBtn.style.color = Color.black;
        });
        closeBtn.RegisterCallback<MouseLeaveEvent>(delegate
        {
            closeBtn.style.backgroundColor = new StyleColor(Color_Row);
            closeBtn.style.color = Color.white;
        });
        closeBtn.clicked += delegate
        {
            _rootContainer.style.display = DisplayStyle.None;
            PlayerPrefs.Save();
            Plugin.RefreshBindings();
        };
        visualElement.Add(closeBtn);
        Label label3 = new Label("OPLSkating v" + Plugin.ModVersion);
        label3.style.position = Position.Absolute;
        label3.style.bottom = 10f;
        label3.style.right = 15f;
        label3.style.fontSize = 12f;
        label3.style.color = new StyleColor(new Color(0.5f, 0.5f, 0.5f, 1f));
        label3.style.unityFontStyleAndWeight = FontStyle.Bold;
        visualElement.Add(label3);
        _rootContainer.Add(visualElement);
    }

    private static Button CreateTabButton(string text, bool isActive)
    {
        Button button = new Button
        {
            text = text
        };
        button.style.width = 130f;
        button.style.height = 35f;
        button.style.fontSize = 14f;
        button.style.unityFontStyleAndWeight = FontStyle.Bold;
        button.style.unityTextAlign = TextAnchor.MiddleCenter;
        button.style.marginTop = 0f;
        button.style.marginBottom = -2f;
        button.style.marginLeft = 0f;
        button.style.marginRight = 2f;
        button.style.paddingTop = 0f;
        button.style.paddingBottom = 0f;
        button.style.borderTopWidth = 2f;
        button.style.borderLeftWidth = 2f;
        button.style.borderRightWidth = 2f;
        button.style.borderBottomWidth = 0f;
        button.style.borderTopColor = new StyleColor(Color_Border);
        button.style.borderLeftColor = new StyleColor(Color_Border);
        button.style.borderRightColor = new StyleColor(Color_Border);
        button.style.borderTopLeftRadius = 8f;
        button.style.borderTopRightRadius = 8f;
        ApplyTabStyle(button, isActive);
        return button;
    }

    private static void ApplyTabStyle(Button btn, bool isActive)
    {
        if (isActive)
        {
            btn.style.backgroundColor = new StyleColor(Color_TabActive);
            btn.style.color = Color.white;
        }
        else
        {
            btn.style.backgroundColor = new StyleColor(Color_TabInactive);
            btn.style.color = new StyleColor(new Color(0.7f, 0.7f, 0.7f, 1f));
        }
    }

    private static void SwitchToTab(Button clickedTab)
    {
        if (_activeTabBtn != clickedTab || !(_rootContainer.style.display == DisplayStyle.Flex))
        {
            ApplyTabStyle(_activeTabBtn, isActive: false);
            ApplyTabStyle(clickedTab, isActive: true);
            _activeTabBtn = clickedTab;
            if (clickedTab.text == "KEYBINDS")
            {
                _keybindsContent.style.display = DisplayStyle.Flex;
                _aboutContent.style.display = DisplayStyle.None;
            }
            else
            {
                _keybindsContent.style.display = DisplayStyle.None;
                _aboutContent.style.display = DisplayStyle.Flex;
            }
        }
    }

    private static VisualElement CreateBindRow(string actionName, string currentPath, Action<string> onBindSaved)
    {
        VisualElement row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.justifyContent = Justify.SpaceBetween;
        row.style.alignItems = Align.Center;
        row.style.marginTop = 4f;
        row.style.marginBottom = 4f;
        row.style.backgroundColor = new StyleColor(Color_Row);
        row.style.paddingTop = 10f;
        row.style.paddingBottom = 10f;
        row.style.paddingLeft = 15f;
        row.style.paddingRight = 15f;
        SetBorderRadius(row, 6f);
        row.style.borderTopWidth = 1f;
        row.style.borderTopColor = new StyleColor(new Color(0.2f, 0.2f, 0.22f, 1f));
        row.RegisterCallback<MouseEnterEvent>(delegate
        {
            row.style.backgroundColor = new StyleColor(Color_RowHover);
        });
        row.RegisterCallback<MouseLeaveEvent>(delegate
        {
            row.style.backgroundColor = new StyleColor(Color_Row);
        });
        Label label = new Label(actionName);
        label.style.fontSize = 15f;
        label.style.color = Color.white;
        label.style.unityTextAlign = TextAnchor.MiddleLeft;
        Button bindBtn = new Button();
        bindBtn.text = FormatPath(currentPath);
        bindBtn.style.width = 190f;
        bindBtn.style.height = 34f;
        bindBtn.style.fontSize = 14f;
        bindBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        bindBtn.style.color = Color.white;
        bindBtn.style.backgroundColor = new StyleColor(new Color(0.25f, 0.25f, 0.28f, 1f));
        bindBtn.style.unityTextAlign = TextAnchor.MiddleCenter;
        SetBorderRadius(bindBtn, 5f);
        bindBtn.style.borderTopWidth = 1f;
        bindBtn.style.borderTopColor = new StyleColor(Color_Border);
        bindBtn.style.borderBottomWidth = 1f;
        bindBtn.style.borderBottomColor = new StyleColor(Color_Border);
        bindBtn.style.borderLeftWidth = 1f;
        bindBtn.style.borderLeftColor = new StyleColor(Color_Border);
        bindBtn.style.borderRightWidth = 1f;
        bindBtn.style.borderRightColor = new StyleColor(Color_Border);
        bindBtn.RegisterCallback<MouseEnterEvent>(delegate
        {
            bindBtn.style.backgroundColor = Color.white;
            bindBtn.style.color = Color.black;
        });
        bindBtn.RegisterCallback<MouseLeaveEvent>(delegate
        {
            ApplyBindButtonStyle(bindBtn, isRecording: false);
        });
        bindBtn.clicked += delegate
        {
            bindBtn.text = "PRESS COMBO...";
            ApplyBindButtonStyle(bindBtn, isRecording: true);
            NativeRebindListener.StartRebind(delegate (string newPath)
            {
                bindBtn.text = FormatPath(newPath);
                ApplyBindButtonStyle(bindBtn, isRecording: false);
                onBindSaved?.Invoke(newPath);
            });
        };
        row.Add(label);
        row.Add(bindBtn);
        return row;
    }

    private static void ApplyBindButtonStyle(Button btn, bool isRecording)
    {
        if (isRecording)
        {
            btn.style.backgroundColor = new StyleColor(new Color(0.7f, 0.2f, 0.2f, 1f));
            btn.style.color = Color.white;
        }
        else
        {
            btn.style.backgroundColor = new StyleColor(new Color(0.25f, 0.25f, 0.28f, 1f));
            btn.style.color = Color.white;
        }
    }

    private static string FormatPath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return "NONE";
        }
        string[] array = path.Split(new string[1] { " + " }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < array.Length; i++)
        {
            string text = System.Linq.Enumerable.Last(array[i].Split('/')).ToUpperInvariant();
            switch (text)
            {
                case "LEFTBUTTON":
                    text = "L-CLICK";
                    break;
                case "RIGHTBUTTON":
                    text = "R-CLICK";
                    break;
                case "MIDDLEBUTTON":
                    text = "M-CLICK";
                    break;
                case "FORWARDBUTTON":
                    text = "MOUSE 4";
                    break;
                case "BACKBUTTON":
                    text = "MOUSE 5";
                    break;
            }
            array[i] = text.Trim();
        }
        return string.Join(" + ", array);
    }
}
