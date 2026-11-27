using System.Collections;
using System.Diagnostics;
using TMPro;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Frigga.Examples
{
    public class FriggaGameManager : MonoBehaviour
    {
        // TODO: should the whole game manager be a singleton?
        public static bool IsNavMeshReady { get; protected set; }

        public GeneratorBase Generator;
        public Canvas LoadingScreen;
        public TextMeshProUGUI StatusText;
        public TextMeshProUGUI StopwatchText;
        
        private bool _isGenerating;
        private Stopwatch _stopwatch;

        private void Awake()
        {
            StartCoroutine(StartGenerate());
        }

        private void Update()
        {
            // Update stopwatch text inside the Update loop
            if (_isGenerating && StopwatchText)
            {
                StopwatchText.text = _stopwatch.Elapsed.ToString();
            }
        }

        protected virtual IEnumerator StartGenerate()
        {
            // Check that GenerateOn is set to Manually
            if (Generator.GenerateOn != GenerateOn.Manually)
            {
                Debug.LogError("GenerateOn should be set to 'Manually' when a generator is called from a script.");
                yield break;
            }

            // Init variables and loading screen UI
            // This is all optional, use whatever you actually need
            _isGenerating = true;
            _stopwatch = new Stopwatch();
            _stopwatch.Start();
            IsNavMeshReady = false;
            if (LoadingScreen) LoadingScreen.gameObject.SetActive(true);
            if (StatusText) StatusText.text = "Generating level...";
            yield return null;
            
            // Generate the level asynchronously and get the result
            var generatorEnumerator = Generator.StartGenerate();
            yield return generatorEnumerator;
            var result = generatorEnumerator.Result;

            yield return OnLevelGenerated(result);

            // Hide loading screen
            if (LoadingScreen) LoadingScreen.gameObject.SetActive(false);
            _isGenerating = false;
        }

        protected virtual IEnumerator OnLevelGenerated(GeneratorResult result)
        {
            yield break;
        }
    }
}