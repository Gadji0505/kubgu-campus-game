using UnityEngine;

namespace KubGU.ThreeD {
    /// <summary>The reference photo is sampled by a curved face mesh with a fitted silhouette.</summary>
    internal static class ProfessorPortrait {
        static readonly Vector2[] Outline = {
            new Vector2(79,9),new Vector2(107,5),new Vector2(136,13),new Vector2(158,30),
            new Vector2(170,56),new Vector2(169,83),new Vector2(164,108),new Vector2(158,137),
            new Vector2(145,162),new Vector2(123,181),new Vector2(96,191),new Vector2(73,183),
            new Vector2(54,166),new Vector2(42,143),new Vector2(35,116),new Vector2(33,91),
            new Vector2(36,65),new Vector2(46,42),new Vector2(60,22)
        };

        public static Texture2D Photo => Resources.Load<Texture2D>("ProfessorPortrait");

        public static Mesh FaceMesh() {
            Vector2 center = new Vector2(102, 100);
            int sides = Outline.Length;
            int rings = 4;
            var vertices = new Vector3[1 + sides * rings];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[sides * (1 + 2 * (rings - 1)) * 3];
            int triangle = 0;
            vertices[0] = new Vector3(0, 1.96f, .29f);
            uv[0] = PhotoUv(center);
            for (int ring = 0; ring < rings; ring++) {
                float radius = (ring + 1f) / rings;
                for (int i = 0; i < sides; i++) {
                    int current = 1 + ring * sides + i;
                    int next = 1 + ring * sides + (i + 1) % sides;
                    Vector2 pixel = Vector2.Lerp(center, Outline[i], radius);
                    vertices[current] = new Vector3((pixel.x - center.x) * .0043f,
                        1.96f + (center.y - pixel.y) * .00445f, .29f - radius * radius * .13f);
                    uv[current] = PhotoUv(pixel);
                    if (ring == 0) {
                        triangles[triangle++] = 0; triangles[triangle++] = next; triangles[triangle++] = current;
                    } else {
                        triangles[triangle++] = current - sides; triangles[triangle++] = next; triangles[triangle++] = current;
                        triangles[triangle++] = current - sides; triangles[triangle++] = next - sides; triangles[triangle++] = next;
                    }
                }
            }
            var mesh = new Mesh { name = "Reference portrait curved face", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector2 PhotoUv(Vector2 pixel) => new Vector2(pixel.x / 204f, 1f - pixel.y / 224f);
    }
}
