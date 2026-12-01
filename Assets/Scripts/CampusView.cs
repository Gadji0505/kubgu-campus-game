using System.Collections.Generic;
using UnityEngine;

namespace KubGU {
/// <summary>Presentation only; rules and positions come from CampusSession.</summary>
public sealed class CampusView : MonoBehaviour {
    const float Tile=1.45f;
    Transform world,student,guard; Camera view; int size; float clock,hintVisible;
    readonly List<Transform> credits=new List<Transform>();
    readonly List<GameObject> hints=new List<GameObject>();
    readonly List<Material> materials=new List<Material>();
    Material wall,floor,alternate,blue,gold,red,green,white;
    void Awake() {
        wall=Mat(new Color(.12f,.22f,.32f));floor=Mat(new Color(.035f,.07f,.11f));alternate=Mat(new Color(.055f,.1f,.145f));
        blue=Mat(new Color(.1f,.75f,1));gold=Mat(new Color(1,.72f,.18f));red=Mat(new Color(1,.22f,.3f));green=Mat(new Color(.015f,.32f,.015f));white=Mat(new Color(.86f,.92f,1));
        view=Camera.main;if(!view){var go=new GameObject("Campus Camera");view=go.AddComponent<Camera>();go.tag="MainCamera";}
        view.orthographic=true;view.backgroundColor=new Color(.018f,.03f,.055f);view.clearFlags=CameraClearFlags.SolidColor;
        var light=new GameObject("Campus Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.3f;light.transform.rotation=Quaternion.Euler(55,-30,0);
        RenderSettings.ambientLight=new Color(.55f,.65f,.8f);
    }
    Material Mat(Color c){var m=new Material(Shader.Find("Standard"));m.color=c;materials.Add(m);return m;}
    Vector3 Pos(Vector2 c,float y=.5f)=>new Vector3(c.x*Tile,y,c.y*Tile);
    GameObject Shape(string label,PrimitiveType type,Vector3 position,Vector3 scale,Material material){
        var o=GameObject.CreatePrimitive(type);o.name=label;o.transform.SetParent(world);o.transform.position=position;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;
        // Grid simulation owns collisions. Remove unused physics shapes.
        Destroy(o.GetComponent<Collider>());return o;
    }
    void Detail(string label,Transform parent,Vector3 offset,Vector3 scale,Material material){
        var t=Shape(label,PrimitiveType.Cube,parent.position,Vector3.one,material).transform;t.SetParent(parent,true);t.localPosition=offset;t.localScale=scale;
    }
    public void Build(CampusSession s,GameObject wallPrefab){
        if(world){world.gameObject.SetActive(false);Destroy(world.gameObject);}world=new GameObject("Campus / Floor "+s.Floor).transform;
        credits.Clear();hints.Clear();hintVisible=0;clock=0;size=s.Level.Map.Size;
        for(int x=0;x<size;x++)for(int y=0;y<size;y++){
            var c=new Vector2Int(x,y);
            if(s.Level.Map.Walkable(c))Shape("Corridor tile",PrimitiveType.Cube,Pos(c,-.12f),new Vector3(Tile-.03f,.18f,Tile-.03f),(x+y)%2==0?floor:alternate);
            else if(wallPrefab){var o=Instantiate(wallPrefab,Pos(c,.28f),Quaternion.identity,world);o.transform.localScale=new Vector3(Tile-.04f,.56f,Tile-.04f);o.GetComponent<Renderer>().sharedMaterial=wall;var collider=o.GetComponent<Collider>();if(collider)Destroy(collider);}
            else Shape("Wall",PrimitiveType.Cube,Pos(c,.28f),new Vector3(Tile-.04f,.56f,Tile-.04f),wall);
        }
        for(int i=0;i<s.Level.Credits.Count;i++){
            var t=Shape("Credit "+(i+1),PrimitiveType.Cube,Pos(s.Level.Credits[i],.65f),new Vector3(.48f,.1f,.62f),gold).transform;
            Detail("Grade book binding",t,new Vector3(-.38f,.65f,0),new Vector3(.12f,.12f,.9f),wall);credits.Add(t);
        }
        Shape("Exam room",PrimitiveType.Cylinder,Pos(s.Level.Exit,.04f),new Vector3(1,.07f,1),green);
        Shape("Start",PrimitiveType.Cylinder,Pos(s.Level.Start,.04f),new Vector3(.85f,.07f,.85f),blue);
        student=Shape("Student",PrimitiveType.Capsule,Pos(s.Student.Position),new Vector3(.55f,.5f,.55f),blue).transform;
        Detail("Backpack",student,new Vector3(0,-.1f,-.55f),new Vector3(.65f,.6f,.4f),gold);
        guard=Shape("Guard",PrimitiveType.Capsule,Pos(s.Guard.Position),new Vector3(.65f,.55f,.65f),red).transform;
        Detail("Guard cap",guard,new Vector3(0,.9f,0),new Vector3(1.1f,.12f,1.1f),white);
        float center=(size-1)*Tile/2;view.transform.position=new Vector3(center,30,center-6);view.transform.rotation=Quaternion.Euler(78,0,0);
    }
    public void Display(CampusSession s,float dt){
        view.orthographicSize=size==0?12:Mathf.Max(size*Tile*.61f,size*Tile/(2*Mathf.Max(.3f,view.aspect))+1);
        if(!student||s.Level==null)return;
        if(s.State==SessionState.Playing){clock+=dt;hintVisible-=dt;if(hintVisible<=0&&hints.Count>0)ClearHints();}
        student.position=Pos(s.Student.Position);guard.position=Pos(s.Guard.Position);
        student.localScale=new Vector3(.55f,.5f+Mathf.Sin(clock*7)*.025f,.55f);
        student.GetComponent<Renderer>().sharedMaterial=s.Immunity>0&&((int)(clock*6))%2==0?white:blue;
        for(int i=0;i<credits.Count;i++){credits[i].gameObject.SetActive(!s.Taken[i]);credits[i].rotation=Quaternion.Euler(10,clock*90,0);credits[i].position=Pos(s.Level.Credits[i],.65f+Mathf.Sin(clock*3+i)*.1f);}
    }
    public void ShowHint(List<Vector2Int> path){ClearHints();hintVisible=4;foreach(var c in path)hints.Add(Shape("A* route",PrimitiveType.Cube,Pos(c,.025f),new Vector3(.2f,.06f,.2f),blue));}
    void ClearHints(){foreach(var h in hints)if(h)Destroy(h);hints.Clear();}
    void OnDestroy(){foreach(var m in materials)if(m)Destroy(m);}
}
}

