using System;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    public class ButtonIconToggle : BaseField<bool>
    {
        private readonly Label _label;
        
        private Button _button;
        private VisualElement _icon;
        private Action _onClick;
        private Texture2D iconTexture;

        public ButtonIconToggle(string iconName) : base(null, null)
        {
            iconTexture = EditorGUIUtility.FindTexture(iconName);

            _button = new Button(OnClickEvent);
            _button.text = label;
            Add(_button);

            _icon = new VisualElement();
            _button.Add(_icon);
            
            RefreshStyles();
            // For some reason the simple ClickEvent did not work
            // this.AddManipulator(new Clickable());
        }

        private void OnClickEvent(EventBase obj)
        {
            ToggleValue();
        }

        public void SetButtonText(string text)
        {
            _button.text = text;
        }

        public void RegisterOnClickEvent(Action onClick)
        {
            _onClick = onClick;
        }
        
        private void OnClickEvent()
        {
            if (binding != null || bindingPath != null)
            {
                ToggleValue();
            }

            _onClick?.Invoke();
        }
        
        private void ToggleValue()
        {
            value = !value;
        }

        private void RefreshStyles()
        {
            style.SetMargin(0, -2, 2, 3);
            style.alignSelf = Align.Stretch;
            style.minHeight = 19;
            style.height = 19;
            
            _button.style.SetMargin(0, 1, 0, 1);
            _button.style.SetBorderColor(new Color(0.2f, 0.2f, 0.2f));
            _button.style.width = 23;
            _button.style.SetPadding(3, 3, 3, 3);

            _icon.style.width = Length.Percent(100);
            _icon.style.height = Length.Percent(100);
            _icon.style.backgroundImage = Background.FromTexture2D(iconTexture);
            _icon.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            _icon.style.opacity = value ? 1 : 0.5f;
        }
        
        public override void SetValueWithoutNotify(bool newValue)
        {
            base.SetValueWithoutNotify(newValue);
            RefreshStyles();
            // _label.style.backgroundColor = newValue ? Color.white : Color.red;
        }
    }
}