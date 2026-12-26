using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    public static class HeldItemSetup
    {
        const string Folder="Assets/Lostshard/Characters/Skeletons/Held Items";
        static void Ensure(string path){if(AssetDatabase.IsValidFolder(path))return;var i=path.LastIndexOf('/');Ensure(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));}
        static Material Material(string name,Color color,float metal=0)
        {
            var path=Folder+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat!=null)return mat;
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};mat.SetColor("_BaseColor",color);mat.SetFloat("_Metallic",metal);mat.SetFloat("_Smoothness",.25f);AssetDatabase.CreateAsset(mat,path);return mat;
        }
        static GameObject Part(Transform parent,string name,PrimitiveType type,Vector3 p,Vector3 scale,Material mat)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=mat;return go;
        }
        static void Rod(Transform root,string name,Vector3 a,Vector3 b,float radius,Material mat)
        {var go=Part(root,name,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius,Vector3.Distance(a,b)*.5f,radius),mat);go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);}
        static void Blade(Transform parent,Material mat,bool axe=false)
        {
            var mesh=new Mesh{name=axe?"Beveled axe head":"Pointed sword blade"};
            if(!axe){
                mesh.vertices=new[]{new Vector3(-.04f,.14f,0),new Vector3(0,.14f,-.012f),new Vector3(.04f,.14f,0),new Vector3(0,.14f,.012f),
                    new Vector3(-.04f,.66f,0),new Vector3(0,.66f,-.012f),new Vector3(.04f,.66f,0),new Vector3(0,.66f,.012f),new Vector3(0,.79f,0)};
                mesh.triangles=new[]{0,4,5,0,5,1,1,5,6,1,6,2,2,6,7,2,7,3,3,7,4,3,4,0,4,8,5,5,8,6,6,8,7,7,8,4,0,1,2,0,2,3};
            }else{
                mesh.vertices=new[]{new Vector3(-.065f,.39f,-.045f),new Vector3(-.065f,.61f,-.045f),new Vector3(.20f,.66f,0),new Vector3(.26f,.34f,0),
                    new Vector3(-.065f,.39f,.045f),new Vector3(-.065f,.61f,.045f)};
                mesh.triangles=new[]{0,1,2,0,2,3,4,3,2,4,2,5,0,4,5,0,5,1,1,5,2,0,3,4};
            }
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            var path=Folder+"/"+mesh.name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved==null){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}else{saved.Clear();saved.vertices=mesh.vertices;saved.triangles=mesh.triangles;saved.normals=mesh.normals;saved.bounds=mesh.bounds;EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(mesh);}
            var go=new GameObject(axe?"Axe blade":"Sword blade",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=saved;go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        static GameObject Model(EquipmentLook look,Material wood,Material wrap,Material head,Material brass,Material stringMat)
        {
            var root=new GameObject(look+" - replaceable temporary model");
            if(look is EquipmentLook.WoodenSword or EquipmentLook.StoneSword)
            {
                Rod(root.transform,"Leather grip",new Vector3(0,-.12f,0),new Vector3(0,.12f,0),.025f,wrap);
                Part(root.transform,"Pommel",PrimitiveType.Sphere,new Vector3(0,-.135f,0),Vector3.one*.065f,brass);
                Part(root.transform,"Crossguard",PrimitiveType.Cube,new Vector3(0,.12f,0),new Vector3(.25f,.045f,.055f),brass);Blade(root.transform,head);
            }
            else if(look is EquipmentLook.WoodenAxe or EquipmentLook.StoneAxe)
            {Rod(root.transform,"Ashwood handle",new Vector3(0,-.14f,0),new Vector3(0,.58f,0),.026f,wood);Blade(root.transform,head,true);}
            else if(look is EquipmentLook.WoodenPick or EquipmentLook.StonePick or EquipmentLook.CopperPick)
            {
                Rod(root.transform,"Ashwood handle",new Vector3(0,-.14f,0),new Vector3(0,.56f,0),.025f,wood);
                var points=new[]{new Vector3(-.29f,.42f,0),new Vector3(-.16f,.53f,0),new Vector3(0,.56f,0),new Vector3(.16f,.53f,0),new Vector3(.29f,.42f,0)};
                for(int i=1;i<points.Length;i++)Rod(root.transform,"Tapered pick head "+i,points[i-1],points[i],i is 1 or 4?.018f:.03f,head);
            }
            else if(look==EquipmentLook.Bow)
            {
                var points=new[]{new Vector3(0,-.47f,.10f),new Vector3(0,-.30f,-.10f),new Vector3(0,0,-.16f),new Vector3(0,.30f,-.10f),new Vector3(0,.47f,.10f)};
                for(int i=1;i<points.Length;i++)Rod(root.transform,"Curved bow limb "+i,points[i-1],points[i],.024f,wood);
                Rod(root.transform,"Bow string",points[0],points[4],.003f,stringMat);Part(root.transform,"Wrapped bow grip",PrimitiveType.Cylinder,new Vector3(0,0,-.16f),new Vector3(.032f,.065f,.032f),wrap);
            }
            else if(look==EquipmentLook.FishingRod)
            {
                Rod(root.transform,"Rod handle",new Vector3(0,-.14f,0),new Vector3(0,.13f,0),.025f,wrap);
                Rod(root.transform,"Flexible rod",new Vector3(0,.13f,0),new Vector3(0,1.1f,.05f),.012f,wood);
                Part(root.transform,"Reel",PrimitiveType.Cylinder,new Vector3(.045f,.02f,0),new Vector3(.05f,.025f,.05f),brass).transform.localRotation=Quaternion.Euler(0,0,90);
                Rod(root.transform,"Fishing line",new Vector3(0,1.1f,.05f),new Vector3(0,.48f,.14f),.002f,stringMat);
            }
            else if(look==EquipmentLook.Berries)
            {for(int i=0;i<4;i++)Part(root.transform,"Berry "+i,PrimitiveType.Sphere,new Vector3((i%2)*.035f,.025f,(i/2)*.035f),Vector3.one*.055f,head);}
            return root;
        }
        static void Grip()
        {
            var path=Folder+"/Held fingers.anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(clip==null){clip=new AnimationClip{name="Held fingers"};AssetDatabase.CreateAsset(clip,path);}
            foreach(var finger in new[]{"Thumb","Index","Middle","Ring","Little"})for(int i=1;i<=3;i++)
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),"RightHand."+finger+"."+i+" Stretched"),AnimationCurve.Constant(0,1,finger=="Thumb"?-.45f:-.65f));
            var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(Folder+"/Held fingers.mask");
            if(mask==null){mask=new AvatarMask{name="Right fingers only"};for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers,true);AssetDatabase.CreateAsset(mask,Folder+"/Held fingers.mask");}
            foreach(var name in new[]{"Blue","Grey","Red"})
            {
                var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Lostshard/Characters/Skeletons/Animations/"+name+" Locomotion.controller");
                var layer=controller.layers.FirstOrDefault(l=>l.name=="Held fingers");
                if(layer==null){var machine=new AnimatorStateMachine{name="Held fingers"};AssetDatabase.AddObjectToAsset(machine,controller);layer=new AnimatorControllerLayer{name="Held fingers",stateMachine=machine,avatarMask=mask,defaultWeight=0,blendingMode=AnimatorLayerBlendingMode.Override};controller.AddLayer(layer);}
                var state=layer.stateMachine.states.FirstOrDefault().state;if(state==null)state=layer.stateMachine.AddState("Grip");state.motion=clip;state.writeDefaultValues=false;layer.stateMachine.defaultState=state;EditorUtility.SetDirty(controller);
            }
            EditorUtility.SetDirty(clip);
        }
        [MenuItem("Lostshard/Characters/Create editable temporary held tools")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Author outside Play Mode.");Ensure(Folder);
            var wood=Material("Warm ashwood",new Color(.36f,.19f,.075f));var wrap=Material("Dark leather grip",new Color(.13f,.075f,.035f));
            var stone=Material("Pale forged stone",new Color(.53f,.60f,.64f),.35f);var copper=Material("Copper",new Color(.7f,.32f,.12f),.6f);var brass=Material("Brass fittings",new Color(.64f,.44f,.15f),.6f);var thread=Material("Linen string",new Color(.77f,.72f,.56f));var berry=Material("Red berries",new Color(.62f,.08f,.09f));
            var bladeGeometry=Model(EquipmentLook.StoneSword,wood,wrap,stone,brass,thread);UnityEngine.Object.DestroyImmediate(bladeGeometry);
            var catalog=AssetDatabase.LoadAssetAtPath<HeldItemCatalog>(Folder+"/Held item catalog.asset");
            if(catalog==null){catalog=ScriptableObject.CreateInstance<HeldItemCatalog>();AssetDatabase.CreateAsset(catalog,Folder+"/Held item catalog.asset");}
            var entries=new List<HeldItemCatalog.Entry>();
            foreach(EquipmentLook look in Enum.GetValues(typeof(EquipmentLook)))if(SkeletonHeldItems.IsActionable(look))
            {
                var path=Folder+"/"+look+".prefab";var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(prefab==null){var model=Model(look,wood,wrap,look==EquipmentLook.CopperPick?copper:look.ToString().StartsWith("Wooden")?wood:look==EquipmentLook.Berries?berry:stone,brass,thread);prefab=PrefabUtility.SaveAsPrefabAsset(model,path);UnityEngine.Object.DestroyImmediate(model);}
                entries.Add(new HeldItemCatalog.Entry{item=look,prefab=prefab});
            }
            catalog.entries=entries.ToArray();EditorUtility.SetDirty(catalog);Grip();
            var avatarPath="Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab";var root=PrefabUtility.LoadPrefabContents(avatarPath);
            try{
                var held=root.GetComponent<SkeletonHeldItems>()??root.AddComponent<SkeletonHeldItems>();var data=new SerializedObject(held);data.FindProperty("catalog").objectReferenceValue=catalog;
                var positions=data.FindProperty("variantGripPosition");var rotations=data.FindProperty("variantGripEuler");positions.arraySize=rotations.arraySize=3;
                var visual=root.GetComponent<SkeletonCharacterVisual>();
                for(int i=0;i<3;i++)
                {
                    var a=visual.AnimatorForVariant(i);a.transform.parent.gameObject.SetActive(true);a.Rebind();a.SetBool("Grounded",true);a.SetFloat("Speed",0);a.SetFloat("Backward",0);a.SetFloat("GaitRate",1);a.SetLayerWeight(1,0);a.SetLayerWeight(2,0);a.Play("Locomotion",0,0);a.Update(0);
                    var hand=a.GetBoneTransform(HumanBodyBones.RightHand);var middle=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                    var center=Vector3.Lerp(hand.position,middle.position,.65f);
                    positions.GetArrayElementAtIndex(i).vector3Value=Quaternion.Inverse(hand.rotation)*(center-hand.position);
                    rotations.GetArrayElementAtIndex(i).vector3Value=(Quaternion.Inverse(hand.rotation)*Quaternion.Euler(15,0,-10)).eulerAngles;
                    a.transform.parent.gameObject.SetActive(i==0);
                }
                data.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,avatarPath);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
        }
    }
}
