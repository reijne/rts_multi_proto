using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Draws lines through points, as if with a pen.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class InkLines : MaskableGraphic
{
    public readonly struct Line
    {
        /// <summary> From (0, 0) in the bottom left, to (1, 1). </summary>
        public readonly IReadOnlyList<Vector2> Points;
        public readonly Color Color;

        public Line(IReadOnlyList<Vector2> points, Color color)
        {
            Points = points;
            Color = color;
        }
    }

    [SerializeField]
    float thickness = 4f;

    [Tooltip("At the end of every line.")]
    [SerializeField]
    float dotSize = 11f;

    const int dotCorners = 14;

    Line[] lines = { };

    public void Draw(params Line[] lines)
    {
        this.lines = lines;
        SetVerticesDirty();
    }

    /// <summary> Where a point is, from the middle of this drawing. </summary>
    public Vector2 GetPosition(Vector2 point)
    {
        Rect rect = rectTransform.rect;
        return rect.min + point * rect.size;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        foreach (Line line in lines)
        {
            for (int i = 1; i < line.Points.Count; i++)
                addLine(
                    mesh,
                    GetPosition(line.Points[i - 1]),
                    GetPosition(line.Points[i]),
                    line.Color
                );

            if (line.Points.Count > 0)
                addDot(mesh, GetPosition(line.Points[^1]), line.Color);
        }
    }

    void addLine(VertexHelper mesh, Vector2 from, Vector2 to, Color color)
    {
        // A bit longer than needed, so there is no gap in a corner.
        Vector2 along = (to - from).normalized * (thickness / 2f);
        Vector2 aside = new Vector2(-along.y, along.x);
        from -= along * 0.5f;
        to += along * 0.5f;

        int first = mesh.currentVertCount;
        mesh.AddVert(from - aside, color, Vector4.zero);
        mesh.AddVert(from + aside, color, Vector4.zero);
        mesh.AddVert(to + aside, color, Vector4.zero);
        mesh.AddVert(to - aside, color, Vector4.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }

    void addDot(VertexHelper mesh, Vector2 middle, Color color)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(middle, color, Vector4.zero);
        for (int i = 0; i < dotCorners; i++)
        {
            float angle = i * 2f * Mathf.PI / dotCorners;
            Vector2 corner = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(middle + corner * (dotSize / 2f), color, Vector4.zero);
            mesh.AddTriangle(
                first,
                first + 1 + (i + 1) % dotCorners,
                first + 1 + i
            );
        }
    }
}
