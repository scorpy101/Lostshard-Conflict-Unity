using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Open(4);
var workspace=UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>();var panel=workspace.GetComponentsInChildren<OwnerReputationControls>(true).Single();
if(!session.State.IsOperator||!panel.gameObject.activeInHierarchy)throw new Exception("Owner-only service controls unavailable");
var visual=session.Player.GetComponentInChildren<SkeletonCharacterVisual>();
async Task Wait(Func<bool> condition){var end=DateTime.UtcNow.AddSeconds(5);while(!condition()){if(DateTime.UtcNow>end)throw new Exception("Owner UI state timed out");await Task.Delay(30);}await Task.Delay(120);}
var baseline=session.State.Murders;var alignment=session.State.Alignment;
foreach(var pair in new[]{(label:"Gray · 5",count:5,variant:1),(label:"Red · 10",count:10,variant:2),(label:"Blue · 0",count:0,variant:0)})
{
 var button=panel.GetComponentsInChildren<Button>().Single(b=>b.name==pair.label);button.onClick.Invoke();await Wait(()=>session.State.Murders==pair.count&&visual.CurrentVariant==pair.variant);
 var color=visual.GetComponentInChildren<Light>().color;
 if(pair.variant==0?color.b<.9f:pair.variant==1?color.g<.5f:color.g>.2f)throw new Exception("Flame/light color does not match owner preview");
 var flame=visual.GetComponentsInChildren<ParticleSystem>().Single(p=>p.name=="Living flame").colorOverLifetime.color.gradient.Evaluate(.2f);
 if(pair.variant==1 && (flame.r<.8f||flame.g<.4f))throw new Exception("Gray flames are not gold");
}
var input=panel.GetComponentInChildren<InputField>();input.text="20";panel.GetComponentsInChildren<Button>().Single(b=>b.name=="Apply count").onClick.Invoke();await Wait(()=>session.State.Murders==20&&visual.CurrentVariant==2);
panel.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Clear")).onClick.Invoke();await Wait(()=>session.State.Murders==baseline&&session.State.Alignment==alignment);
workspace.GetComponentsInChildren<ScrollRect>().Single().verticalNormalizedPosition=0;
return new{result="PASS",checks="Saved Services buttons and count field send real owner commands; blue/gold/red flame and light match; Clear restores actual count and alignment",baseline};
