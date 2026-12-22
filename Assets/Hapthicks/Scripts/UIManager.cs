using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text.RegularExpressions;

namespace Hapthicks.Samples
{
    public class UIManager : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI _hapthickFileNameText;
        [SerializeField] private TextMeshProUGUI _selectedPredefinedText;
        [SerializeField] private TextMeshProUGUI _selectedUIKitText;
        [SerializeField] private TextMeshProUGUI _enteredFlatDurationText;
        [SerializeField] private TextMeshProUGUI _enteredFlatIntensityText;
        [SerializeField] private TextMeshProUGUI _enteredFlatSharpnessText;
        [SerializeField] private Button _playHapthickButton;
        [SerializeField] private Button _playPredefinedButton;
        [SerializeField] private Button _playFlatButton;
        [SerializeField] private Button _playSimpleTapButton;


        [Header("Hapthick Settings")]
        [SerializeField] private TextAsset _hapthickFile;

        [Header("Predefined / UIKit Settings")]
        [SerializeField] private AndroidPredefinedEffect _predefinedEffect;
        [SerializeField] private iOSPredefinedEffect _uiKitEffect;

        [Header("Flat Settings")]

        [SerializeField] private float _flatDuration;

        [SerializeField, Range(0f, 1f)]
        private float _flatIntensity;

        [SerializeField, Range(0f, 1f)]
        private float _flatSharpness; //iOS Only


        void Start()
        {
            // Initialize UI elements with default values
            UpdateHapthickFileName();
            UpdatePredefinedEffect();
            UpdateUIKitEffect();
            UpdateFlatSettings();

            // Add listeners to buttons
            _playHapthickButton.onClick.AddListener(PlayHapthick);
            _playPredefinedButton.onClick.AddListener(PlayPredefined);
            _playFlatButton.onClick.AddListener(PlayFlat);
            _playSimpleTapButton.onClick.AddListener(PlaySimpleTap);
        }

        private void UpdateHapthickFileName()
        {
            if (_hapthickFile != null)
            {
                _hapthickFileNameText.text = _hapthickFileNameText.text + _hapthickFile.name;
            }
            else
            {
                _hapthickFileNameText.text = "No Hapthick File Selected";
            }
        }

        private void UpdatePredefinedEffect()
        {
            _selectedPredefinedText.text = _selectedPredefinedText.text + Regex.Replace(_predefinedEffect.ToString(), "(\\B[A-Z])", " $1");
        }

        private void UpdateUIKitEffect()
        {
            _selectedUIKitText.text = _selectedUIKitText.text + Regex.Replace(_uiKitEffect.ToString(), "(\\B[A-Z])", " $1");
        }

        private void UpdateFlatSettings()
        {
            if (_flatDuration <= 0.1)
            {
                _flatDuration = 0.1f; // Ensure minimum duration
            }

            _enteredFlatDurationText.text = _enteredFlatDurationText.text + _flatDuration.ToString("F2");
            _enteredFlatIntensityText.text = _enteredFlatIntensityText.text + _flatIntensity.ToString("F2");
            _enteredFlatSharpnessText.text = _enteredFlatSharpnessText.text + _flatSharpness.ToString("F2");
        }

        private void PlayHapthick()
        {
            if (_hapthickFile != null)
            {
                HapthicksPlayer.PlayHapthick(_hapthickFile);
            }
            else
            {
                Debug.LogWarning("No Hapthick file selected.");
            }
        }

        private void PlayPredefined()
        {
            HapthicksPlayer.PlayPredefinedHaptic(_uiKitEffect, _predefinedEffect);
        }

        private void PlayFlat()
        {
            if (_flatDuration > 0 && _flatIntensity >= 0 && _flatSharpness >= 0)
            {
                HapthicksPlayer.PlayFlat(_flatDuration, _flatIntensity, _flatSharpness);
            }
            else
            {
                Debug.LogWarning("Invalid flat haptic settings.");
            }
        }

        private void PlaySimpleTap()
        {
            HapthicksPlayer.PlaySimpleTap(_flatIntensity, _flatSharpness);
        }
    }
}