using System;
using System.Collections.Generic;
using FMODUnity;
using FMOD.Studio;
using UnityEngine;
using STOP_MODE = FMOD.Studio.STOP_MODE;

namespace UnholyTrinity.Audio
{
[CreateAssetMenu(fileName = "AudioManager",
    menuName = "Unholy Trinity/Audio/Audio Manager")]
[Serializable]
public class AudioManager : SoSingleton<AudioManager>
{
    [NonSerialized] private List<EventInstance> _eventInstances = new();

    [NonSerialized] private List<StudioEventEmitter> _eventEmitters
        = new();

    private EventInstance _musicEventInstance;

    protected override void OnEnable()
    {
        base.OnEnable();
        _eventInstances.Clear();
        _eventEmitters.Clear();
    }

    protected override void OnDisable()
    {
        CleanUp();
        base.OnDisable();
    }

    public void InitializeLevelAudio(LevelPack pack)
    {
        FmodEvents.Instance.LevelPack = pack;
        if (_musicEventInstance.isValid())
        {
            _musicEventInstance.stop(STOP_MODE.ALLOWFADEOUT);
            _musicEventInstance.release();
        }

        _musicEventInstance = CreateInstance(pack.BGM);
        _musicEventInstance.start();
    }

    public void SetMusicIntensity(MusicIntensityArgs intensity)
    {
        RuntimeManager.StudioSystem.setParameterByNameWithLabel(FmodEventParameterNames.k_MusicIntensityName,
            intensity.ToString());
    }

    public void PlayOneShot(EventReference sound, Vector3 worldPos)
    {
        RuntimeManager.PlayOneShot(sound, worldPos);
    }

    public void PlayOneShot(EventInstance instance, GameObject emitter)
    {
        instance.set3DAttributes(emitter.To3DAttributes());
        instance.start();
        instance.release();
    }

    public void PlayOneShot(EventReference sound, GameObject emitter, string paramName, string label)
    {
        EventInstance eventInstance = CreateInstance(sound);
        eventInstance.setParameterByNameWithLabel(paramName, label);
        PlayOneShot(eventInstance, emitter);
    }

    public EventInstance CreateInstance(EventReference eventReference)
    {
        EventInstance eventInstance
            = RuntimeManager.CreateInstance(eventReference);
        _eventInstances.Add(eventInstance);
        return eventInstance;
    }

    public StudioEventEmitter CreateEmitter(EventReference eventReference, StudioEventEmitter emitter)
    {
        emitter.EventReference = eventReference;

        if (emitter.EventReference.IsNull)
        {
            _eventEmitters.Add(emitter);
        }

        return emitter;
    }
    public StudioEventEmitter CreateEmitter(EventReference eventReference, GameObject emitterObject)
    {
        StudioEventEmitter emitter = emitterObject.GetComponent<StudioEventEmitter>();
        if (!emitter)
        {
            throw new ArgumentException($"{emitterObject.name} does not have an emitter");
        }

        return CreateEmitter(eventReference, emitter);
    }

    private void CleanUp()
    {
        foreach (EventInstance eventInstance in _eventInstances)
        {
            eventInstance.stop(STOP_MODE.IMMEDIATE);
            eventInstance.release();
        }

        foreach (StudioEventEmitter emitter in _eventEmitters)
        {
            emitter.Stop();
        }

        _eventInstances.Clear();
        _eventEmitters.Clear();
        _musicEventInstance.stop(STOP_MODE.ALLOWFADEOUT);
        _musicEventInstance.release();
    }
}
}