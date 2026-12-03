using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// Simple manager class for playing audio clips. Used in both battle and UI.
/// </summary>
public class SoundManager : MonoBehaviour
{
    public enum VolumeGroup
    {
        Ambient = 0,
        Effect = 1,
        Battle = 2
    }

    private const string DefaultClickSoundName = "Sound_UI_CommonButton";

    private static SoundManager s_instance;

    private readonly float[] _volumes = { 1f, 1f, 1f };
    private readonly Dictionary<string, int> _nameToSoundIndex = new Dictionary<string, int>();
    private readonly List<RunningAudioSource> _runningSources = new List<RunningAudioSource>();
    private readonly Queue<AudioSource> _cachedSources = new Queue<AudioSource>();
    private readonly List<AudioSource> _cancelRequests = new List<AudioSource>();

    private AudioSourceSet[] _defaultSources = Array.Empty<AudioSourceSet>();
    private AudioSource _clipRef;
    private AudioSource _ambientSource;
    private Coroutine _ambientFadeCoroutine;

    public static SoundManager Instance => s_instance;

    public AudioClip LastAmbientClip
    {
        get; private set;
    }

    private void Awake()
    {
        s_instance = this;
        _ambientSource = gameObject.AddComponent<AudioSource>();
        _clipRef = new GameObject("RefSource").AddComponent<AudioSource>();
        _clipRef.spatialBlend = 0f;
        _clipRef.transform.SetParent(transform);
    }

    /// <summary>
    /// Tracks all running sounds and recycles finished ones.
    /// </summary>
    private void Update()
    {
        for (var i = _runningSources.Count - 1; i >= 0; i--)
        {
            var current = _runningSources[i];

            // The clip was disposed by Addressables.
            if (current.Source.clip == null)
            {
                Recycle(i, current.Source);
            }
            else if (_cancelRequests.Contains(current.Source)
                || (Time.realtimeSinceStartup - current.StartTime > current.Source.clip.length && !current.Source.isPlaying))
            {
                Recycle(i, current.Source);
            }
            else if (current.IsFollowing)
            {
                if (current.Follower == null || !current.Follower.gameObject.activeInHierarchy)
                {
                    Recycle(i, current.Source);
                }
                else
                {
                    current.Source.transform.position = current.Follower.position;
                }
            }
        }

        _cancelRequests.Clear();
    }

    public void FeedDefaultSoundResources()
    {
        _nameToSoundIndex.Clear();

        for (var i = 0; i < _defaultSources.Length; i++)
        {
            _defaultSources[i].Handle.ReleaseIfValid();
        }

        var names = new List<string> { DefaultClickSoundName };

        _defaultSources = new AudioSourceSet[names.Count];
        for (var i = 0; i < names.Count; i++)
        {
            var sourceName = names[i];
            _defaultSources[i].Clip = _defaultSources[i].Handle.LoadAsync($"{sourceName}@DefaultSounds").WaitForCompletion();
            _nameToSoundIndex.Add(sourceName, i);
        }
    }

    public float GetVolume(VolumeGroup volumeGroup)
    {
        var index = (int)volumeGroup;
        return index >= 0 && index < _volumes.Length ? _volumes[index] : 1f;
    }

    /// <summary>
    /// Plays a clip with spatial blend 1 (3D) at the target position.
    /// </summary>
    public void PlaySoundAtPosition(AudioClip clip, Vector3 position, VolumeGroup volumeGroup = VolumeGroup.Battle, float pitch = 1f)
    {
        if (clip == null)
        {
            return;
        }

        var source = AcquireSource();
        source.transform.position = position;
        source.clip = clip;
        source.volume = GetVolume(volumeGroup);
        source.pitch = pitch;
        source.Play();
        _runningSources.Add(new RunningAudioSource
        {
            Source = source,
            StartTime = Time.realtimeSinceStartup,
            Volume = volumeGroup
        });
    }

