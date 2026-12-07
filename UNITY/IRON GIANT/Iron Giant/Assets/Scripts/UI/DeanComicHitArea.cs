using UnityEngine;
using UnityEngine.UI;

public sealed class DeanComicHitArea : MaskableGraphic, ICanvasRaycastFilter
{
    [SerializeField] private Vector2[] corners;

    private Vector2 Point(int index)
    {
        Rect rect = rectTransform.rect;
        return rect.min + Vector2.Scale(rect.size, corners[index]);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (corners == null) return;
        for (int i = 0; i < corners.Length; i++)
            mesh.AddVert(Point(i), color, Vector2.zero);
        for (int i = 1; i < corners.Length - 1; i++)
            mesh.AddTriangle(0, i + 1, i);
    }

    public bool IsRaycastLocationValid(Vector2 position, Camera eventCamera)
    {
        if (corners == null || corners.Length < 3 ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform, position, eventCamera, out Vector2 point))
            return false;

        bool inside = false;
        for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
        {
            Vector2 a = Point(i);
            Vector2 b = Point(j);
            if ((a.y > point.y) != (b.y > point.y) &&
                point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }
}