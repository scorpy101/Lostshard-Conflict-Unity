using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lostshard.UnityGame
{
    // Surface architecture around the authored underground refuge.
    public sealed class ChaosFortressPresentation : MonoBehaviour
    {
        private Transform player;
        private GameObject fortress;
        private Material stone, lava;
        private Texture2D grain;
        private Mesh stoneMesh, lavaMesh;
        private readonly List<Vector3> vertices = new();
        private readonly List<int> triangles = new();
        private readonly List<Color> colors = new();
        private readonly List<Vector2> uv = new();

        public void Configure(Transform target) => player = target;

        private void Update()
        {
            if (player == null) return;
            var distance = Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(30, -43));
            if (distance < 115 && fortress == null) Build();
            if (fortress != null) fortress.SetActive(distance < 125 && player.position.y > -2);
        }

        private void Build()
        {
            fortress = new GameObject("Chaos fortress · surface");
            fortress.transform.SetParent(transform, false);
            var shader = Shader.Find("Lostshard/Authored District");
            stone = new Material(shader) { name = "Chaos basalt and bronze" };
            grain = StoneGrain();
            stone.SetTexture("_BaseMap", grain);
            // Wall segments follow the ground. The opening faces the skull approach.
            Wall(new Vector2(9,-58), new Vector2(53,-58));
            Wall(new Vector2(9,-58), new Vector2(9,-31));
            Wall(new Vector2(53,-58), new Vector2(53,-31));
            Wall(new Vector2(9,-31), new Vector2(19,-31));
            Wall(new Vector2(32,-31), new Vector2(53,-31));
            foreach (var corner in new[] { new Vector2(9,-58), new Vector2(53,-58),
                new Vector2(9,-31), new Vector2(53,-31) }) Tower(corner);
            Hall(new Vector2(15,-37), 2.3f, 2.2f);
            Hall(new Vector2(39,-34.5f), 3.1f, 2.4f);
            Hall(new Vector2(32,-50), 2.5f, 2.3f);
            stoneMesh = new Mesh { name = "Fortress carved masonry", indexFormat = IndexFormat.UInt32 };
            stoneMesh.SetVertices(vertices); stoneMesh.SetTriangles(triangles, 0);
            stoneMesh.SetColors(colors); stoneMesh.SetUVs(0, uv);
            stoneMesh.RecalculateNormals(); stoneMesh.RecalculateBounds();
            var masonry = new GameObject("Basalt walls and corner towers");
            masonry.transform.SetParent(fortress.transform, false);
            masonry.AddComponent<MeshFilter>().sharedMesh = stoneMesh;
            masonry.AddComponent<MeshRenderer>().sharedMaterial = stone;
            masonry.AddComponent<MeshCollider>().sharedMesh = stoneMesh;

            var source = Resources.Load<TextAsset>("StandaloneDistricts/chaos_skull_lava");
            var lavaShader = Shader.Find("Lostshard/Flowing Lava");
            if (source != null && lavaShader != null)
            {
                (lavaMesh, _) = AuthoredMesh.Read(source);
                lava = new Material(lavaShader) { name = "Skull molten streams" };
                var flows = new GameObject("Skull eye lava");
                flows.transform.SetParent(fortress.transform, false);
                flows.AddComponent<MeshFilter>().sharedMesh = lavaMesh;
                flows.AddComponent<MeshRenderer>().sharedMaterial = lava;
                for (var side = -1; side <= 1; side += 2)
                {
                    var light = new GameObject("Molten eye glow").AddComponent<Light>();
                    light.transform.SetParent(fortress.transform, false);
                    var baseY = (float)WorldTerrain.GroundAt(25.5, -38.1) - .85f;
                    light.transform.position = new Vector3(25.5f + side * 2.3f, baseY + 4.8f, -32.8f);
                    light.type = LightType.Point; light.color = new Color(1, .23f, .035f);
                    light.range = 6; light.intensity = 3;
                }
            }
            vertices.Clear(); triangles.Clear(); colors.Clear(); uv.Clear();
        }

        private static float Ground(Vector2 p) => (float)WorldTerrain.GroundAt(p.x, p.y);
        private static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out var c); return c; }
        private static readonly Color basalt = Hex("#614451"), edge = Hex("#80616A"),
            trim = Hex("#B77A54"), dark = Hex("#40303B");

        private void Wall(Vector2 a, Vector2 b)
        {
            var length = Vector2.Distance(a,b);
            var n = Mathf.CeilToInt(length / 3.1f);
            var dir = (b-a).normalized;
            var angle = Mathf.Atan2(dir.y, dir.x);
            for (var i = 0; i < n; i++)
            {
                var p = Vector2.Lerp(a,b,(i+.5f)/n);
                var g = Ground(p);
                var half = length / n / 2 + .045f;
                // Chamfered courses and offset buttresses keep the silhouette readable.
                Prism(p, g-2.2f, 8.3f, half, .72f, half, .62f, angle, basalt);
                Prism(p, g+4.8f, .28f, half+.04f, .70f, half+.04f, .70f, angle, trim);
                Prism(p, g+5.8f, .40f, half+.08f, .87f, half+.08f, .87f, angle, edge);
                for (var j = -1; j <= 1; j++)
                {
                    var q = p + dir * (j * half * .66f);
                    Prism(q, g+6.15f, .92f, .30f, .63f, .23f, .55f, angle, basalt);
                }
                var rib = p + dir * half;
                Prism(rib, g-2.1f, 6.8f, .48f, 1.08f, .28f, .83f, angle, edge);
                var normal = new Vector2(-dir.y, dir.x);
                foreach (var side in new[] {-1,1})
                {
                    var face = p + normal * (side * .70f);
                    Prism(face,g+1.20f,2.25f,.35f,.075f,.35f,.075f,angle,trim);
                    var inset = face + normal * (side * .065f);
                    Prism(inset,g+1.40f,1.88f,.23f,.035f,.23f,.035f,angle,dark);
                    Prism(face,g+3.45f,.48f,.35f,.075f,.06f,.075f,angle,edge);
                }
            }
        }

        private void Tower(Vector2 p)
        {
            var g = Ground(p);
            Prism(p,g-2.8f,2.0f,3.0f,3.0f,2.7f,2.7f,0,dark);
            Prism(p,g-.8f,9.2f,2.55f,2.55f,1.82f,1.82f,0,basalt);
            Prism(p,g+7.5f,.35f,2.12f,2.12f,2.12f,2.12f,0,trim);
            Prism(p,g+8.0f,.65f,2.35f,2.35f,2.35f,2.35f,0,edge);
            Prism(p,g+8.65f,2.5f,2.28f,2.28f,.18f,.18f,0,dark);
            Prism(p,g+11.1f,.6f,.22f,.22f,.06f,.06f,0,trim);
        }

        private void Hall(Vector2 p, float width, float depth)
        {
            var g = Ground(p);
            Prism(p, g-3, 3.35f, width+.35f, depth+.35f, width+.35f, depth+.35f, 0, dark);
            Prism(p, g+.35f, .20f, width+.42f, depth+.42f, width+.42f, depth+.42f, 0, edge);
            // Leave the front open between the two jambs.
            Prism(new Vector2(p.x-width+.26f,p.y),g+.55f,3.05f,.26f,depth,.26f,depth,0,basalt);
            Prism(new Vector2(p.x+width-.26f,p.y),g+.55f,3.05f,.26f,depth,.26f,depth,0,basalt);
            Prism(new Vector2(p.x,p.y-depth+.23f),g+.55f,3.05f,width,.23f,width,.23f,0,basalt);
            foreach (var side in new[] {-1,1})
            {
                var q = new Vector2(p.x+side*(width-.30f),p.y+depth-.25f);
                Prism(q,g+.55f,2.8f,.30f,.31f,.24f,.25f,0,edge);
                Prism(q,g+3.04f,.33f,.36f,.36f,.36f,.36f,0,trim);
            }
            Prism(p,g+3.38f,.34f,width+.23f,depth+.23f,width+.23f,depth+.23f,0,trim);
            Prism(p,g+3.72f,1.35f,width+.35f,depth+.35f,width*.68f,depth*.68f,0,dark);
            Prism(p,g+5.07f,1.16f,width*.68f,depth*.68f,.24f,depth*.32f,0,basalt);
            Prism(p,g+6.23f,.55f,.24f,depth*.32f,.07f,depth*.20f,0,trim);
        }

        // Eight-sided chamfered cross sections, tapered between courses.
        private void Prism(Vector2 center, float y, float h, float ax, float az, float bx, float bz, float angle, Color color)
        {
            var bottom = Ring(center,y,ax,az,angle);
            var top = Ring(center,y+h,bx,bz,angle);
            for (var i = 0; i < 8; i++)
            {
                var j = (i+1)%8;
                Quad(bottom[i],top[i],top[j],bottom[j],color);
                Triangle(new Vector3(center.x,y+h,center.y),top[j],top[i],color);
            }
        }

        private static Vector3[] Ring(Vector2 c, float y, float x, float z, float a)
        {
            var k = .26f;
            var points = new[] { new Vector2(-x+k*x,-z),new Vector2(x-k*x,-z),
                new Vector2(x,-z+k*z),new Vector2(x,z-k*z),new Vector2(x-k*x,z),
                new Vector2(-x+k*x,z),new Vector2(-x,z-k*z),new Vector2(-x,-z+k*z) };
            var result = new Vector3[8];
            var cs = Mathf.Cos(a); var sn = Mathf.Sin(a);
            for (var i=0;i<8;i++)
                result[i] = new Vector3(c.x+points[i].x*cs-points[i].y*sn,y,c.y+points[i].x*sn+points[i].y*cs);
            return result;
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        { Triangle(a,b,c,color); Triangle(a,c,d,color); }
        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            var normal = Vector3.Cross(b-a,c-a);
            var n = vertices.Count;
            foreach (var p in new[] {a,b,c})
            {
                vertices.Add(p); colors.Add(color);
                uv.Add(Mathf.Abs(normal.y) > Mathf.Abs(normal.x)+Mathf.Abs(normal.z)
                    ? new Vector2(p.x,p.z)*.35f
                    : Mathf.Abs(normal.x)>Mathf.Abs(normal.z) ? new Vector2(p.z,p.y)*.35f : new Vector2(p.x,p.y)*.35f);
            }
            triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2);
        }

        private static Texture2D StoneGrain()
        {
            const int size=128;
            var tex = new Texture2D(size,size,TextureFormat.RGBA32,true) { wrapMode=TextureWrapMode.Repeat, name="Basalt grain" };
            var pixels = new Color[size*size];
            for (var y=0;y<size;y++)
            for (var x=0;x<size;x++)
            {
                var coarse = Mathf.PerlinNoise(x*.046f,y*.07f);
                var fine = Mathf.PerlinNoise(x*.39f,y*.39f);
                var seam = Mathf.Abs(Mathf.Sin(y*.29f+coarse*4));
                var v = Mathf.Clamp01(.71f+.19f*coarse+.10f*fine-(seam < .08f ? .12f : 0));
                pixels[y*size+x] = new Color(v,v*.97f,v*.96f);
            }
            tex.SetPixels(pixels); tex.Apply(); return tex;
        }

        private void OnDestroy()
        {
            if (fortress != null) Destroy(fortress);
            if (stoneMesh != null) Destroy(stoneMesh);
            if (lavaMesh != null) Destroy(lavaMesh);
            if (stone != null) Destroy(stone);
            if (lava != null) Destroy(lava);
            if (grain != null) Destroy(grain);
        }
    }
}

