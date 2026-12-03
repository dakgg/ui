using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Dakgg.UI
{
    [DisallowMultipleComponent, ExecuteAlways]
    public class UIAnimation : MonoBehaviour, IViewVisibleListener
    {
        public AnimationClip AnimationToPlay;
        public bool AutoPlay = true;
        public bool AutoPlayOnlyVisible = false;
        public float DelayOnFirstFrame = 0f;
        public float LoopOffsetRatio = 0f;

        public List<AnimationClip> EditingClips;
        float _sampleBeforeStart = 0f;
        AnimationClip _clipBeforeStart = null;

        bool _isRealtime = true;
        bool _started = false;
        int _version;

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            _started = true;
            if (!Application.isPlaying) return;

            if(_clipBeforeStart != null) SampleProgress(_clipBeforeStart, _sampleBeforeStart);
        
            if (AutoPlay)
            {
                if(AutoPlayOnlyVisible) UIVisiblity.RegisterVisible(this, gameObject);
                else ShowAnimation();
            }
        }

    #if UNITY_EDITOR
        private void Update()
        {
            if (!Application.isPlaying)
            {
                var animComponent = GetComponent<Animation>();
                if (animComponent == null) animComponent = gameObject.AddComponent<Animation>();
                animComponent.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
                UnityEditor.AnimationUtility.SetAnimationClips(animComponent, CollectClips());
            }
        }

        private void OnDestroy()
        {
            if (!Application.isPlaying)
            {
                var animComponent = GetComponent<Animation>();
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (animComponent != null) DestroyImmediate(animComponent);
                };
            }
        }
    #endif

        private void OnEnable()
        {
            if (!Application.isPlaying || !_started) return;
            if (_started) SampleProgress(0);
            if (!AutoPlay) return;

            // AutoPlayOnlyVisible relies on OnViewVisible, which does not fire again when a cached view is
            // re-activated while its canvas stayed visible - replay here or the view stays sampled at frame 0.
            if (!AutoPlayOnlyVisible) ShowAnimation();
            else
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas != null && canvas.enabled) ShowAnimation();
            }
        }

        public void SampleProgress(float progress)
        {
            SampleProgress(AnimationToPlay, progress);
        }

        public void SampleProgress(AnimationClip clip, float progress)
        {
            if(clip == null) return;

            if(_started)
            {
                clip.SampleAnimation(gameObject, Mathf.Lerp(progress, 0, clip.length));
            }
            else
            {
                _clipBeforeStart = clip;
                _sampleBeforeStart = progress;
            }
        }

        public Coroutine ShowAnimation(bool isRealtime = true)
        {
            return StartCoroutine(CoShowAnimation(AnimationToPlay, ++_version, isRealtime));
        }

        /// <summary>
        /// animationWith custom clip
        /// </summary>
        public Coroutine ShowAnimation(AnimationClip clip, bool isRealtime = true)
        {
            return StartCoroutine(CoShowAnimation(clip, ++_version, isRealtime));
        }

        IEnumerator CoShowAnimation(AnimationClip clip, int version, bool isRealtime)
        {
            if (clip == null) yield break;

            clip.SampleAnimation(gameObject, 0);
            var events = clip.events;
            yield return new WaitForSecondsRealtime(DelayOnFirstFrame);
            if(version != _version) yield break;
        
            var startTime = isRealtime ? Time.realtimeSinceStartup : 0;

            switch(clip.wrapMode)
            {
                case WrapMode.Loop:
                    while (true)
                    {
                        var sampleTime = isRealtime ? Time.realtimeSinceStartup - startTime : startTime += Time.deltaTime;
                        if (sampleTime > clip.length)
                        {
                            var timeRemainder = sampleTime - clip.length;
                            var offsetTime = LoopOffsetRatio * clip.length;
                            clip.SampleAnimation(gameObject, offsetTime + timeRemainder % (clip.length - offsetTime));
                        }
                        else
                        {
                            clip.SampleAnimation(gameObject, sampleTime);
                        }

                        yield return null;
                        if(version != _version) yield break;
                    }
                case WrapMode.PingPong:
                    while (true)
                    {
                        clip.SampleAnimation(gameObject, isRealtime ? Time.realtimeSinceStartup - startTime : startTime += Time.deltaTime);
                        yield return null;
                        if(version != _version) yield break;
                    }
                default:

                    int clipEventIndex = 0; 
                    for (var f = 0f; f < clip.length; f += isRealtime ? Time.unscaledDeltaTime : Time.deltaTime)
                    {
                        var clipTime = isRealtime ? Time.realtimeSinceStartup - startTime : startTime += Time.deltaTime;
                        clip.SampleAnimation(gameObject, clipTime);

                        if (events.Length > 0 && events.Length > clipEventIndex)
                        {
                            var currentEvent = events[clipEventIndex];
                            if (currentEvent.time <= clipTime)
                            {
                                if (string.IsNullOrEmpty(currentEvent.functionName))
                                {
                                    Debug.LogError($"{clip.name} has empty Event");
                                    clipEventIndex++;
                                    continue;
                                }

                                CallEvent(currentEvent);
                                clipEventIndex++;
                            }
                        }

                        yield return null;
                        if(version != _version) yield break;
                    }
                    clip.SampleAnimation(gameObject, clip.length);
                    break;
            }
        }

        private static List<MonoBehaviour> _eventListCache = new(5);
        private static object[] _invokeParameter = new object[1];
    
        void CallEvent(AnimationEvent animEvent)
        {
            gameObject.GetComponents(_eventListCache);
            for(int i = 0; i < _eventListCache.Count; i++)
            {
                var current = _eventListCache[i];
                var method = current.GetType().GetMethod(animEvent.functionName, BindingFlags.Instance | BindingFlags.Public);
                if(method == null) continue;
                var parameters = method.GetParameters();
                if(parameters.Length > 1) continue;
            
                if (parameters.Length == 0)
                {
                    method.Invoke(current, null);
                    break;
                }
            
                var firstParam = parameters[0];
                if (firstParam.ParameterType == typeof(string))
                {
                    _invokeParameter[0] = animEvent.stringParameter;
                    method.Invoke(current, _invokeParameter);
                    break;
                }
            
                if(firstParam.ParameterType == typeof(int))
                {
                    _invokeParameter[0] = animEvent.intParameter;
                    method.Invoke(current, _invokeParameter);
                    break;
                }
            
                if(firstParam.ParameterType == typeof(float))
                {
                    _invokeParameter[0] = animEvent.floatParameter;
                    method.Invoke(current, _invokeParameter);
                    break;
                }
            
                if(typeof(Object).IsAssignableFrom(firstParam.ParameterType))
                {
                    _invokeParameter[0] = animEvent.objectReferenceParameter;
                    method.Invoke(current, _invokeParameter);
                    break;
                }
            }
        
            _eventListCache.Clear();
        }

        void IViewVisibleListener.OnViewVisible(bool visibleState)
        {
            if (visibleState) ShowAnimation();
            else
            {
                _version++;
            }
        }

        AnimationClip[] CollectClips()
        {
            // Runtime sampling (AnimationClip.SampleAnimation) works for legacy and non-legacy clips alike.
            // The edit-mode preview goes through an Animation component, which only accepts legacy clips.
            var clips = new List<AnimationClip>();
            if (AnimationToPlay != null && AnimationToPlay.legacy) clips.Add(AnimationToPlay);
            if (EditingClips != null)
            {
                foreach (var clip in EditingClips)
                {
                    if(clip == null || !clip.legacy) continue;
                    clips.Add(clip);
                }
            }

            return clips.ToArray();
        }
    }
}
