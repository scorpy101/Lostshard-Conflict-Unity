using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class WildlifePresentation : MonoBehaviour
    {
        [SerializeField] private MobCatalog catalog;
        private LostshardGameplay gameplay;
        private readonly Dictionary<byte,float> received=new();
        private readonly Dictionary<byte,AnimatedMobVisual> animated=new();
        private readonly Dictionary<byte, GameObject> actors = new();
        private readonly Dictionary<byte, byte> kinds = new();
        private readonly Dictionary<byte, Vector3> targets = new();
        private readonly Dictionary<byte, float> headings = new();
        private readonly Dictionary<byte, byte> modes = new();
        private readonly Dictionary<byte,byte> health=new();
        private readonly Dictionary<byte,float> hitUntil=new();
        private MaterialPropertyBlock hitColor;
        private readonly Dictionary<byte, (Mesh mesh, Material[] materials)> models = new();
        private readonly HashSet<byte> seen = new();
        private readonly List<byte> removed = new();
        private void Awake(){hitColor=new MaterialPropertyBlock();if(catalog==null)catalog=Resources.Load<MobCatalog>("Mob catalog");}

        public void Configure(LostshardGameplay source)
        {
            gameplay = source;
            gameplay.PresenceReceived += Present;
        }

        private void Present(PresenceState state)
        {
            if (state.Wildlife == null) return;
            seen.Clear();
            foreach (var p in state.Wildlife)
            {
                if (p.Mode == 6 || p.Kind > 4) continue;
                seen.Add(p.Id);
                if (actors.ContainsKey(p.Id) && kinds[p.Id] != p.Kind) Remove(p.Id);
                if (!actors.TryGetValue(p.Id, out var actor))
                {
                    var prefab=catalog!=null?catalog.Prefab(p.Kind):null;
                    if(prefab!=null)
                    {
                        actor=Instantiate(prefab,transform);actor.transform.position=p.Position;
                        animated[p.Id]=actor.GetComponent<AnimatedMobVisual>();
                    }
                    else
                    {
                        if(!models.TryGetValue(p.Kind,out var model))
                        {
                            var asset=Resources.Load<TextAsset>("StandaloneDistricts/wildlife_"+p.Kind);if(asset==null)continue;
                            model=AuthoredMesh.Read(asset);models.Add(p.Kind,model);
                        }
                        actor=new GameObject("Wildlife "+p.Kind+" - "+p.Id);actor.transform.SetParent(transform,false);actor.transform.position=p.Position;
                        actor.AddComponent<MeshFilter>().sharedMesh=model.mesh;actor.AddComponent<MeshRenderer>().sharedMaterials=model.materials;
                        actor.AddComponent<WildlifeTarget>();var hit=actor.AddComponent<BoxCollider>();hit.isTrigger=true;hit.center=model.mesh.bounds.center;hit.size=model.mesh.bounds.size;
                    }
                    actor.name=(catalog!=null&&p.Kind<catalog.creatures.Length?catalog.creatures[p.Kind].name:"Wildlife")+" - "+p.Id;
                    actors.Add(p.Id, actor);
                    kinds[p.Id] = p.Kind;
                }
                float velocity=targets.TryGetValue(p.Id,out var previous)&&received.TryGetValue(p.Id,out var stamp)?new Vector2(p.Position.x-previous.x,p.Position.z-previous.z).magnitude/Mathf.Max(.05f,Time.time-stamp):0;
                if(animated.TryGetValue(p.Id,out var visual)&&visual!=null)visual.Present(p.Mode,p.Health,velocity);
                targets[p.Id] = p.Position;received[p.Id]=Time.time;
                if(health.TryGetValue(p.Id,out var oldHealth)&&p.Health<oldHealth)hitUntil[p.Id]=Time.time+.26f;
                health[p.Id]=p.Health;
                headings[p.Id] = p.Yaw * Mathf.Rad2Deg;
                modes[p.Id] = p.Mode;
            }
            removed.Clear();
            foreach (var id in actors.Keys) if (!seen.Contains(id)) removed.Add(id);
            foreach (var id in removed) Remove(id);
        }

        private void Update()
        {
            foreach (var pair in actors)
            {
                var id = pair.Key;
                var t = pair.Value.transform;
                var blend = 1 - Mathf.Exp(-13 * Time.deltaTime);
                var mode = modes[id];
                var isAnimated=animated.ContainsKey(id);
                var bob = !isAnimated&&kinds[id] == 1 && mode != 5 ? Mathf.Sin(Time.time*5+id)*.10f
                    : !isAnimated&&(mode == 1 || mode == 8) ? Mathf.Abs(Mathf.Sin(Time.time*10+id))*.05f : 0;
                t.position = Vector3.Lerp(t.position, targets[id] + Vector3.up*bob, blend);
                var reacting=hitUntil.TryGetValue(id,out var until)&&Time.time<until;
                var tilt = isAnimated?0:mode == 5 ? 78 : reacting ? 13 : mode == 2 ? -10 : 0;
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(tilt,headings[id],0), blend);
                var skin=pair.Value.GetComponent<MeshRenderer>();
                if(skin!=null){if(reacting){hitColor.SetColor("_BaseColor",new Color(1.8f,.16f,.14f));hitColor.SetColor("_Color",new Color(1.8f,.16f,.14f));skin.SetPropertyBlock(hitColor);}else skin.SetPropertyBlock(null);}
                if(!isAnimated)t.localScale=Vector3.one*.88f;
                var aim=pair.Value.GetComponent<Collider>();if(aim!=null)aim.enabled=mode!=5;
            }
        }

        private void Remove(byte id)
        {
            if (actors.TryGetValue(id, out var actor)) Destroy(actor);
            actors.Remove(id); kinds.Remove(id); targets.Remove(id); headings.Remove(id); modes.Remove(id);
            health.Remove(id);hitUntil.Remove(id);received.Remove(id);animated.Remove(id);
        }

        private void OnDestroy()
        {
            if (gameplay != null) gameplay.PresenceReceived -= Present;
            foreach (var model in models.Values) if (model.mesh != null) Destroy(model.mesh);
        }
    }
}
