using System.Collections.Generic;
using System.Linq;
using FMODUnity;
using UnholyTrinity.Audio;
using UnholyTrinity.Hex;
using UnholyTrinity.Weapons;
using UnityEngine;

namespace UnholyTrinity.Players
{
// one ghost of a plan: where the player will stand, and the cone of the shot fired from there.
// Cone is null when that tick doesn't fire
public readonly struct PlanGhost
{
    public readonly Pose Pose;
    public readonly List<AimTile> Cone;

    public PlanGhost(Pose pose, List<AimTile> cone = null)
    {
        Pose = pose;
        Cone = cone;
    }
}

[RequireComponent(typeof(StudioEventEmitter))]
public class PlanGhosts : MonoBehaviour
{
    [SerializeField] private GameObject ghostPrefab;

    [SerializeField, Tooltip("Style for the cones of ghosts that fire. Falls back to the style Show is given.")]
    private AimPreview coneStyle;

    [Header("Ghost Look")] [SerializeField]
    private Material ghostMaterial;

    [Tooltip("One colour per decision in the turn: first ghost, second ghost, third ghost.")] [SerializeField]
    private Color[] ghostColors =
    {
        new Color(1.0f, 0.15f, 0.15f, 0.35f), // red
        new Color(0.15f, 1.0f, 0.15f, 0.35f), // green
        new Color(0.2f, 0.4f, 1.0f, 0.35f), // blue
    };

    // a ghost and its cone are removed together, cone is null if the ghost doesn't fire
    private readonly List<(GameObject ghost, Transform cone)> ghosts = new();

    public void Show(IReadOnlyList<PlanGhost> plan, HexLayout layout, AimPreview fallbackConeStyle)
    {
        Hide();

        AimPreview style = coneStyle != null ? coneStyle : fallbackConeStyle;

        foreach (PlanGhost planned in plan)
        {
            GameObject ghost = Instantiate(ghostPrefab, planned.Pose.position, planned.Pose.rotation);
            ghost.name = $"{name} Ghost {ghosts.Count + 1}";
            StyleGhost(ghost, ghosts.Count);
            // drawn on its own root rather than under the ghost so the ghost's rotation and scale
            // don't skew the tiles
            Transform cone = planned.Cone != null && style != null
                ? style.Draw(planned.Cone, layout, $"{ghost.name} Cone")
                : null;

            ghosts.Add((ghost, cone));
        }

        if (ghosts.Count > 0)
        {
            const GhostArgs arg = GhostArgs.Project;
            AudioManager.Instance.PlayOneShot(
                FmodEvents.Instance.Ghost,
                ghosts.Last().ghost,
                FmodEventParameterNames.k_GhostArgName,
                arg.ToString()
            );
        }
    }

    public void Hide()
    {
        foreach ((GameObject ghost, Transform cone) in ghosts)
        {
            DestroyGhost(ghost, cone);
        }

        ghosts.Clear();
    }

    public void PickUpNext()
    {
        if (ghosts.Count == 0)
        {
            return;
        }

        var nextGhost = ghosts[0];
        const GhostArgs arg = GhostArgs.Collect;
        AudioManager.Instance.PlayOneShot(
            FmodEvents.Instance.Ghost,
            nextGhost.ghost,
            FmodEventParameterNames.k_GhostArgName,
            arg.ToString()
        );

        DestroyGhost(nextGhost.ghost, nextGhost.cone);
        ghosts.RemoveAt(0);
    }

    public void RecallExcess()
    {
        if (ghosts.Count == 0)
        {
            return;
        }

        const GhostArgs arg = GhostArgs.Recall;
        foreach (var ghost in ghosts)
        {
            DestroyGhost(ghost.ghost, ghost.cone);
            AudioManager.Instance.PlayOneShot(
                FmodEvents.Instance.Ghost,
                ghost.ghost,
                FmodEventParameterNames.k_GhostArgName, arg.ToString()
            );
        }
    }

    private static void DestroyGhost(GameObject ghost, Transform cone)
    {
        Destroy(ghost);

        if (cone != null)
        {
            Destroy(cone.gameObject);
        }
    }

    private void StyleGhost(GameObject ghost, int index)
    {
        ModelTint tint = ghost.GetComponentInChildren<ModelTint>();
        if (tint == null)
        {
            Debug.LogWarning($"{ghost.name}: ghost prefab has no ModelTint.", ghost);
            return;
        }

        Color color = ghostColors[index % ghostColors.Length];
        tint.MakeGhost(ghostMaterial, color);
    }
}
}