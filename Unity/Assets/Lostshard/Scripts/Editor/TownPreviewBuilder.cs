using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class TownPreviewBuilder
    {
        private const string Generated = "Assets/Lostshard/Generated/TownAssets";
        private const string Skull = "Assets/Lostshard/Environment/Chaos/Chaos_SkullEntrance.prefab";
        private static int missing;

        [MenuItem("Lostshard/Town Previews/Order")]
        public static void Order() => Preview(true, false);

        [MenuItem("Lostshard/Town Previews/Chaos")]
        public static void Chaos() => Preview(false, true);

        [MenuItem("Lostshard/Town Previews/Both")]
        public static void Both() => Preview(true, true);

        [MenuItem("Lostshard/Town Previews/Both in separate scene")]
        public static void BothSeparate() => Preview(true, true, true);

        private static void Preview(bool order, bool chaos, bool additive = false)
        {
            if (!additive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, additive ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            missing = 0;
            // Keep each additive preview clear of all currently loaded town scenes.
            float previewZ = additive ? 200 : 0;
            if (additive)
            {
                bool occupied;
                do
                {
                    occupied = false;
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                    foreach (var root in SceneManager.GetSceneAt(i).GetRootGameObjects())
                        if ((root.name == "Order_Town" || root.name == "Chaos_Town") &&
                            Mathf.Abs(root.transform.position.z - previewZ) < 120) occupied = true;
                    if (occupied) previewZ += 200;
                } while (occupied);
            }
            if (order) BuildOrder(new Vector3(chaos ? -55 : 0, 0, previewZ));
            if (chaos) BuildChaos(new Vector3(order ? 55 : 0, 0, previewZ));
            TownPreviewLighting.Apply(scene);
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/Lostshard/TownPreview.unity");
            EditorSceneManager.SaveScene(scene, path);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == (order ? "Order_Town" : "Chaos_Town")) Selection.activeGameObject = root;
            if (SceneView.lastActiveSceneView != null && Selection.activeGameObject != null)
                SceneView.lastActiveSceneView.FrameSelected();
            Debug.Log($"Town preview saved at {path}. Missing prefab placements: {missing}.");
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static void Place(Transform parent, string town, string name, Vector3 position,
            float width = 0, float yaw = 0)
        {
            var path = $"{Generated}_HQ/{town}/{name}/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null && town == "Order" && name == "Bank")
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArchitecturalReplacements.BankPath);
            if (prefab == null && town == "Chaos" && name == "Torch")
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArchitecturalReplacements.TorchPath);
            if (prefab == null)
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Generated}/{town}/{name}/{name}.prefab");
            if (prefab == null && town == "Chaos" && name == "Skull_Entrance")
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Skull);
            if (prefab == null) { missing++; return; }

            // A placement parent preserves the prefab's authored transform.
            var placement = new GameObject(name).transform;
            placement.SetParent(parent, false);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(placement, false);
            var bounds = BoundsOf(instance);
            if (bounds.size == Vector3.zero) { Object.DestroyImmediate(placement.gameObject); missing++; return; }
            // Wall and road sections run along local X in the preview.
            var align = bounds.size.z > bounds.size.x ? 90 : 0;
            if (width > 0)
            {
                var longest = Mathf.Max(bounds.size.x, bounds.size.z);
                if (longest > 0) placement.localScale = Vector3.one * (width / longest);
            }
            placement.localRotation = Quaternion.Euler(0, yaw + align, 0);
            bounds = BoundsOf(instance);
            var target = parent.TransformPoint(position);
            var offset = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            placement.position += target - offset;
        }

        private static Bounds BoundsOf(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static Transform TownRoot(Vector3 origin, string name)
        {
            var root = Group(null, name);
            root.position = origin;
            return root;
        }

        private static Transform PlaceSized(Transform parent, string town, string asset, Vector3 position,
            float width, float height, float yaw = 0, bool uniform = false)
        {
            var plot = Group(parent, asset + " placement");
            plot.localPosition = position;
            Place(plot, town, asset, Vector3.zero, width);
            if (plot.childCount == 0) { Object.DestroyImmediate(plot.gameObject); return null; }
            float actual = BoundsOf(plot.gameObject).size.y;
            if (actual > 0 && height > 0)
            {
                float factor = height / actual;
                plot.localScale = uniform ? Vector3.one * factor : new Vector3(1, factor, 1);
            }
            plot.localRotation = Quaternion.Euler(0, yaw, 0);
            return plot;
        }

        private static void Building(Transform parent, string town, string asset, Vector3 position, float width, float yaw)
        {
            var plot = Group(parent, asset + " plot");
            plot.localPosition = position;
            Place(plot, town, asset, Vector3.zero, width);
            if (plot.childCount == 0) { Object.DestroyImmediate(plot.gameObject); return; }
            if (town == "Order" && asset == "Bank")
                TownLayoutArt.BankDetails(plot, BoundsOf(plot.gameObject));
            plot.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        private static void StairFlight(Transform parent, string asset, Vector3 side)
        {
            var flight = Group(parent, asset + " flight");
            Place(flight, "Order", asset, Vector3.zero, 5.8f);
            if (flight.childCount == 0) { Object.DestroyImmediate(flight.gameObject); return; }
            var bounds = BoundsOf(flight.gameObject);
            var points = new System.Collections.Generic.List<Vector3>();
            foreach (var filter in flight.GetComponentsInChildren<MeshFilter>())
            {
                var vertices = filter.sharedMesh.vertices;
                for (int i = 0; i < vertices.Length; i += 8)
                    points.Add(flight.InverseTransformPoint(filter.transform.TransformPoint(vertices[i])));
            }
            if (points.Count == 0) return;
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            foreach (var point in points) { low = Mathf.Min(low, point.y); high = Mathf.Max(high, point.y); }
            Vector3 top = Vector3.zero, bottom = Vector3.zero;
            int tops = 0, bottoms = 0;
            foreach (var point in points)
            {
                if (point.y > high - (high - low) * 0.20f) { top += point; tops++; }
                if (point.y < low + (high - low) * 0.20f) { bottom += point; bottoms++; }
            }
            if (tops == 0 || bottoms == 0) return;
            top /= tops; bottom /= bottoms;
            var direction = top - bottom; direction.y = 0;
            flight.localScale = new Vector3(1, 5.4f / Mathf.Max(bounds.size.y, 0.01f), 1);
            flight.localRotation = Quaternion.Euler(0, Vector3.SignedAngle(direction, -side, Vector3.up), 0);
            var offset = flight.localRotation * Vector3.Scale(top, flight.localScale);
            flight.localPosition = side * 2.4f - new Vector3(offset.x, 0, offset.z);
        }

        private static void DecoratedSpiral(Transform parent)
        {
            TownMonumentArt.OrderCenter(parent);
        }

        private static void BuildOrder(Vector3 origin)
        {
            var root = TownRoot(origin, "Order_Town");
            var ground = Group(root, "Town foundation");
            TownLayoutArt.Part(ground, "Stone terrace", PrimitiveType.Cube, new Vector3(0, -0.28f, 0),
                new Vector3(66, 0.56f, 66), TownLayoutArt.Terrace(false));
            var walls = Group(root, "Perimeter");
            var gates = Group(root, "Gates");
            const float edge = 32;
            var detailsForWalls = Group(root, "Wall lanterns");
            for (int side = 0; side < 4; side++)
            {
                var rotation = Quaternion.Euler(0, side * 90, 0);
                for (int direction = -1; direction <= 1; direction += 2)
                for (int i = 0; i < 4; i++)
                {
                    float x = direction * (5 + 6.75f * (i + 0.5f));
                    TownLayoutArt.OrderWall(walls, rotation * new Vector3(x, 0, edge), 6.75f, side * 90);
                    if (i % 2 == 0)
                        TownMonumentArt.WallLantern(detailsForWalls, rotation * new Vector3(x, 3.15f, edge - 1.21f), side * 90 + 180);
                    PlaceSized(walls, "Order", "Wall_Straight", rotation * new Vector3(x, 5.2f, edge),
                        6.75f, 4.3f, side * 90);
                }
                PlaceSized(gates, "Order", "Gate", rotation * new Vector3(0, 0, edge), 10, 10.2f, side * 90);
            }
            foreach (var x in new[] { -edge, edge })
            foreach (var z in new[] { -edge, edge })
                PlaceSized(walls, "Order", "CornerTower", new Vector3(x, 0, z), 8, 12.5f);

            var roads = Group(root, "Roads");
            for (int side = 0; side < 4; side++)
                TownLayoutArt.OrderApproach(roads, side * 90);
            for (int d = -28; d <= 28; d += 4)
            {
                if (Mathf.Abs(d) < 8) continue;
                Place(roads, "Order", "Road_Straight", new Vector3(0, 0.02f, d), 4, 90);
                Place(roads, "Order", "Road_Straight", new Vector3(d, 0.02f, 0), 4);
            }

            var buildings = Group(root, "Buildings");
            Building(buildings, "Order", "Bank", new Vector3(18, 0, 13), 10, -90);
            Building(buildings, "Order", "WelcomeHall", new Vector3(-18, 0, 15), 12, 90);
            Building(buildings, "Order", "GuardHouse", new Vector3(19, 0, -17), 7, 180);
            Building(buildings, "Order", "Cottage", new Vector3(-16, 0, -16), 7, 0);
            Building(buildings, "Order", "Cottage", new Vector3(-25, 0, -24), 6, -90);
            var market = Group(root, "Market");
            for (int i = 0; i < 3; i++)
            {
                Place(market, "Order", "Market_Stall", new Vector3(-9 - i * 6, 0, -8), 3);
            }
            var spiral = Group(root, "CentralSpiral");
            DecoratedSpiral(spiral);

            var details = Group(root, "Decorations");
            foreach (var p in new[] { new Vector3(-7, 0, 11), new Vector3(-7, 0, 17) })
                Place(details, "Order", "Bench", p, 2, 90);
            foreach (var p in new[] { new Vector3(7, 0, -12), new Vector3(7, 0, -18) })
                Place(details, "Order", "Bench", p, 2, -90);
            var foliage = Group(root, "Foliage");
            Place(foliage, "Order", "Garden_Bed", new Vector3(9, 0, 22), 3);
            Place(foliage, "Order", "Garden_Bed", new Vector3(-9, 0, -22), 3);
            var markers = Group(root, "GameplayMarkers");
            Marker(markers, "Spawn_Order", new Vector3(0, 0, 15));
            Marker(markers, "Bank_Approach", new Vector3(9, 0, 13));
            Marker(markers, "Market_Approach", new Vector3(12, 0, 4));
            for (int side = 0; side < 4; side++)
                Marker(markers, "Gate_Approach_" + side, Quaternion.Euler(0, side * 90, 0) * new Vector3(0, 0, 36));
        }

        private static void ChaosHouse(Transform parent, string title, Vector3 position, float yaw)
        {
            var house = Group(parent, title);
            house.localPosition = position;
            TownLayoutArt.Part(house, "Foundation", PrimitiveType.Cube, new Vector3(0, -0.08f, 0),
                new Vector3(6.5f, 0.25f, 6.5f), TownLayoutArt.Dark);
            PlaceSized(house, "Chaos", "Hall_Wall", new Vector3(0, 0, -2.8f), 6, 4.1f);
            PlaceSized(house, "Chaos", "Hall_Wall", new Vector3(-2.8f, 0, 0), 6, 4.1f, 90);
            PlaceSized(house, "Chaos", "Hall_Wall", new Vector3(2.8f, 0, 0), 6, 4.1f, 90);
            foreach (float x in new[] { -2.7f, 2.7f })
                TownLayoutArt.Part(house, "Front post", PrimitiveType.Cube, new Vector3(x, 2, 2.7f),
                    new Vector3(0.4f, 4, 0.4f), TownLayoutArt.Timber);
            TownLayoutArt.Part(house, "Front lintel", PrimitiveType.Cube, new Vector3(0, 3.95f, 2.7f),
                new Vector3(5.9f, 0.35f, 0.45f), TownLayoutArt.Timber);
            TownLayoutArt.CinderRoof(house, 6.2f, 6.2f, 4);
            house.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        private static void BuildChaos(Vector3 origin)
        {
            var root = TownRoot(origin, "Chaos_Town");
            var ground = Group(root, "Town foundation");
            TownMonumentArt.ChaosCavern(root);
            TownLayoutArt.Part(ground, "Basalt terrace", PrimitiveType.Cube, new Vector3(0, -0.25f, 0),
                new Vector3(66, 0.5f, 66), TownLayoutArt.Terrace(true));
            var walls = Group(root, "Perimeter");
            for (int side = 0; side < 4; side++)
            {
                var rotation = Quaternion.Euler(0, side * 90, 0);
                for (int direction = -1; direction <= 1; direction += 2)
                for (int i = 0; i < 5; i++)
                {
                    float x = direction * (4.1f + 5.58f * (i + 0.5f));
                    var wall = PlaceSized(walls, "Chaos", "Hall_Wall", rotation * new Vector3(x, 0, 32),
                        5.58f, 6.5f, side * 90);
                    if (wall != null && i % 2 == 0)
                    {
                        var bounds = BoundsOf(wall.gameObject);
                        var outward = rotation * Vector3.forward;
                        float depth = Mathf.Abs(outward.x)*bounds.extents.x + Mathf.Abs(outward.z)*bounds.extents.z;
                        var face = bounds.center - outward*(depth-0.02f);
                        face.y = bounds.min.y + 3.1f;
                        TownMonumentArt.WallLantern(walls, walls.InverseTransformPoint(face), side*90+180);
                    }
                }
            }
            foreach (float x in new[] { -32f, 32f })
            foreach (float z in new[] { -32f, 32f })
                PlaceSized(walls, "Chaos", "CornerTower", new Vector3(x, 0, z), 9, 10.2f);
            var gates = Group(root, "Gates");
            for (int side = 0; side < 4; side++)
            {
                var rotation = Quaternion.Euler(0, side*90, 0);
                PlaceSized(gates, "Chaos", "Skull_Entrance", rotation * new Vector3(0, 0, 32),
                    10, 8.5f, side*90+180);
            }
            var streets = Group(root, "Streets");
            for (int side = 0; side < 4; side++)
            {
                TownLayoutArt.ChaosStreet(streets, Quaternion.Euler(0, side * 90, 0));
                TownLayoutArt.ChaosApproach(streets, side * 90);
            }
            var cakeCourt = Group(root, "Cake Tree Court");
            TownLayoutArt.Part(cakeCourt, "Court steps", PrimitiveType.Cylinder, new Vector3(0, -0.02f, 0),
                new Vector3(11, 0.16f, 11), TownLayoutArt.BasaltBlock);
            TownLayoutArt.Part(cakeCourt, "Court trim", PrimitiveType.Cylinder, new Vector3(0, 0.18f, 0),
                new Vector3(9.6f, 0.06f, 9.6f), TownLayoutArt.LimestoneBlock);
            TownLayoutArt.Part(cakeCourt, "Tree dais", PrimitiveType.Cylinder, new Vector3(0, 0.40f, 0),
                new Vector3(9.2f, 0.16f, 9.2f), TownLayoutArt.Terrace(true));
            Place(cakeCourt, "Chaos", "Cake_Tree", new Vector3(0, 0.57f, 0), 8.5f);
            var buildings = Group(root, "Buildings");
            ChaosHouse(buildings, "Cinder Bank", new Vector3(-16, 0, -14), 90);
            ChaosHouse(buildings, "Ash Forge", new Vector3(16, 0, 14), -90);
            ChaosHouse(buildings, "Cinder Den", new Vector3(-16, 0, 15), 90);
            ChaosHouse(buildings, "Lookout", new Vector3(19, 0, -17), -90);
            Place(buildings, "Chaos", "Bank_Counter", new Vector3(-16, 0, -14), 3, 90);
            Place(buildings, "Chaos", "Forge", new Vector3(16, 0, 14), 4, -90);
            var market = Group(root, "Market");
            for (int i = 0; i < 3; i++)
                Place(market, "Chaos", "Vendor_Stall", new Vector3(8 + i * 6, 0, -7), 3, 180);
            var shrine = Group(root, "Shrine court");
            Place(shrine, "Chaos", "Atonement_Shrine", new Vector3(-9, 0, 23), 4, 90);
            var details = Group(root, "Decorations");
            Place(details, "Chaos", "Barrels", new Vector3(23, 0, 14), 2);
            Place(details, "Chaos", "Anvil", new Vector3(12, 0, 14), 2);
            var markers = Group(root, "GameplayMarkers");
            Marker(markers, "Skull_Arrival", new Vector3(0, 0, -36));
            Marker(markers, "Rear_Arrival", new Vector3(0, 0, 36));
            Marker(markers, "Bank_Approach", new Vector3(-8, 0, -14));
            Marker(markers, "Forge_Approach", new Vector3(8, 0, 14));
        }
        private static void Marker(Transform parent, string name, Vector3 position)
        {
            Group(parent, name).localPosition = position;
        }

        [MenuItem("Lostshard/Town Previews/Save selected town as prefab")]
        private static void SaveSelected()
        {
            var selected = Selection.activeGameObject;
            if (selected == null || (selected.name != "Order_Town" && selected.name != "Chaos_Town"))
            {
                EditorUtility.DisplayDialog("Town preview", "Select Order_Town or Chaos_Town in the Hierarchy first.", "OK");
                return;
            }
            var path = EditorUtility.SaveFilePanelInProject("Save town prefab", selected.name, "prefab", "Choose a prefab location.");
            if (string.IsNullOrEmpty(path)) return;
            PrefabUtility.SaveAsPrefabAsset(selected, path);
            AssetDatabase.SaveAssets();
        }
    }
}


