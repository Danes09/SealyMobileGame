using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    [System.Serializable]
    public class DemoButtonObjectPair
    {
        public Button button;

        [Header("Related Objects")]
        [Tooltip("List of objects to activate/deactivate when this button is pressed.")]
        public List<GameObject> relatedObjects = new List<GameObject>();

        [Header("Legacy Support")]
        [Tooltip("Single object for backward compatibility — will be automatically added to relatedObjects.")]
        public GameObject relatedObject;

        [Header("Button Image Alpha")]
        [Tooltip("Image on the button whose alpha changes to indicate active/inactive state. " +
                 "Leave empty to auto-detect from the Button component.")]
        public Image buttonImage;

        [Tooltip("Alpha when related objects are ACTIVE (0 = invisible, 1 = fully opaque).")]
        [Range(0f, 1f)] public float activeAlpha = 1f;

        [Tooltip("Alpha when related objects are INACTIVE (0 = invisible, 1 = fully opaque).")]
        [Range(0f, 1f)] public float inactiveAlpha = 0.5f;
    }

    public class DemoButtonObjectManager : MonoBehaviour
    {
        [Header("Button and Object Pairs")]
        [SerializeField] private List<DemoButtonObjectPair> buttonObjectPairs = new List<DemoButtonObjectPair>();

        [Header("Default Active Object")]
        [SerializeField] private int defaultActiveIndex = 0;

        [Header("Multi-Activation Settings")]
        [Tooltip("When enabled, each button independently toggles its objects. " +
                 "Pressing an active button deactivates it.")]
        [SerializeField] private bool allowMultipleActive = false;

        [Tooltip("Maximum number of objects that can be active simultaneously. " +
                 "0 = unlimited. Only applies when Allow Multiple Active is enabled.")]
        [SerializeField] private int activeObjectLimit = 0;

        // Tracks activation order (oldest first) for FIFO eviction.
        private List<int> activeIndices = new List<int>();

        private void Start()
        {
            MigrateLegacyRelatedObjects();
            SetupButtonListeners();

            if (buttonObjectPairs.Count > 0
                && defaultActiveIndex >= 0
                && defaultActiveIndex < buttonObjectPairs.Count)
            {
                HandleButtonPress(defaultActiveIndex);
            }
        }

        private void MigrateLegacyRelatedObjects()
        {
            foreach (DemoButtonObjectPair pair in buttonObjectPairs)
            {
                if (pair.relatedObject != null && !pair.relatedObjects.Contains(pair.relatedObject))
                    pair.relatedObjects.Add(pair.relatedObject);
            }
        }

        private void SetupButtonListeners()
        {
            for (int i = 0; i < buttonObjectPairs.Count; i++)
            {
                if (buttonObjectPairs[i].button != null)
                {
                    int index = i;
                    buttonObjectPairs[i].button.onClick.AddListener(() => HandleButtonPress(index));
                }
            }
        }

        /// <summary>
        /// Routes a button press to single or multi-activation logic based on allowMultipleActive.
        /// </summary>
        private void HandleButtonPress(int index)
        {
            if (allowMultipleActive)
                ToggleObject(index);
            else
                ActivateObject(index);
        }

        /// <summary>
        /// Toggles the objects at the given index. If already active, deactivates them.
        /// If not active and the limit is reached, evicts the oldest active entry first.
        /// Only used when allowMultipleActive is true.
        /// </summary>
        private void ToggleObject(int index)
        {
            if (index < 0 || index >= buttonObjectPairs.Count)
            {
                Debug.LogWarning($"[DemoButtonObjectManager] Index {index} is out of range.");
                return;
            }

            if (activeIndices.Contains(index))
            {
                SetObjectsActive(index, false);
                activeIndices.Remove(index);
            }
            else
            {
                if (activeObjectLimit > 0 && activeIndices.Count >= activeObjectLimit)
                {
                    int oldestIndex = activeIndices[0];
                    SetObjectsActive(oldestIndex, false);
                    activeIndices.RemoveAt(0);
                }

                SetObjectsActive(index, true);
                activeIndices.Add(index);
            }
        }

        /// <summary>
        /// Deactivates all objects and activates only those at the given index.
        /// Used when allowMultipleActive is false (single-active behaviour).
        /// </summary>
        public void ActivateObject(int index)
        {
            if (index < 0 || index >= buttonObjectPairs.Count)
            {
                Debug.LogWarning($"[DemoButtonObjectManager] Index {index} is out of range.");
                return;
            }

            for (int i = 0; i < buttonObjectPairs.Count; i++)
                SetObjectsActive(i, false);

            activeIndices.Clear();

            SetObjectsActive(index, true);
            activeIndices.Add(index);
        }

        /// <summary>
        /// Activates or deactivates all related objects for the given pair index
        /// and updates the button image alpha to reflect the new state.
        /// </summary>
        private void SetObjectsActive(int index, bool isActive)
        {
            foreach (GameObject obj in buttonObjectPairs[index].relatedObjects)
            {
                if (obj != null)
                    obj.SetActive(isActive);
            }

            // Legacy single-object support.
            if (buttonObjectPairs[index].relatedObject != null)
                buttonObjectPairs[index].relatedObject.SetActive(isActive);

            ApplyButtonAlpha(buttonObjectPairs[index], isActive);
        }

        /// <summary>
        /// Applies activeAlpha or inactiveAlpha to the pair's button image.
        /// Auto-detects the Image from the Button component if none is assigned.
        /// </summary>
        private void ApplyButtonAlpha(DemoButtonObjectPair pair, bool isActive)
        {
            if (pair.button == null) return;

            Image targetImage = pair.buttonImage != null
                ? pair.buttonImage
                : pair.button.GetComponent<Image>();

            if (targetImage == null) return;

            Color color = targetImage.color;
            color.a = isActive ? pair.activeAlpha : pair.inactiveAlpha;
            targetImage.color = color;
        }

        /// <summary>
        /// Adds a new button-object pair with a single related object.
        /// </summary>
        public void AddButtonObjectPair(Button button, GameObject relatedObject)
        {
            var newPair = new DemoButtonObjectPair { button = button };

            if (relatedObject != null)
                newPair.relatedObjects.Add(relatedObject);

            buttonObjectPairs.Add(newPair);
            SetupButtonListeners();
        }

        /// <summary>
        /// Adds a new button-object pair with a list of related objects.
        /// </summary>
        public void AddButtonObjectPair(Button button, List<GameObject> relatedObjects)
        {
            var newPair = new DemoButtonObjectPair
            {
                button         = button,
                relatedObjects = new List<GameObject>(relatedObjects)
            };

            buttonObjectPairs.Add(newPair);
            SetupButtonListeners();
        }

        /// <summary>
        /// Adds a related object to an existing button pair.
        /// </summary>
        public void AddRelatedObject(int buttonIndex, GameObject newObject)
        {
            if (buttonIndex >= 0 && buttonIndex < buttonObjectPairs.Count && newObject != null)
            {
                if (!buttonObjectPairs[buttonIndex].relatedObjects.Contains(newObject))
                    buttonObjectPairs[buttonIndex].relatedObjects.Add(newObject);
            }
        }

        /// <summary>
        /// Removes a related object from an existing button pair.
        /// </summary>
        public void RemoveRelatedObject(int buttonIndex, GameObject objectToRemove)
        {
            if (buttonIndex >= 0 && buttonIndex < buttonObjectPairs.Count && objectToRemove != null)
                buttonObjectPairs[buttonIndex].relatedObjects.Remove(objectToRemove);
        }

        /// <summary>
        /// Removes a button-object pair by index.
        /// </summary>
        public void RemoveButtonObjectPair(int index)
        {
            if (index >= 0 && index < buttonObjectPairs.Count)
            {
                activeIndices.Remove(index);
                buttonObjectPairs.RemoveAt(index);
            }
        }

        /// <summary>
        /// Finds the first pair containing an object with the given name and activates it.
        /// </summary>
        public void ActivateObjectByName(string objectName)
        {
            for (int i = 0; i < buttonObjectPairs.Count; i++)
            {
                foreach (GameObject obj in buttonObjectPairs[i].relatedObjects)
                {
                    if (obj != null && obj.name == objectName)
                    {
                        HandleButtonPress(i);
                        return;
                    }
                }

                if (buttonObjectPairs[i].relatedObject != null &&
                    buttonObjectPairs[i].relatedObject.name == objectName)
                {
                    HandleButtonPress(i);
                    return;
                }
            }

            Debug.LogWarning($"[DemoButtonObjectManager] No object named '{objectName}' found.");
        }

        /// <summary>
        /// Returns a copy of the related objects list for the given button index.
        /// </summary>
        public List<GameObject> GetRelatedObjects(int buttonIndex)
        {
            if (buttonIndex >= 0 && buttonIndex < buttonObjectPairs.Count)
                return new List<GameObject>(buttonObjectPairs[buttonIndex].relatedObjects);

            return new List<GameObject>();
        }

        /// <summary>
        /// Directly sets the active state of all related objects for a button index.
        /// </summary>
        public void SetActiveStateForRelatedObjects(int buttonIndex, bool isActive)
        {
            if (buttonIndex >= 0 && buttonIndex < buttonObjectPairs.Count)
                SetObjectsActive(buttonIndex, isActive);
        }

        private void OnDestroy()
        {
            foreach (DemoButtonObjectPair pair in buttonObjectPairs)
            {
                if (pair.button != null)
                    pair.button.onClick.RemoveAllListeners();
            }
        }
    }
}
