using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
#if UNITY_EDITOR
using TMPro;
using UnityEditor;
#endif

namespace Dakgg.UI
{
    public class UIButton : Selectable, IPointerClickHandler
    {
        private const float LongPressStartTime = 0.5f;

        /// <summary>
        /// Sound hook. Assign to route button sounds to your own audio system.
        /// Arguments: clip, pitch. A null clip means "play the default click sound".
        /// </summary>
        public static Action<AudioClip, float> PlaySound;

        public delegate void ButtonClickedHandler();
        public delegate void ButtonDownUpHandler(bool isDown);

        [FormerlySerializedAs("m_SpecialColorIntensity")]
        [SerializeField, Range(0, 1f)] private float _specialColorIntensity;
        [FormerlySerializedAs("m_TargetGraphics")]
        [SerializeField] private List<TargetGraphic> _targetGraphics;
        [FormerlySerializedAs("m_ButtonSoundClip")]
        [SerializeField] private AudioClip _buttonSoundClip;
        [FormerlySerializedAs("m_PlayDefaultSoundIfEmpty")]
        [SerializeField] private bool _playDefaultSoundIfEmpty = true;
        [FormerlySerializedAs("m_IsClickSound")]
        [SerializeField] private bool _isClickSound = true;
        [FormerlySerializedAs("m_UseLongPress")]
        [SerializeField] private bool _useLongPress;

        private ButtonClickedHandler _buttonClicked;
        private ButtonDownUpHandler _buttonDownUp;
        private ButtonClickedHandler _buttonLongPressed;
        private Coroutine _longPressCoroutine;

        public float SpecialColorIntensity
        {
            get => _specialColorIntensity;
            set
            {
                _specialColorIntensity = value;
                DoStateTransition(currentSelectionState, true);
            }
        }

        public void AddButtonEvent(ButtonClickedHandler handler, bool allowMultiple = false)
        {
            if (!allowMultiple && RemoveExisting(ref _buttonClicked, handler))
            {
                Debug.LogWarning("Button registration occurred more than once");
            }

            _buttonClicked += handler;
        }

        public void AddButtonUpDownEvent(ButtonDownUpHandler handler, bool allowMultiple = false)
        {
            if (!allowMultiple && RemoveExisting(ref _buttonDownUp, handler))
            {
                Debug.LogWarning("Button registration occurred more than once");
            }

            _buttonDownUp += handler;
        }

        public void AddButtonLongPressEvent(ButtonClickedHandler handler, bool allowMultiple = false)
        {
            if (!allowMultiple && RemoveExisting(ref _buttonLongPressed, handler))
            {
                Debug.LogWarning("Button registration occurred more than once");
            }

            _buttonLongPressed += handler;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!IsInteractable()) return;

            _buttonClicked?.Invoke();
            if (!_isClickSound) return;

            if (_buttonSoundClip != null)
            {
                PlaySound?.Invoke(_buttonSoundClip, 1f);
            }
            else if (_playDefaultSoundIfEmpty)
            {
                PlaySound?.Invoke(null, 1f);
            }
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            _buttonDownUp?.Invoke(true);
            if (IsInteractable() && _buttonSoundClip != null && !_isClickSound)
            {
                PlaySound?.Invoke(_buttonSoundClip, 1f);
            }

            if (_useLongPress && _buttonLongPressed != null)
            {
                if (_longPressCoroutine != null) StopCoroutine(_longPressCoroutine);
                _longPressCoroutine = StartCoroutine(LongPressRoutine());
            }
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            _buttonDownUp?.Invoke(false);
            if (IsInteractable() && _buttonSoundClip != null && !_isClickSound)
            {
                PlaySound?.Invoke(_buttonSoundClip, 1.5f);
            }

            if (_useLongPress && _buttonLongPressed != null && _longPressCoroutine != null)
            {
                StopCoroutine(_longPressCoroutine);
                _longPressCoroutine = null;
            }
        }

        public void SetTargetGraphicList(List<TargetGraphic> list) => _targetGraphics = list;

        public void SetActive(bool active) => gameObject.SetActive(active);

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (_targetGraphics == null) return;

            foreach (var setting in _targetGraphics)
            {
                if (setting.Target == null) continue;

                var color = state switch
                {
                    SelectionState.Disabled => setting.Disabled,
                    SelectionState.Pressed => setting.Pressed,
                    _ => setting.Normal,
                };

                setting.Target.color = Color.Lerp(color, setting.Special, _specialColorIntensity);
            }
        }

        // Long press: starts 0.5s after press, then fires every 0.1s; the interval shrinks by 0.01s every 10 fires (0.1 -> 0.09 ...).
        private IEnumerator LongPressRoutine()
        {
            var pressedTime = 0f;
            var previousTime = LongPressStartTime;
            var firedCount = 0;
            while (true)
            {
                pressedTime += Time.deltaTime;

                if (pressedTime >= LongPressStartTime &&
                    pressedTime - previousTime >= 0.1f - firedCount / 10 * 0.01f)
                {
                    firedCount++;
                    previousTime += 0.1f;
                    _buttonLongPressed?.Invoke();
                }

                yield return null;
            }
        }

        // Returns true if the handler was already registered.
        private static bool RemoveExisting<T>(ref T field, T handler) where T : Delegate
        {
            var before = field?.GetInvocationList().Length ?? 0;
            field = (T)Delegate.Remove(field, handler);
            var after = field?.GetInvocationList().Length ?? 0;
            return before != after;
        }

        [Serializable]
        public class TargetGraphic
        {
            public Graphic Target;
            public Color Normal = Color.white;
            public Color Pressed = Color.white;
            public Color Disabled = Color.white;
            public Color Special = Color.white;
        }
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(UIButton))]
    [CanEditMultipleObjects]
    public class UIButtonEditor : Editor
    {
        private static bool _enableOldMenuNextTime;

        [MenuItem("GameObject/UI/Button - TextMeshPro", true)]
        public static bool DisableOldButtonMenu()
        {
            if (!_enableOldMenuNextTime) return false;
            _enableOldMenuNextTime = false;
            return true;
        }

        [MenuItem("GameObject/UI/Button Custom - TextMeshPro", false, 2031)]
        public static void CreateCustomButton()
        {
            // temporarily enable the old button menu
            _enableOldMenuNextTime = true;
            if (!EditorApplication.ExecuteMenuItem("GameObject/UI/Button - TextMeshPro")) return;

            // rename according to convention
            var go = Selection.activeGameObject;
            go.name = "Btn";
            var text = go.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.overrideColorTags = true;
                text.gameObject.name = "Txt";
            }

            // replace the old button component with the new one
            DestroyImmediate(go.GetComponent<Button>());
            var newButton = go.AddComponent<UIButton>();

            // set initial parameters
            newButton.SetTargetGraphicList(new List<UIButton.TargetGraphic>
            {
                new UIButton.TargetGraphic
                {
                    Target = go.GetComponent<Graphic>(),
                    Normal = Color.white,
                    Pressed = Color.gray,
                    Disabled = Color.white,
                },
                new UIButton.TargetGraphic
                {
                    Target = text,
                    Normal = Color.black,
                    Pressed = Color.black,
                    Disabled = Color.gray,
                },
            });

            var navigation = newButton.navigation;
            navigation.mode = Navigation.Mode.None;
            newButton.navigation = navigation;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_specialColorIntensity"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_interactable"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_targetGraphics"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_buttonSoundClip"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_playDefaultSoundIfEmpty"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_isClickSound"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_useLongPress"));
            serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}
