using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Lostshard.UnityGame.Editor
{
    public static class OrderFeelSetup
    {
        private const string Folder = "Assets/Lostshard/Art/Order";
        [MenuItem("Lostshard/Order/Apply feedback and garden polish")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            var town = GameObject.Find("Order - authored");
            if (town == null) throw new InvalidOperationException("Open Lostshard Playtest first.");
            Signs(town); GatePaths(town); Garden(town); SceneCollisions(town); Interface(); Hands(); ExportDecorCollision(town);
            PrefabUtility.ApplyPrefabInstance(town, InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(town.scene); EditorSceneManager.SaveScene(town.scene);
        }
        private static Material Material(string name, string shader, Color color)
        {
            var path = Folder + "/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader); m.color = color; EditorUtility.SetDirty(m); return m;
        }
        private static void Signs(GameObject town)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var mat = Material("Depth tested lettering", "Lostshard/World Sign", Color.white);
            font.RequestCharactersInTexture("ORDER WELCOME BANK ARCANIST David Harry Chuck Stewie", 64);
            mat.mainTexture = font.material.mainTexture;
            var backing = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Slate roof.mat");
            foreach (var text in town.transform.Find("Editable signs").GetComponentsInChildren<TextMesh>(true))
            {
                if(text.name=="Arcanist sign")text.transform.position=new Vector3(-20,5.3f,63.35f);
                if (text.name.StartsWith("Order gate"))
                {
                    var index = int.Parse(text.name.Substring("Order gate ".Length));
                    var sx = index < 2 ? -1 : 1; var sz = index % 2 == 0 ? -1 : 1;
                    var outward = new Vector3(sx, 0, sz).normalized;
                    text.transform.position = new Vector3(2.5f + sx * 37.7f, 6.0f, 44.3f + sz * 37.7f);
                    text.transform.rotation = Quaternion.LookRotation(-outward);
                    Physics.SyncTransforms();
                    var wall = Physics.RaycastAll(text.transform.position + outward * 15, -outward, 30,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(h => h.collider.name.StartsWith("Order perimeter")).OrderBy(h => h.distance).FirstOrDefault();
                    if (wall.collider != null) text.transform.position = wall.point + outward * .08f;
                }
                var renderer = text.GetComponent<MeshRenderer>(); renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var old = text.transform.Find("Solid sign backing");
                var plaque = old != null ? old.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
                plaque.name = "Solid sign backing"; plaque.transform.SetParent(text.transform, false);
                plaque.transform.localPosition = new Vector3(0, 0, .055f);
                plaque.transform.localRotation = Quaternion.identity;
                // Legacy TextMesh uses characterSize to convert its font glyph metrics to world units.
                var width = text.text.Length * text.characterSize * 7.4f + .20f;
                var height = text.characterSize * 11.5f + .14f;
                plaque.transform.localScale = new Vector3(width, height, .075f);
                plaque.GetComponent<Renderer>().sharedMaterial = backing;
                var plaqueCollider=plaque.GetComponent<Collider>();if(plaqueCollider!=null)plaqueCollider.enabled=false;
            }
        }
        private static GameObject Primitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool solid = false)
        {
            var old = parent.Find(name);
            var go = old != null ? old.gameObject : GameObject.CreatePrimitive(type);
            go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            var collider = go.GetComponent<Collider>();
            if (solid && type == PrimitiveType.Cylinder && collider is CapsuleCollider)
            {
                UnityEngine.Object.DestroyImmediate(collider);
                var meshCollider = go.AddComponent<MeshCollider>(); meshCollider.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh; collider = meshCollider;
            }
            if (collider != null) collider.enabled = solid;
            return go;
        }
        private static void Garden(GameObject town)
        {
            foreach (var r in town.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name.StartsWith("Terrace evergreen")) r.enabled = false;
            var old = town.transform.Find("Upper garden trees");
            var garden = old != null ? old : new GameObject("Upper garden trees").transform;
            garden.SetParent(town.transform, false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Environment/ImportedAdaptations/Polytope Fruit Tree URP.prefab");
            var soil = Material("Planter soil", "Universal Render Pipeline/Lit", new Color(.22f,.16f,.10f));
            var stone = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/Pale trim.mat");
            for (var i = 0; i < 3; i++)
            {
                var angle = (30 + 120 * i) * Mathf.Deg2Rad;
                var p = new Vector3(2.5f + 6.65f * Mathf.Cos(angle), 14.6f, 44.3f + 6.65f * Mathf.Sin(angle));
                Primitive(garden, "Planter " + i, PrimitiveType.Cylinder, p + Vector3.up * .10f, new Vector3(1.5f,.10f,1.5f), stone, true);
                Primitive(garden, "Soil " + i, PrimitiveType.Cylinder, p + Vector3.up * .205f, new Vector3(1.35f,.015f,1.35f), soil);
                if (prefab == null || garden.Find("Garden tree " + i) != null) continue;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, garden);
                tree.name = "Garden tree " + i; tree.transform.rotation = Quaternion.Euler(0, i * 137, 0);
                var renderers = tree.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                tree.transform.localScale *= 5.7f / Mathf.Max(.1f, bounds.size.y);
                bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                tree.transform.position += p + Vector3.up * .23f - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                Trunk(tree);
            }
            var water = Material("Spiral waterfall", "Lostshard/Garden Waterfall", new Color(.24f,.62f,.77f,.76f));
            var fall = Primitive(garden, "Waterfall down spiral centre", PrimitiveType.Cylinder, new Vector3(2.5f,7.96f,44.3f), new Vector3(1.38f,6.62f,1.38f), water);
            fall.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Primitive(garden, "Waterfall crown basin", PrimitiveType.Cylinder, new Vector3(2.5f,14.59f,44.3f), new Vector3(2.1f,.065f,2.1f), stone);
            Primitive(garden, "Waterfall crown water", PrimitiveType.Cylinder, new Vector3(2.5f,14.66f,44.3f), new Vector3(1.9f,.012f,1.9f), water);
        }
        private static void GatePaths(GameObject town)
        {
            for(var i=0;i<4;i++)
            {
                var sx=i<2?-1:1;var sz=i%2==0?-1:1;var direction=new Vector3(sx,0,sz).normalized;var side=new Vector3(-direction.z,0,direction.x)*1.5f;
                var a=new Vector3(2.5f+sx*35.5f,.745f,44.3f+sz*35.5f);var b=new Vector3(2.5f+sx*42,.745f,44.3f+sz*42);
                var mesh=new Mesh{name="Gate threshold path "+i,vertices=new[]{a-side,a+side,b-side,b+side},triangles=new[]{0,1,2,1,3,2}};mesh.RecalculateNormals();mesh.RecalculateBounds();
                var path=Folder+"/Gate threshold "+i+".asset";var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(stored!=null){EditorUtility.CopySerialized(mesh,stored);UnityEngine.Object.DestroyImmediate(mesh);mesh=stored;EditorUtility.SetDirty(mesh);}else AssetDatabase.CreateAsset(mesh,path);
                var old=town.transform.Find(mesh.name);var go=old!=null?old.gameObject:new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));go.transform.SetParent(town.transform,false);
                go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshCollider>().sharedMesh=mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/Pale trim.mat");
            }
        }
        private static void Trunk(GameObject tree)
        {
            foreach (var existingCollider in tree.GetComponentsInChildren<Collider>()) existingCollider.enabled = false;
            var croot = tree.transform.Find("Solid trunk");
            var go = croot != null ? croot.gameObject : new GameObject("Solid trunk", typeof(CapsuleCollider));
            go.transform.SetParent(tree.transform, false); go.transform.position = tree.transform.position;
            var c = go.GetComponent<CapsuleCollider>();
            var scale = Mathf.Max(.001f, go.transform.lossyScale.x);
            c.radius = .30f / scale; c.height = 3 / scale; c.center = Vector3.up * (1.5f / scale); c.enabled = true; c.isTrigger = false;
        }
        private static void SceneCollisions(GameObject town)
        {
            var garden = town.transform.Find("Editable garden trees");
            if (garden != null) foreach (Transform tree in garden) Trunk(tree.gameObject);
            foreach (var mesh in town.transform.Find("Editable architecture").GetComponentsInChildren<MeshFilter>())
                if (mesh.name.StartsWith("Magic shop rock") || mesh.name.StartsWith("Round planter"))
                {
                    // Preserve a full-width approach between the now-solid rock clusters.
                    if(mesh.name is "Magic shop rock.006" or "Magic shop rock.007" or "Magic shop rock.008")
                    {var p=mesh.transform.position;p.x=mesh.name=="Magic shop rock.006"?-23.5f:-16.4f;mesh.transform.position=p;}
                    var collider = mesh.GetComponent<MeshCollider>(); if (collider == null) collider = mesh.gameObject.AddComponent<MeshCollider>(); collider.sharedMesh = mesh.sharedMesh; collider.enabled = true;
                }
            var resources = GameObject.Find("Editable wilderness resources");
            if (resources != null) foreach (Transform node in resources.transform) EnvironmentCollision.MakeSolid(node.gameObject);
        }
        public static void ExportDecorCollision(GameObject town)
        {
            Physics.SyncTransforms();
            var columns = new List<(int x,int z,float bottom,float top)>();
            var colliders = town.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && c.GetComponentInParent<ResourceNodeView>()==null &&
                (c.name == "Solid trunk" || c.name.StartsWith("Planter ") || c.name.StartsWith("Magic shop rock") || c.name.StartsWith("Round planter") || c.name.Contains("guard barrier")));
            foreach(var collider in colliders)
            {
                var b=collider.bounds;
                for(var x=Mathf.FloorToInt(b.min.x*4);x<=Mathf.FloorToInt(b.max.x*4);x++)
                for(var z=Mathf.FloorToInt(b.min.z*4);z<=Mathf.FloorToInt(b.max.z*4);z++)
                {
                    var p=new Vector3((x+.5f)*.25f,b.max.y+1,(z+.5f)*.25f);
                    if(collider.name.Contains("guard barrier"))
                    {
                        var center=new Vector3(p.x,b.center.y,p.z);var close=collider.ClosestPoint(center);
                        if(new Vector2(close.x-center.x,close.z-center.z).sqrMagnitude<.18f*.18f)columns.Add((x,z,b.min.y,b.max.y));
                        continue;
                    }
                    if(!collider.Raycast(new Ray(p,Vector3.down),out var top,b.size.y+2))continue;
                    p.y=b.min.y-1;
                    if(!collider.Raycast(new Ray(p,Vector3.up),out var bottom,b.size.y+2))continue;
                    columns.Add((x,z,bottom.point.y,top.point.y));
                }
            }
            var path=Path.GetFullPath("../protocol/Assets/order-decor-collision.bin");
            using(var writer=new BinaryWriter(File.Create(path)))
            {
                writer.Write(columns.Count);
                foreach(var c in columns){writer.Write(c.x);writer.Write(c.z);writer.Write(c.bottom);writer.Write(c.top);}
            }
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var existing = parent.Find(name);
            var r = existing != null ? (RectTransform)existing : new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = position; r.sizeDelta = size; return r;
        }
        private static Text Text(RectTransform rect, string value, int size)
        {
            var t = rect.GetComponent<Text>(); if (t == null) t = rect.gameObject.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.text = value; t.fontSize = size; t.color = new Color(.93f,.95f,.91f);
            t.raycastTarget = false; t.supportRichText = false; t.alignment = TextAnchor.LowerLeft; return t;
        }
        private static void Field(UnityEngine.Object obj, string name, UnityEngine.Object value)
        { var so = new SerializedObject(obj); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Interface()
        {
            var controller = UnityEngine.Object.FindFirstObjectByType<GameplayUIController>(FindObjectsInactive.Include);
            var canvas = controller.GetComponentInParent<Canvas>();
            var panel = Rect("Public chat history", canvas.transform, Vector2.zero, Vector2.zero, new Vector2(20,160), new Vector2(640,200));
            var group = panel.GetComponent<CanvasGroup>(); if (group == null) group = panel.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            var bg = panel.GetComponent<Image>(); if (bg == null) bg = panel.gameObject.AddComponent<Image>(); bg.color = new Color(.025f,.04f,.045f,.52f); bg.raycastTarget = false;
            var text = Text(Rect("Messages", panel, Vector2.zero, Vector2.zero, new Vector2(12,10), new Vector2(616,180)), "", 17);
            var shadow = text.GetComponent<Shadow>(); if (shadow == null) shadow = text.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0,0,0,.8f); shadow.effectDistance = new Vector2(1,-1);
            Field(controller,"gameplay",UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>()); Field(controller,"chatHistory",text); Field(controller,"historyGroup",group);
            var so = new SerializedObject(controller);
            var input = (InputField)so.FindProperty("chatInput").objectReferenceValue;
            var chatPanel = (GameObject)so.FindProperty("chatPanel").objectReferenceValue;
            var r = (RectTransform)chatPanel.transform; r.anchorMin = r.anchorMax = r.pivot = Vector2.zero; r.anchoredPosition = new Vector2(20,114); r.sizeDelta = new Vector2(640,38);
            var ir = (RectTransform)input.transform; ir.anchorMin = Vector2.zero; ir.anchorMax = Vector2.one; ir.offsetMin = new Vector2(8,3); ir.offsetMax = new Vector2(-8,-3);
            input.textComponent.supportRichText = false; input.textComponent.fontSize = 17;
            input.textComponent.color = new Color(.93f,.95f,.91f);
            var inputBackground=input.GetComponent<Image>();if(inputBackground!=null)inputBackground.color=new Color(.04f,.075f,.085f,.94f);
            input.selectionColor=new Color(.28f,.50f,.65f,.6f);input.caretColor=new Color(.93f,.95f,.91f);input.customCaretColor=true;
            if(input.placeholder is Text placeholder) placeholder.text = "Message everyone…  Enter to send · Esc to close";
            var gathering = canvas.GetComponent<GatheringFeedback>(); if (gathering == null) gathering = canvas.gameObject.AddComponent<GatheringFeedback>();
            var feedback = Rect("Gathering progress",canvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,120),new Vector2(260,50));
            var fillBg = feedback.GetComponent<Image>(); if (fillBg == null) fillBg = feedback.gameObject.AddComponent<Image>(); fillBg.color = new Color(.04f,.08f,.09f,.85f);fillBg.raycastTarget=false;
            var label = Text(Rect("Hits", feedback, Vector2.zero,Vector2.zero,new Vector2(12,18),new Vector2(236,28)),"Tree · 0 / 6 hits",16);label.alignment=TextAnchor.MiddleCenter;
            var bar = Rect("Progress",feedback,Vector2.zero,Vector2.zero,new Vector2(12,8),new Vector2(236,5));
            var image = bar.GetComponent<Image>(); if (image == null) image = bar.gameObject.AddComponent<Image>(); image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Lostshard/UI/Inventory/Rounded panel.png");image.type=Image.Type.Filled;image.fillMethod=Image.FillMethod.Horizontal;image.color=new Color(.72f,.78f,.36f);image.raycastTarget=false;
            Field(gathering,"aim",UnityEngine.Object.FindFirstObjectByType<PlayerCameraRig>().GetComponent<Camera>());Field(gathering,"session",UnityEngine.Object.FindFirstObjectByType<GameplaySession>());
            Field(gathering,"panel",feedback.gameObject);Field(gathering,"label",label);Field(gathering,"progress",image);
            panel.gameObject.SetActive(true);feedback.gameObject.SetActive(false);chatPanel.SetActive(false);
        }
        private static void Hands()
        {
            var rig = UnityEngine.Object.FindFirstObjectByType<PlayerCameraRig>(FindObjectsInactive.Include);
            var old = rig.transform.Find("First person presentation");
            var root = old != null ? old : new GameObject("First person presentation").transform; root.SetParent(rig.transform,false);
            var controller = root.GetComponent<FirstPersonHands>(); if (controller == null) controller = root.gameObject.AddComponent<FirstPersonHands>();
            var previous = root.Find("Replaceable skeleton hand");
            var hand = previous != null ? previous : new GameObject("Replaceable skeleton hand").transform; hand.SetParent(root,false);hand.localPosition=new Vector3(.28f,-.16f,.43f);hand.localRotation=Quaternion.Euler(-12,-12,-12);
            var bone=Material("First person ivory", "Universal Render Pipeline/Lit",new Color(.87f,.75f,.53f));bone.SetFloat("_Smoothness",.34f);bone.EnableKeyword("_EMISSION");bone.SetColor("_EmissionColor",new Color(.15f,.12f,.07f));
            Primitive(hand,"Palm",PrimitiveType.Sphere,Vector3.zero,new Vector3(.115f,.085f,.13f),bone);
            for(var i=0;i<2;i++)Primitive(hand,"Forearm bone "+i,PrimitiveType.Capsule,new Vector3((i-.5f)*.052f,-.075f,-.12f),new Vector3(.027f,.12f,.027f),bone).transform.localRotation=Quaternion.Euler(52,0,0);
            for(var i=0;i<4;i++)
            {
                Primitive(hand,"Knuckle "+i,PrimitiveType.Sphere,new Vector3(-.043f+i*.028f,.026f,.054f),new Vector3(.035f,.038f,.04f),bone);
                Primitive(hand,"Curled finger "+i,PrimitiveType.Capsule,new Vector3(-.043f+i*.028f,-.004f,.079f),new Vector3(.024f,.034f,.024f),bone).transform.localRotation=Quaternion.Euler(-18,0,0);
            }
            Primitive(hand,"Thumb",PrimitiveType.Capsule,new Vector3(-.065f,.008f,.017f),new Vector3(.029f,.045f,.029f),bone).transform.localRotation=Quaternion.Euler(15,0,-45);
            foreach(var t in hand.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
            foreach(var renderer in hand.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=ShadowCastingMode.Off;
            Field(controller,"hand",hand);Field(controller,"cameraRig",rig);Field(controller,"session",UnityEngine.Object.FindFirstObjectByType<GameplaySession>());
        }

        [MenuItem("Lostshard/Order/Grow editable meadow patches")]
        public static int GrowGrass()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            var town=GameObject.Find("Order - authored");
            var old=town.transform.Find("Editable meadow patches");
            if(old!=null)throw new InvalidOperationException("Meadow already exists. Edit its mesh/material or remove that group before regenerating.");
            var root=new GameObject("Editable meadow patches");root.transform.SetParent(town.transform,false);
            var dir=Folder+"/Meadow meshes";if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder(Folder,"Meadow meshes");
            var mat=Material("Meadow grass", "Lostshard/Meadow Grass",new Color(.46f,.64f,.25f));
            // Temporary picking colliders keep grass off the actual buildings, roads, pond and steps.
            var temporary=new List<MeshCollider>();
            foreach(var f in town.transform.Find("Editable architecture").GetComponentsInChildren<MeshFilter>())
                if(f.GetComponent<Collider>()==null && f.GetComponent<Renderer>().enabled)
                {var c=f.gameObject.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;temporary.Add(c);}
            Physics.SyncTransforms();
            var random=new System.Random(241226);var total=0;
            var oldBackfaces=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
            try
            {
                for(var px=0;px<6;px++)for(var pz=0;pz<6;pz++)
                {
                    var vertices=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var triangles=new List<int>();
                    var origin=new Vector3(-39.5f+px*14,.725f,2.3f+pz*14);
                    for(var i=0;i<1150;i++)
                    {
                        var x=origin.x+(float)random.NextDouble()*14;var z=origin.z+(float)random.NextDouble()*14;
                        var dx=Mathf.Abs(x-2.5f);var dz=Mathf.Abs(z-44.3f);
                        if(dx>39 || dz>39 || dx+dz>68)continue;
                        if(Mathf.Abs(dx-dz)<2.15f && Mathf.Max(dx,dz)>8)continue;
                        var radial=Mathf.Sqrt(dx*dx+dz*dz);if(radial>9.2f && radial<12.8f)continue;
                        if(Physics.Raycast(new Vector3(x,35,z),Vector3.down,out var hit,34.31f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                        total++;
                        var height=.20f+(float)random.NextDouble()*.26f;var tint=.73f+(float)random.NextDouble()*.35f;
                        for(var blade=0;blade<3;blade++)
                        {
                            var a=(float)random.NextDouble()*Mathf.PI*2;var right=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.025f;
                            var bend=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a))*.09f;
                            var p=new Vector3(x-origin.x,0,z-origin.z);var start=vertices.Count;
                            vertices.Add(p-right);vertices.Add(p+right);vertices.Add(p-right*.65f+Vector3.up*height*.58f+bend*.3f);vertices.Add(p+right*.65f+Vector3.up*height*.58f+bend*.3f);vertices.Add(p+Vector3.up*height+bend);
                            uv.AddRange(new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,.58f),new Vector2(1,.58f),new Vector2(.5f,1)});
                            colors.AddRange(new[]{new Color(.50f,.60f,.40f)*tint,new Color(.50f,.60f,.40f)*tint,Color.white*tint,Color.white*tint,new Color(1.1f,1.05f,.80f)*tint});
                            triangles.AddRange(new[]{start,start+2,start+1,start+1,start+2,start+3,start+2,start+4,start+3});
                        }
                    }
                    if(vertices.Count==0)continue;
                    var mesh=new Mesh{name="Meadow "+px+" "+pz};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
                    var meshPath=dir+"/Meadow "+px+" "+pz+".asset";
                    var existingMesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if(existingMesh!=null){EditorUtility.CopySerialized(mesh,existingMesh);UnityEngine.Object.DestroyImmediate(mesh);mesh=existingMesh;EditorUtility.SetDirty(mesh);}
                    else AssetDatabase.CreateAsset(mesh,meshPath);
                    var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root.transform,false);go.transform.position=origin;
                    go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
                    var lod=go.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.035f,new Renderer[]{renderer})});lod.RecalculateBounds();
                }
            }
            finally{Physics.queriesHitBackfaces=oldBackfaces;foreach(var c in temporary)UnityEngine.Object.DestroyImmediate(c);}
            PrefabUtility.ApplyPrefabInstance(town,InteractionMode.AutomatedAction);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(town.scene);EditorSceneManager.SaveScene(town.scene);
            return total;
        }
    }
}
