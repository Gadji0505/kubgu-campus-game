using System.Collections.Generic;
using UnityEngine;

namespace KubGU.ThreeD {
/// <summary>Own A* over a grid sampled from actual campus colliders, not a Unity NavMesh.</summary>
public sealed class CampusNavigation {
    public const int Size=89;public const float Cell=1.5f;const float Origin=-66;
    public CampusMap Map {get;private set;}
    public CampusNavigation(){
        Physics.SyncTransforms();var open=new bool[Size,Size];
        for(int x=0;x<Size;x++)for(int y=0;y<Size;y++){
            var p=World(new Vector2Int(x,y));
            open[x,y]=p.x>-61&&p.x<61&&p.z>-42&&p.z<61&&!Physics.CheckCapsule(p+Vector3.up*.7f,p+Vector3.up*1.5f,.52f,~(1<<2),QueryTriggerInteraction.Ignore);
        }
        Map=new CampusMap(open);
    }
    public Vector3 World(Vector2Int cell)=>new Vector3(Origin+cell.x*Cell,0,Origin+cell.y*Cell);
    public Vector2Int Closest(Vector3 p){
        var c=new Vector2Int(Mathf.Clamp(Mathf.RoundToInt((p.x-Origin)/Cell),0,Size-1),Mathf.Clamp(Mathf.RoundToInt((p.z-Origin)/Cell),0,Size-1));
        if(Map.Walkable(c))return c;
        float best=float.MaxValue;var result=c;
        foreach(var n in Map.Cells){float d=(World(n)-p).sqrMagnitude;if(d<best){best=d;result=n;}}
        return result;
    }
    public List<Vector3> Path(Vector3 from,Vector3 to){
        var output=new List<Vector3>();foreach(var c in Map.FindPath(Closest(from),Closest(to)))output.Add(World(c));return output;
    }
}
}
