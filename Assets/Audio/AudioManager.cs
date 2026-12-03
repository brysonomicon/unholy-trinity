using System;
using System.Collections.Generic;
using System.Linq;
using FMODUnity;
using FMOD.Studio;
using UnityEngine;
using STOP_MODE = FMOD.Studio.STOP_MODE;

namespace UnholyTrinity.Audio
{
public static class AudioManager
{
    private static readonly List<EventInstance> EventInstances = new();

    private static readonly List<StudioEventEmitter> EventEmitters = new();

    private static EventInstance _musicEventInstance;

    public static void SetVolume(VolumeChannel channel, float volume)
    {
        string channelName = channel switch
        {
            VolumeChannel.Master    => FmodEventParameterNames.k_MasterVolumeName,
            VolumeChannel.Music     => FmodEventParameterNames.k_MusicVolumeName,
            VolumeChannel.SFX       => FmodEventParameterNames.k_SfxVolumeName,
            VolumeChannel.Announcer => FmodEventParameterNames.k_AnnouncerVolumeName,
            _                       => throw new ArgumentOutOfRangeException(nameof(channel), channel, null)
        };
        RuntimeManager.StudioSystem.setParameterByName(channelName, volume);
    }

    public static void CalculateMusicIntensity(float[] playerHealthPercents, float playerSeparation)
    {
        //Originally set to lightning gun distance
        const float maxSeparation = 15;
        const float minSeparation = 3;
        float intensityLength = Enum.GetNames(typeof(BGMIntensity)).Length;
        float total = 0f;
        //Invert the HP percents so lower HP contributes more
        float healthIntensity = playerHealthPercents.Sum(value => 1 - value);
        total += healthIntensity;

        float adjustedDistance = Mathf.Max(playerSeparation - minSeparation, 0);
        float distanceRatio = adjustedDistance / maxSeparation;
        float invertedDistanceRatio = 1 - distanceRatio;
        total += Mathf.Clamp(invertedDistanceRatio, 0f, 1f);
        SetBGMIntensity(Mathf.Clamp(total, 0, intensityLength));
    }

    public static void SetBGMIntensity(float intensity)
    {
        RuntimeManager.StudioSystem.setParameterByName(FmodEventParameterNames.k_MusicIntensityName, intensity);
    }

    public static void InitializeLevelAudio(LevelPack pack)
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

    public static void PlayOneShot(EventReference sound, Vector3 worldPos)
    {
        RuntimeManager.PlayOneShot(sound, worldPos);
    }

    public static void PlayOneShot(EventInstance instance, GameObject emitter)
    {
        instance.set3DAttributes(emitter.To3DAttributes());
        instance.start();
        instance.release();
    }

    public static void PlayOneShot(EventReference sound, GameObject emitter, string paramName, string label)
    {
        EventInstance eventInstance = CreateInstance(sound);
        eventInstance.setParameterByNameWithLabel(paramName, label);
        PlayOneShot(eventInstance, emitter);
    }

    public static void PlayOneShot(EventReference sound, Vector3 worldPos, string paramName, string label)
    {
        EventInstance instance = CreateInstance(sound);
        instance.set3DAttributes(worldPos.To3DAttributes());
        instance.setParameterByNameWithLabel(paramName, label);
        instance.start();
        instance.release();
    }

    public static EventInstance CreateInstance(EventReference eventReference)
    {
        EventInstance eventInstance
            = RuntimeManager.CreateInstance(eventReference);
        EventInstances.Add(eventInstance);
        return eventInstance;
    }

    public static StudioEventEmitter CreateEmitter(EventReference eventReference, StudioEventEmitter emitter)
    {
        emitter.EventReference = eventReference;

        if (emitter.EventReference.IsNull)
        {
            EventEmitters.Add(emitter);
        }

        return emitter;
    }

    public static StudioEventEmitter CreateEmitter(EventReference eventReference, GameObject emitterObject)
    {
        StudioEventEmitter emitter = emitterObject.GetComponent<StudioEventEmitter>();
        if (!emitter)
        {
            throw new ArgumentException($"{emitterObject.name} does not have an emitter");
        }

        return CreateEmitter(eventReference, emitter);
    }

    private static void CleanUp()
    {
        foreach (EventInstance eventInstance in EventInstances)
        {
            eventInstance.stop(STOP_MODE.IMMEDIATE);
            eventInstance.release();
        }

        foreach (StudioEventEmitter emitter in EventEmitters)
        {
            emitter.Stop();
        }

        EventInstances.Clear();
        EventEmitters.Clear();
        _musicEventInstance.stop(STOP_MODE.ALLOWFADEOUT);
        _musicEventInstance.release();
    }
}
}