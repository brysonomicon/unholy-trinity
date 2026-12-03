using System.Collections.Generic;
using UnholyTrinity.Hex;
using UnholyTrinity.Replays;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ReplayMenu : MonoBehaviour
{
    [SerializeField] MapCatalog catalog;
    [Tooltip("Maps that aren't in the catalog but can still be replayed, e.g. test maps.")]
    [SerializeField] List<HexMapDefinition> extraMaps = new List<HexMapDefinition>();
    [Tooltip("Scene to load. Must be in Build Settings.")]
    [SerializeField] string gameScene = "GameScene";

    [Tooltip("Hidden when there's nothing to continue.")]
    [SerializeField] Button continueButton;

    string continuePath;
    MatchRecord continueRecord;

    void Awake()
    {
        if (continueButton)
        {
            continueButton.onClick.AddListener(ContinueLatest);
        }
    }

    void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        bool canContinue = ReplayStorage.TryGetLatestIncomplete(out continuePath, out continueRecord);

        if (continueButton)
        {
            continueButton.gameObject.SetActive(canContinue);
        }
    }

    public void ContinueLatest()
    {
        if (continueRecord != null)
        {
            Play(continueRecord, continuePath);
        }
    }

    public bool CanPlay(MatchRecord record)
    {
        return FindMap(record.MapId) != null;
    }

    public void Play(MatchRecord record, string path)
    {
        HexMapDefinition map = FindMap(record.MapId);

        if (map == null)
        {
            Debug.LogWarning($"ReplayMenu: no map called {record.MapId} in the catalog or extra maps.", this);
            return;
        }

        SelectedMap.Set(map);
        ReplaySession.Set(record, path);
        SceneManager.LoadScene(gameScene);
    }

    public Sprite FindThumbnail(string mapId)
    {
        MapCatalog.Entry entry = FindCatalogEntry(mapId);
        return entry?.thumbnail;
    }

    HexMapDefinition FindMap(string mapId)
    {
        MapCatalog.Entry entry = FindCatalogEntry(mapId);

        if (entry != null)
        {
            return entry.definition;
        }

        return extraMaps.Find(map => map != null && map.name == mapId);
    }

    MapCatalog.Entry FindCatalogEntry(string mapId)
    {
        if (!catalog)
        {
            return null;
        }

        foreach (MapCatalog.Entry entry in catalog.Maps)
        {
            if (entry.definition != null && entry.Id == mapId)
            {
                return entry;
            }
        }

        return null;
    }
}
