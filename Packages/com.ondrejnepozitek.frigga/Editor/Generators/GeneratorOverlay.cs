using System;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Frigga.Editor
{
    [Overlay(typeof(SceneView), "Frigga Generator", true)]
    public class GeneratorOverlay : Overlay
    {
        private Label _themeRefreshLabel;
        private GeneratorBase _generator;
        private TimeSpan? _themeRefreshTime;
        private bool _isRefreshingTheme;
        private bool _multipleInstancesFound;

        public override VisualElement CreatePanelContent()
        {
            var container = new VisualElement();
            container.style.width = 170;

            _generator = GetGenerator();
            container.Add(CreateContent());

            container.schedule.Execute(() =>
            {
                var generator = GetGenerator();
                if (generator != _generator || !generator)
                {
                    _generator = generator;
                    container.Clear();
                    container.Add(CreateContent());
                }
            }).Every(100);

            return container;
        }

        private GeneratorBase GetGenerator()
        {
            return GeneratorEditorUtils.FindComponent<GeneratorBase>(out _multipleInstancesFound);
        }

        private VisualElement CreateContent()
        {
            if (_generator == null)
            {
                if (_multipleInstancesFound)
                {
                    return new Label("Multiple generators found in the scene, please select a game object with the desired generator") {
                        style = {
                            whiteSpace = WhiteSpace.Normal,
                        }
                    };
                }
                else
                {
                    return new Label("No active generator found in the scene")
                    {
                        style = {
                            whiteSpace = WhiteSpace.Normal,
                        }
                    };
                }

            }

            var container = new VisualElement();
            container.style.width = 170;
            
            // Show which generator is selected
            var selectedLabel = new Label($"Target: {_generator.gameObject.name}");
            container.Add(selectedLabel);

            _themeRefreshLabel = new Label();
            _themeRefreshLabel.tooltip = "Whether automatic theme refresh is enabled and how long does it take to apply the theme";
            container.Add(_themeRefreshLabel);
            container.schedule.Execute(UpdateThemeRefresh).Every(1000);

            var generateButton = new Button();
            container.Add(generateButton);
            generateButton.text = "Generate";
            generateButton.clicked += () =>
            {
                _generator = GetGenerator();
                GeneratorEditorUtils.RunGeneratorCoroutine(_generator, false);
            };

            var generateAnimatedButton = new Button();
            container.Add(generateAnimatedButton);
            generateAnimatedButton.text = "Generate animated";
            generateAnimatedButton.clicked += () =>
            {
                _generator = GetGenerator();
                GeneratorEditorUtils.RunGeneratorCoroutine(_generator, true);
            };

            _generator.OnThemeRefresh -= OnThemeRefresh;
            _generator.OnThemeRefreshed -= OnThemeRefreshed;
            _generator.OnThemeRefresh += OnThemeRefresh;
            _generator.OnThemeRefreshed += OnThemeRefreshed;

            return container;
        }

        private void OnThemeRefreshed(TimeSpan timeSpan)
        {
            _themeRefreshTime = timeSpan;
            _isRefreshingTheme = false;
            UpdateThemeRefresh();
        }

        private void OnThemeRefresh()
        {
            _isRefreshingTheme = true;
            UpdateThemeRefresh();
        }

        private void UpdateThemeRefresh()
        {
            if (!_generator)
            {
                return;
            }

            var autoRefresh = _generator.AutoRefreshRegistered ? "on" : "off";
            var refreshTime = _themeRefreshTime != null ? $"({_themeRefreshTime.Value.Milliseconds / 1000d:F2}s)" : "";
            refreshTime = _isRefreshingTheme ? "(...)" : refreshTime;

            _themeRefreshLabel.text = $"Theme refresh: {autoRefresh} {refreshTime}";
        }
    }
}