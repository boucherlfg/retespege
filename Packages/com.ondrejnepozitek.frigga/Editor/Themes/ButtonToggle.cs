using System;
using Frigga.Editor.UITKEditorAid.Utils;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    public class ButtonToggle : BaseField<bool>
    {
        private readonly Label _label;
        public Button Button { get; private set; }
        
        private Action _onClick;

        public ButtonToggle(string label) : base(label, null)
        {
            _label = this.Q<Label>(className: labelUssClassName);
            _label.style.display = DisplayStyle.None;

            Button = new Button(OnClickEvent);
            Button.text = label;
            Add(Button);
            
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
            Button.text = text;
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
            style.height = 19;
            
            Button.style.color = value ? Color.white : Color.gray;
            Button.style.SetMargin(0, 1, 0, 1);
            Button.style.SetBorderColor(new Color(0.2f, 0.2f, 0.2f));
        }
        
        public override void SetValueWithoutNotify(bool newValue)
        {
            base.SetValueWithoutNotify(newValue);
            RefreshStyles();
            // _label.style.backgroundColor = newValue ? Color.white : Color.red;
        }
    }
}