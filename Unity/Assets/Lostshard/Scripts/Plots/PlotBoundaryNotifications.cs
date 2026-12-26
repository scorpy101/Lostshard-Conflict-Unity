using System;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class PlotBoundaryNotifications:MonoBehaviour
    {
        [Serializable]public sealed class NamedArea{public string name;public Rect[] regions;}
        [Serializable]public sealed class PlotLabel{public int x,z;public string name;}
        [SerializeField] GameplaySession session;
        [SerializeField] LostshardGameplay gameplay;
        [SerializeField] PlaytestInterface ui;
        [SerializeField] NamedArea[] protectedAreas;
        [SerializeField] PlotLabel[] claimNames=Array.Empty<PlotLabel>();
        LandPlot[] plots=Array.Empty<LandPlot>();string current;bool initialized;
        public string CurrentArea=>current;
        void OnEnable(){if(gameplay!=null)gameplay.PlotStateReceived+=Read;}
        void OnDisable(){if(gameplay!=null)gameplay.PlotStateReceived-=Read;}
        void Read(PlotState state){if(state.Plots!=null)plots=state.Plots;}
        public string AreaAt(Vector3 point)
        {
            if(protectedAreas!=null)foreach(var area in protectedAreas)foreach(var region in area.regions)if(region.Contains(new Vector2(point.x,point.z)))return area.name;
            int x=Mathf.FloorToInt(point.x/WorldBlock.CellSize),z=Mathf.FloorToInt(point.z/WorldBlock.CellSize);
            foreach(var plot in plots)if(Mathf.Abs(x-plot.X)<=LandPlot.Radius&&Mathf.Abs(z-plot.Z)<=LandPlot.Radius)
            {
                foreach(var label in claimNames)if(label.x==plot.X&&label.z==plot.Z&&!string.IsNullOrWhiteSpace(label.name))return label.name;
                return "Plot "+plot.X+", "+plot.Z;
            }
            return "";
        }
        void Update()
        {
            if(session==null||!session.Connected||session.Player==null){initialized=false;return;}
            var next=AreaAt(session.Player.transform.position);
            if(!initialized){current=next;initialized=true;return;}
            if(next==current)return;
            var text=string.IsNullOrEmpty(current)?"":"You have left "+current;
            if(!string.IsNullOrEmpty(next))text+=(text.Length>0?"\n":"")+"You have entered "+next;
            current=next;if(ui!=null)ui.Notify(text);
        }
    }
}
