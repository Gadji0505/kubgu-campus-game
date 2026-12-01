using UnityEngine;

namespace KubGU.ThreeD {
/// <summary>North-up map drawn from the same walkability grid used by A*.</summary>
public sealed class CampusMapHud {
    static readonly Color Goal = new Color(1f, .77f, .32f);
    static readonly Color Player = new Color(.35f, .93f, .84f);
    readonly Texture2D terrain;

    public CampusMapHud(CampusNavigation navigation) {
        int size = CampusNavigation.Size;
        terrain = new Texture2D(size, size, TextureFormat.RGBA32, false);
        terrain.filterMode = FilterMode.Point;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = navigation.Map.Walkable(new Vector2Int(x, y))
                    ? new Color32(45, 82, 83, 255) : new Color32(15, 28, 37, 255);
        terrain.SetPixels32(pixels);
        terrain.Apply(false, true);
    }

    static Vector2 OnMap(Rect rect, Vector3 world) {
        float span = CampusNavigation.Size * CampusNavigation.Cell;
        return rect.center + new Vector2(world.x / span * rect.width, -world.z / span * rect.height);
    }

    public void Draw(Rect rect, Transform camera, Vector3 player, Vector3? goal, LineRenderer route) {
        GUI.DrawTexture(rect, terrain);
        for (int i = 0; i < route.positionCount; i++) Dot(OnMap(rect, route.GetPosition(i)), 2, Player);
        if (goal.HasValue) Dot(OnMap(rect, goal.Value), 9, Goal);
        var point = OnMap(rect, player);
        Dot(point, 7, Player);
        var forward = camera.forward;
        var heading = new Vector2(forward.x, -forward.z).normalized;
        Dot(point + heading * 7, 4, Player);
        GUI.Label(new Rect(rect.center.x - 6, rect.y + 1, 18, 22), "С");
    }

    static void Dot(Vector2 point, float size, Color color) {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(point.x - size / 2, point.y - size / 2, size, size), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    public void Dispose() => Object.Destroy(terrain);
}
}