    /// <summary>
    /// Plays a clip with spatial blend 1 (3D) and follows the target's world position until it ends.
    /// </summary>
    public void PlaySoundAtTarget(AudioClip clip, Transform target, VolumeGroup volumeGroup = VolumeGroup.Battle, float pitch = 1f)
    {
        if (clip == null)
        {
            return;
        }

        var source = AcquireSource();
        source.transform.position = target.position;
        source.clip = clip;
        source.volume = GetVolume(volumeGroup);
        source.pitch = pitch;
        source.Play();
        _runningSources.Add(new RunningAudioSource
        {
            Source = source,
            StartTime = Time.realtimeSinceStartup,
            Volume = volumeGroup,
            Follower = target,
            IsFollowing = true
        });
    }

    /// <summary>
    /// Plays a clip with spatial blend 0 (2D).
    /// </summary>
    public void PlaySound(AudioClip clip, VolumeGroup volumeGroup, float pitch = 1f)
    {
        if (clip == null)
        {
            return;
        }

        var source = AcquireSource();
        source.clip = clip;
        source.volume = GetVolume(volumeGroup);
        source.pitch = pitch;
        source.Play();
        _runningSources.Add(new RunningAudioSource
        {
            Source = source,
            StartTime = Time.realtimeSinceStartup,
            Volume = volumeGroup
        });
    }

    public void PlayDefaultClickSound()
    {
        if (!TryGetDefaultAudioClip(DefaultClickSoundName, out var clip))
        {
            return;
        }

        PlaySound(clip, VolumeGroup.Effect);
    }

    /// <summary>
    /// Cancels playback of the given audio source.
    /// </summary>
    public void CancelSound(AudioSource source)
    {
        if (source == null)
        {
            return;
        }

        _cancelRequests.Add(source);
    }

    public void ChangeVolume(VolumeGroup group, float volume)
    {
        volume = Mathf.Clamp01(volume);
        _volumes[(int)group] = volume;

        if (group == VolumeGroup.Ambient)
        {
            _ambientSource.volume = volume;
            return;
        }

        for (var i = _runningSources.Count - 1; i >= 0; i--)
        {
            if (_runningSources[i].Volume == group)
            {
                _runningSources[i].Source.volume = volume;
            }
        }
    }

    public void PlayAmbientSound(AudioClip clip, bool loop = true, float fadeTime = 1f)
    {
        if (LastAmbientClip == clip)
        {
            return;
        }

        LastAmbientClip = clip;
        if (_ambientFadeCoroutine != null)
        {
            StopCoroutine(_ambientFadeCoroutine);
        }

        _ambientFadeCoroutine = StartCoroutine(FadeOutInSound(clip, loop, fadeTime));
    }

    private bool TryGetDefaultAudioClip(string clipName, out AudioClip foundClip)
    {
        if (!_nameToSoundIndex.TryGetValue(clipName, out var index) || index < 0 || index >= _defaultSources.Length)
        {
            foundClip = null;
            return false;
        }

        foundClip = _defaultSources[index].Clip;
        return foundClip != null;
    }

    private AudioSource AcquireSource()
    {
        if (_cachedSources.Count > 0)
        {
            var cached = _cachedSources.Dequeue();
            cached.gameObject.SetActive(true);
            return cached;
        }

        return Instantiate(_clipRef.gameObject, transform).GetComponent<AudioSource>();
    }

    private void Recycle(int runningIndex, AudioSource source)
    {
        _runningSources.RemoveAt(runningIndex);
        source.clip = null;
        source.gameObject.SetActive(false);
        _cachedSources.Enqueue(source);
    }

    private IEnumerator FadeOutInSound(AudioClip clip, bool loop, float fadeTime)
    {
        if (_ambientSource.clip != null)
        {
            var volumeReducePerSec = GetVolume(VolumeGroup.Ambient) / fadeTime;
            while (_ambientSource.volume > 0f)
            {
                _ambientSource.volume -= Time.unscaledDeltaTime * volumeReducePerSec;
                yield return null;
            }
        }

        _ambientSource.volume = GetVolume(VolumeGroup.Ambient);
        _ambientSource.clip = clip;
        _ambientSource.loop = loop;
        _ambientSource.Play();
        _ambientFadeCoroutine = null;
    }

    private struct AudioSourceSet
    {
        public AudioClip Clip;
        public AsyncOperationHandle<AudioClip> Handle;
    }

    private struct RunningAudioSource
    {
        public AudioSource Source;
        public float StartTime;
        public VolumeGroup Volume;
        public Transform Follower;
        public bool IsFollowing;
    }
}
