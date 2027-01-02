using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class HealthBarDisplay : MonoBehaviour
{
    public static HealthBarDisplay singleton;

    [Header("Materials (Unlit, Instancing On)")]
    public Material backgroundMaterial;
    public Material fillMaterial;

    [Header("Sizing")]
    const float barHeight = 0.25f;

    // Buildings have towers that stand in front of their own bar.
    const float distanceToTowers = 9f;

    // A second bar on top, while a building works on its next level.
    static readonly Color upgradeColor = new Color(1f, 0.8f, 0.25f);
    const float upgradeBarDistance = 0.4f;

    // After the shapes of hidden units and the fog of war. A bar that is drawn
    // earlier counts as something in front of the units behind it.
    const int afterFog = (int)RenderQueue.Transparent + 110;

    static Mesh quad;
    readonly List<Entity> tracked = new();
    readonly List<Matrix4x4> bgMatrices = new(1023);
    readonly List<Matrix4x4> fillMatrices = new(1023);
    readonly List<Matrix4x4> upgradeMatrices = new();
    Material upgradeMaterial;

    Camera cam;

    public void Add(Entity ent)
    {
        if (ent.health != null)
            tracked.Add(ent);
    }

    public void Remove(Entity ent)
    {
        tracked.Remove(ent);
    }

    void Awake()
    {
        if (!backgroundMaterial)
            Game.Quit("HealthBarDisplay: missing required background material");

        if (!fillMaterial)
            Game.Quit("HealthBarDisplay: missing required fill material");

        if (!singleton)
            singleton = this;

        if (!quad)
            quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

        // Copies, so the files of the project stay as they are.
        backgroundMaterial = makeMaterial(backgroundMaterial, afterFog);
        fillMaterial = makeMaterial(fillMaterial, afterFog + 1);
        upgradeMaterial = makeMaterial(fillMaterial, afterFog + 1);
        upgradeMaterial.color = upgradeColor;
    }

    static Material makeMaterial(Material example, int place) =>
        new Material(example) { enableInstancing = true, renderQueue = place };

    void LateUpdate()
    {
        if (tracked.Count == 0)
            return;

        // The camera may not be there yet when we start.
        if (cam == null)
            cam = Camera.main;

        var rot = Quaternion.identity;
        var right = Vector3.right;

        bgMatrices.Clear();
        fillMatrices.Clear();
        upgradeMatrices.Clear();

        for (int i = 0; i < tracked.Count; i++)
        {
            var ent = tracked[i];
            if (!ent.IsEnabled || !FogOfWar.IsVisible(ent.transform.position))
                continue;

            // Width/height in world units
            float width = ent.halfSize;

            // Health ratio 0..1
            float t = Mathf.Clamp01(
                ent.health.currentHealth / ent.health.healthData.Health
            );

            float height = barHeight;
            Vector3 basePos =
                ent.transform.position + new Vector3(0, ent.height + height, 0);

            // On the screen it stays at the same spot, with the same size.
            float smaller = ent.IsBuilding ? getScaleInFront(basePos) : 1f;
            if (smaller < 1f)
                basePos = Vector3.Lerp(
                    cam.transform.position,
                    basePos,
                    smaller
                );
            width *= smaller;
            height *= smaller;

            // Background (full width)
            bgMatrices.Add(
                Matrix4x4.TRS(basePos, rot, new Vector3(width, height, 1f))
            );
            if (bgMatrices.Count == 1023)
            {
                Draw(bgMatrices, backgroundMaterial);
                bgMatrices.Clear();
            }

            // Fill: left-anchored → offset by ((t-1)/2 * width) along local right
            float fillWidth = width * t;
            Vector3 fillPos = basePos + right * ((t - 1f) * 0.5f * width);
            fillMatrices.Add(
                Matrix4x4.TRS(fillPos, rot, new Vector3(fillWidth, height, 1f))
            );
            if (fillMatrices.Count == 1023)
            {
                Draw(fillMatrices, fillMaterial);
                fillMatrices.Clear();
            }

            if (ent.spawning == null || !ent.spawning.IsUpgrading)
                continue;

            float done = ent.spawning.UpgradeProgress;
            Vector3 upgradePos =
                basePos + Vector3.up * upgradeBarDistance * smaller;
            bgMatrices.Add(
                Matrix4x4.TRS(upgradePos, rot, new Vector3(width, height, 1f))
            );
            upgradeMatrices.Add(
                Matrix4x4.TRS(
                    upgradePos + right * ((done - 1f) * 0.5f * width),
                    rot,
                    new Vector3(width * done, height, 1f)
                )
            );
        }

        if (bgMatrices.Count > 0)
            Draw(bgMatrices, backgroundMaterial);
        if (fillMatrices.Count > 0)
            Draw(fillMatrices, fillMaterial);
        if (upgradeMatrices.Count > 0)
            Draw(upgradeMatrices, upgradeMaterial);
    }

    /// <summary> How much closer to the camera a bar goes, 1 is not at all. </summary>
    float getScaleInFront(Vector3 spot)
    {
        if (cam == null)
            return 1f;

        float distance = Vector3.Distance(cam.transform.position, spot);
        return distance > distanceToTowers * 2f
            ? 1f - distanceToTowers / distance
            : 1f;
    }

    void Draw(List<Matrix4x4> matrices, Material mat)
    {
        Graphics.DrawMeshInstanced(
            quad,
            0,
            mat,
            matrices,
            null,
            ShadowCastingMode.Off,
            false
        );
    }
}
