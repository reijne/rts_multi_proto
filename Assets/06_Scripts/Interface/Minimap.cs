using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
///     A small picture of the whole map. Click or drag to move the camera, and
///     right-click to send the selected units somewhere.
/// </summary>
public class Minimap : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    [Tooltip("Shows the map from above.")]
    [SerializeField]
    RawImage picture;

    [Tooltip("Covers what the player has not discovered yet.")]
    [SerializeField]
    RawImage fog;

    [SerializeField]
    int pictureSize = 512;

    RectTransform rectTransform;

    void Awake() => rectTransform = (RectTransform)transform;

    IEnumerator Start()
    {
        // The scene has to be drawn once before we can take a picture of it.
        yield return null;
        picture.texture = takePicture();
        picture.color = Color.white;

        fog.enabled = FogOfWar.singleton != null;
        if (fog.enabled)
            fog.texture = FogOfWar.singleton.Texture;
    }

    void OnDestroy()
    {
        if (picture.texture is RenderTexture texture)
            texture.Release();
    }

    /// <summary> The land and the scenery, without units and buildings. </summary>
    RenderTexture takePicture()
    {
        Bounds map = GridPlane.singleton.Bounds;
        var texture = new RenderTexture(pictureSize, pictureSize, 24);

        var photographer = new GameObject(
            "MinimapCamera"
        ).AddComponent<Camera>();
        photographer.enabled = false;
        photographer.orthographic = true;
        photographer.orthographicSize = getSize(map) / 2f;
        photographer.aspect = 1f;
        photographer.farClipPlane = 200f;
        photographer.transform.SetPositionAndRotation(
            map.center + Vector3.up * 100f,
            Quaternion.LookRotation(Vector3.down, Vector3.forward)
        );
        photographer.cullingMask =
            Layers.Default
            | Layers.TransparentFX
            | Layers.Water
            | Layers.Environment;
        photographer.targetTexture = texture;

        renderWithoutEntities(photographer);

        photographer.targetTexture = null;
        Destroy(photographer.gameObject);
        return texture;
    }

    /// <summary> Those move, and get their own symbols. </summary>
    static void renderWithoutEntities(Camera photographer)
    {
        var shown = new List<Entity>();
        foreach (
            Entity entity in FindObjectsByType<Entity>(FindObjectsSortMode.None)
        )
            if (!entity.IsHidden)
                shown.Add(entity);

        foreach (Entity entity in shown)
            entity.IsHidden = true;

        photographer.Render();

        foreach (Entity entity in shown)
            entity.IsHidden = false;
    }

    /// <summary> The minimap is a square, also when the map is not. </summary>
    static float getSize(Bounds map) => Mathf.Max(map.size.x, map.size.z);

    /// <summary> Where a spot in the world is on the minimap. </summary>
    public Vector2 ToMinimap(Vector3 world)
    {
        Bounds map = GridPlane.singleton.Bounds;
        Vector3 fromCenter = (world - map.center) / getSize(map);
        Rect rect = rectTransform.rect;

        return rect.center
            + new Vector2(
                fromCenter.x * rect.width,
                fromCenter.z * rect.height
            );
    }

    Vector3 toWorld(Vector2 onMinimap)
    {
        Bounds map = GridPlane.singleton.Bounds;
        Rect rect = rectTransform.rect;
        Vector2 fromCenter = (onMinimap - rect.center) / rect.size;

        return map.center
            + new Vector3(fromCenter.x, 0f, fromCenter.y) * getSize(map);
    }

    public void OnPointerDown(PointerEventData click) => handle(click);

    public void OnDrag(PointerEventData click)
    {
        // One order is enough.
        if (click.button == PointerEventData.InputButton.Left)
            handle(click);
    }

    void handle(PointerEventData click)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform,
            click.position,
            click.pressEventCamera,
            out Vector2 onMinimap
        );
        Vector3 spot = toWorld(onMinimap);

        if (click.button == PointerEventData.InputButton.Left)
            CameraController.singleton.LookAt(spot);
        else if (click.button == PointerEventData.InputButton.Right)
            order(spot);
    }

    void order(Vector3 spot)
    {
        var fromAbove = new Ray(spot + Vector3.up * 100f, Vector3.down);

        if (
            Physics.Raycast(
                fromAbove,
                out RaycastHit ground,
                200f,
                Layers.Environment
            )
        )
            EntityController.singleton.OrderSelection(ground.point);
    }
}
