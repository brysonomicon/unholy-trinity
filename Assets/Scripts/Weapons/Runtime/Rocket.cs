using System.Collections;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using Nrjwolf.Tools.AttachAttributes;
using UnholyTrinity.Audio;
using UnholyTrinity.Helpers;
using UnholyTrinity.Hex;
using UnholyTrinity.Turns;
using UnityEngine;

namespace UnholyTrinity.Weapons
{
[RequireComponent(typeof(StudioEventEmitter))]
public class Rocket : MonoBehaviour
{
    [SerializeField] private float heightOffset = 0.5f;
    [SerializeField] private AimPreview blastPreview;
    [SerializeField] [GetComponent] private StudioEventEmitter emitter;

    private MapManager mapManager;

    // includes the tile fired from and the impact tile
    private List<HexCoord> path;
    private int pathIndex;

    public RocketLauncherData Data { get; private set; }
    public HexCoord Coord => path[pathIndex];
    public bool HasArrived => pathIndex == path.Count - 1;

    private void Awake()
    {
        AudioManager.CreateEmitter(FmodEvents.Instance.RocketSfx, gameObject);
    }

    private void OnEnable()
    {
        TurnManager.Tick += StartMovingFX;
        TurnManager.Tock += StopMovingFX;
    }

    private void OnDisable()
    {
        TurnManager.Tick -= StartMovingFX;
        TurnManager.Tock -= StopMovingFX;
        if (emitter && emitter.isActiveAndEnabled)
        {
            emitter.Stop();
        }
    }

    public void Launch(
        RocketLauncherData data,
        MapManager mapManager,
        HexCoord origin,
        HexCoord target
    )
    {
        Data = data;
        this.mapManager = mapManager;
        path = origin.LineTo(target);
        pathIndex = 0;
        SnapToCoord();
        PlayLaunchAudio();
        FaceTravelDirection(origin, target);
        blastPreview.Show(data.GetBlastTiles(mapManager.Map, target), mapManager.Layout);
    }

    private void PlayLaunchAudio()
    {
        EventInstance eventInstance = AudioManager.CreateInstance(FmodEvents.Instance.RocketLauncher);
        const WeaponArgs type = WeaponArgs.Fire;
        eventInstance.setParameterByNameWithLabel(FmodEventParameterNames.k_WeaponArgName, type.ToString());
        AudioManager.PlayOneShot(eventInstance, gameObject);
        eventInstance.release();
    }

    private IEnumerator StartMovingFX(SAMType arg)
    {
        if (arg != SAMType.Move)
        {
            yield break;
        }

        if (!emitter.isActiveAndEnabled)
        {
            Debug.LogWarning("Emitter is either not active or enabled yet; some sort of desync has happened!");
            yield break;
        }

        if (emitter.IsPlaying())
        {
            yield break;
        }

        const RocketSfxArgs sfxArg = RocketSfxArgs.Move;
        emitter.EventInstance.setParameterByNameWithLabel(FmodEventParameterNames.k_RocketSfxName, sfxArg.ToString());
        yield return null;
        emitter.Play();
    }

    private IEnumerator StopMovingFX(SAMType arg)
    {
        if (arg != SAMType.Move)
        {
            yield break;
        }

        if (!emitter.isActiveAndEnabled)
        {
            Debug.LogWarning("Emitter is either not active or enabled yet; some sort of desync has happened!");
            yield break;
        }

        if (!emitter.IsPlaying())
        {
            yield break;
        }

        emitter.Stop();
    }

    public void PlayExplosionSfx()
    {
        const RocketSfxArgs sfxArg = RocketSfxArgs.Explode;
        AudioManager.PlayOneShot(
            FmodEvents.Instance.RocketSfx,
            transform.position,
            FmodEventParameterNames.k_RocketSfxName,
            sfxArg.ToString()
        );
    }

    public void StepForward()
    {
        if (HasArrived)
        {
            return;
        }

        pathIndex++;
        SnapToCoord();
    }

    public List<AimTile> GetBlastTiles()
    {
        return Data.GetBlastTiles(mapManager.Map, Coord);
    }

    private void SnapToCoord()
    {
        transform.position = mapManager.Layout.HexToWorld(Coord) + Vector3.up * heightOffset;
    }

    private void FaceTravelDirection(HexCoord origin, HexCoord target)
    {
        Vector3 travelDirection = mapManager.Layout.HexToWorld(target) - mapManager.Layout.HexToWorld(origin);
        travelDirection.y = 0f;

        if (travelDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(travelDirection);
        }
    }
}
}