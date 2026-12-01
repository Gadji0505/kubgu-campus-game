using System.Collections.Generic;
using UnityEngine;

namespace KubGU.ThreeD {
/// <summary>Photo-referenced exterior, authored as real geometry. Dimensions are estimates,
/// not a survey. The rear volumes, garden layout and accessible lobby are game adaptations.</summary>
public static class CampusArchitecture {
    public static readonly List<Material> Materials=new List<Material>();
    static Transform root;
    static Material ivory,white,glass,frame,stone,paving,brick,grass,leaf,darkLeaf,bark,wood,metal,pink,red,gold,blue;
    static Material Mat(string name,Color color,float smooth=.3f,float metallic=0){
        var m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Glossiness",smooth);m.SetFloat("_Metallic",metallic);Materials.Add(m);return m;
    }
    static GameObject Piece(string name,PrimitiveType shape,Vector3 position,Vector3 size,Material material,bool solid=false){
        var o=GameObject.CreatePrimitive(shape);o.name=name;o.transform.SetParent(root,false);o.transform.position=position;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());o.isStatic=true;return o;
    }
    static GameObject Box(string name,float x,float y,float z,float w,float h,float d,Material m,bool solid=false)=>Piece(name,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),m,solid);
    static GameObject Ball(string name,Vector3 p,Vector3 size,Material m)=>Piece(name,PrimitiveType.Sphere,p,size,m);
    public static TextMesh Label(string text,Vector3 position,float size,Color color,Transform parent=null){
        var o=new GameObject("Sign / "+text);o.transform.SetParent(parent?parent:root,false);o.transform.position=position;
        var t=o.AddComponent<TextMesh>();t.text=text;t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=96;t.characterSize=size*.25f;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=color;
        var material=new Material(t.font.material);material.name="World text "+Materials.Count;material.shader=Shader.Find("KubGU/WorldText");
        o.GetComponent<MeshRenderer>().sharedMaterial=material;Materials.Add(material);return t;
    }
    public static GameObject Build(){
        Materials.Clear();var model=new GameObject("KUBSU / Stavropolskaya 149");root=model.transform;
        ivory=Mat("Ivory facade",new Color(.79f,.78f,.71f));white=Mat("White aluminium",new Color(.9f,.91f,.87f));
        glass=Mat("Sky blue glazing",new Color(.21f,.39f,.48f),.93f,.55f);frame=Mat("Window frames",new Color(.58f,.65f,.67f),.7f,.3f);
        stone=Mat("Granite",new Color(.38f,.4f,.4f));paving=Mat("Warm paving",new Color(.64f,.57f,.43f));brick=Mat("Terracotta paving",new Color(.49f,.28f,.2f));
        grass=Mat("Lawn",new Color(.2f,.43f,.12f));leaf=Mat("Lime foliage",new Color(.3f,.51f,.13f));darkLeaf=Mat("Evergreen",new Color(.065f,.22f,.1f));
        bark=Mat("Tree trunks",new Color(.25f,.14f,.065f));wood=Mat("Bench cedar",new Color(.48f,.23f,.08f));metal=Mat("Dark bronze",new Color(.095f,.12f,.13f),.6f,.6f);
        pink=Mat("Petunia pink",new Color(.76f,.035f,.25f));red=Mat("Flag red",new Color(.68f,.025f,.035f));gold=Mat("Lettering brass",new Color(.52f,.39f,.16f),.6f,.65f);blue=Mat("Flag blue",new Color(.025f,.15f,.55f));
        // Landscape and promenade. Ground remains continuous beneath decorative pavers.
        Box("Ground",0,-.3f,8,160,.5f,152,grass,true);
        Box("Forecourt stone",0,-.025f,-8,66,.1f,64,paving);
        Box("Entrance apron",0,.035f,20,58,.12f,12,stone);
        Box("Entrance threshold",0,.063f,23.8f,17,.10f,1.75f,stone);
        for(int x=-16;x<=16;x++)for(int z=-19;z<=12;z++){
            if((x+z)%4==0)Box("Paving pattern",x*2,.035f,z*2,1.9f,.025f,1.9f,brick);
        }
        for(int i=-5;i<=5;i++)Box("Approach paving seam",i*5,.055f,-9,.045f,.025f,61,ivory);
        // Main building: the characteristic tall glazing and white vertical piers.
        Box("Main roof",0,19.7f,34,57,.6f,24,ivory,true);
        Box("Left end pier",-27.6f,9.6f,33,1.8f,19.5f,22,ivory,true);
        Box("Right end pier",27.6f,9.6f,33,1.8f,19.5f,22,ivory,true);
        Box("Rear wall",0,9.5f,45,56,19,1,ivory,true);
        Box("Deep facade lintel",0,18.8f,22.9f,57,2.4f,2.4f,ivory,true);
        Box("Roof cornice",0,20.15f,22.5f,58,.23f,3.2f,white);
        Box("Lower facade transom",0,4.0f,23.3f,55,.52f,1.1f,ivory,true);
        Box("Upper glazing",0,11,24,54,13.4f,.22f,glass,true);
        // Ground-floor glass is split around the accessible main doors.
        Box("Ground glazing left",-18,1.9f,24,18,3.8f,.25f,glass,true);
        Box("Ground glazing right",18,1.9f,24,18,3.8f,.25f,glass,true);
        for(int i=-8;i<=8;i++){
            float x=i*3.1f;
            Box("Facade pier",x,11,23.25f,.48f,13.7f,1.25f,white);
            Box("Mullion",x+1.55f,11,23.8f,.09f,13.1f,.3f,frame);
            if(Mathf.Abs(x)>8.5f)Box("Ground mullion",x,1.9f,23.75f,.1f,3.8f,.35f,frame);
        }
        for(int i=0;i<6;i++)Box("Horizontal glazing frame",0,4.4f+i*2.55f,23.75f,54,.08f,.3f,frame);
        for(int side=-1;side<=1;side+=2){
            Box("Entrance portal",side*8.5f,1.9f,23,.4f,3.8f,1.6f,white,true);
            Box("Open glass door",side*7.6f,1.8f,24.7f,.14f,3.5f,2.2f,glass,true);
            for(int k=0;k<3;k++)Box("Ground transom",side*18,1.1f+k*1.15f,23.75f,17,.08f,.3f,frame);
            Wing(side);
        }
        Box("Door lintel",0,3.65f,23.25f,17,.25f,1.7f,frame);
        Box("Entrance canopy",0,4.55f,21.8f,20,.24f,4,white);
        // Roof lettering is geometry using a font, not a photograph pasted on a box.
        Label("К У Б А Н С К И Й   Г О С У Д А Р С Т В Е Н Н Ы Й",new Vector3(0,19.25f,21.63f),.42f,new Color(.3f,.25f,.12f));
        Label("У Н И В Е Р С И Т Е Т",new Vector3(0,18.35f,21.6f),.34f,new Color(.3f,.25f,.12f));
        // Walkable lobby is explicitly a fictional, simplified game interior.
        Box("Lobby floor",0,.04f,34,23,.12f,20,paving);
        BuildLobby();
        Box("Lobby left partition",-11.8f,1.9f,34,.35f,3.8f,20,ivory,true);
        Box("Lobby right partition",11.8f,1.9f,34,.35f,3.8f,20,ivory,true);
        Box("Reception desk",-6,.7f,32,3.8f,1.4f,1.3f,wood,true);
        Box("Desk surface",-6,1.44f,32,4,.12f,1.5f,white);
        Box("Reception terminal stand",-5.25f,1.58f,32,.45f,.20f,.33f,metal);
        Box("Reception terminal screen",-5.25f,1.86f,32,1.05f,.60f,.15f,metal);
        Box("Reception terminal glass",-5.25f,1.86f,31.91f,.91f,.48f,.035f,glass);
        Label("ВЕДОМОСТЬ",new Vector3(-5.25f,1.85f,31.885f),.075f,new Color(.62f,1,.87f));
        Box("Room door frame",6,1.68f,43.97f,2.28f,3.38f,.34f,frame);
        Box("Room door",6,1.6f,43.74f,2,3.2f,.2f,wood,true);
        Box("Door vision panel",6.35f,2.19f,43.61f,.52f,1.09f,.04f,glass);
        Box("Door handle",5.40f,1.33f,43.60f,.29f,.05f,.12f,metal);
        Box("Room number plaque",6,3.53f,43.72f,3.65f,.50f,.14f,metal);
        Label("101   /   ПЕРЕСДАЧА",new Vector3(6,3.52f,43.63f),.145f,Color.white);
        Label("КУБГУ",new Vector3(-.8f,2.65f,43.8f),.54f,new Color(.1f,.24f,.3f));
        Label("ИНФОРМАЦИЯ",new Vector3(-6,2.3f,32),.2f,new Color(.1f,.2f,.3f));
        // Plaza landscaping: shaped shrubs, flower beds, paths, benches and lamps.
        Box("Backup station base",-17.2f,.13f,13,.93f,.26f,.81f,stone,true);
        Box("Backup station column",-17.2f,.80f,13,.34f,1.17f,.32f,metal,true);
        Box("Backup station enclosure",-17.2f,1.47f,13,.90f,.62f,.26f,metal);
        Box("Backup station screen",-17.2f,1.47f,13.144f,.75f,.47f,.04f,glass);
        var backupLabel = Label("РЕЗЕРВ",new Vector3(-17.2f,1.47f,13.173f),.081f,new Color(.61f,1,.86f));
        backupLabel.transform.rotation = Quaternion.Euler(0,180,0);
        for(int side=-1;side<=1;side+=2){
            for(int row=0;row<4;row++){
                float z=-28+row*13;
                Planter(side*20,z,9,5);
                Bench(side*31,z+3);
                Lamp(side*12,z+1);
            }
            for(int i=0;i<7;i++)Tree(side*(38+(i%2)*4),-31+i*10,i%3);
            for(int i=0;i<5;i++)Tree(side*(52+i*2),20+i*8,i%2);
            for(int i=0;i<6;i++){
                float x=side*(13+i*2.5f);float z=18;
                Ball("Topiary",new Vector3(x,.95f,z),new Vector3(2.2f,1.8f,2.2f),darkLeaf);
            }
            Flag(side*25,20);
        }
        // Quiet street and distant buildings provide depth outside the playable grounds.
        Box("Street",0,-.03f,-49,156,.12f,9,stone);
        for(int x=-70;x<=70;x+=8)Box("Road marking",x,.045f,-49,4,.03f,.17f,white);
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<4;i++){
                Box("Distant city block",side*(66+i*3),8,-15+i*20,12,16,14,ivory);
            }
        }
        AddClouds();
        // Invisible boundaries; a campus map need not be an endless plane.
        foreach(var item in new[]{new Vector3(-63,1,0),new Vector3(63,1,0),new Vector3(0,1,-44),new Vector3(0,1,64)}){
            bool side=Mathf.Abs(item.x)>1;var o=Box("Campus boundary",item.x,item.y,item.z,side?1:128,3,side?128:1,metal,true);o.GetComponent<Renderer>().enabled=false;
        }
        return model;
    }

    static void AddClouds() {
        var cloud = Mat("Distant cloud",new Color(.87f,.90f,.91f),0);
        cloud.EnableKeyword("_EMISSION");
        cloud.SetColor("_EmissionColor",new Color(.16f,.19f,.22f));
        for (int group = 0; group < 4; group++) {
            float x = -71 + group*48;
            float y = 31 + group%2*6;
            float z = 83 + group%3*11;
            for (int puff = 0; puff < 4; puff++) {
                var part = Ball("Distant cloud puff",new Vector3(x+puff*7,y+(puff%3)*1.4f,z+puff*1.2f),
                    new Vector3(15-puff*1.4f,3.2f+(puff%3)*1.8f,5.5f),cloud);
                var renderer = part.GetComponent<Renderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }

    static void BuildLobby() {
        var blueWall = Mat("Lobby deep teal", new Color(.07f,.23f,.26f));
        var cream = Mat("Lobby pale tiles", new Color(.72f,.70f,.61f),.38f);
        var tileDark = Mat("Lobby grey tiles", new Color(.39f,.42f,.41f),.36f);
        var light = Mat("Lobby luminous panels",new Color(.93f,.92f,.76f));
        light.EnableKeyword("_EMISSION");
        light.SetColor("_EmissionColor",new Color(.26f,.25f,.19f));
        for (int z = 0; z < 9; z++)
            for (int x = -5; x <= 5; x++)
                Box("Lobby tile",x*2,.107f,25+z*2.17f,1.97f,.018f,2.13f,(x+z)%5==0?tileDark:cream);
        Box("Foyer mat",0,.128f,26.3f,7,.022f,4.2f,blueWall);
        Box("Hall ceiling",0,4.24f,34,23.3f,.25f,20,ivory,true);
        for (int i = 0; i < 4; i++) {
            float z = 27+i*4.7f;
            Box("Ceiling rail",0,4.06f,z,22.7f,.17f,.25f,frame);
            var lamp = new GameObject("Lobby ceiling light");
            lamp.transform.SetParent(root,false);
            lamp.transform.position = new Vector3(0,3.9f,z);
            var lobbyLight = lamp.AddComponent<Light>();
            lobbyLight.type = LightType.Point;
            lobbyLight.color = new Color(1,.94f,.82f);
            lobbyLight.range = 9.5f;
            lobbyLight.intensity = .55f;
            for (int side = -1; side <= 1; side += 2) {
                Box("Ceiling light panel",side*4.1f,4.05f,z,2.3f,.055f,.52f,light);
                Box("Lobby wall column",side*11.48f,1.98f,z,.38f,3.96f,.57f,cream,true);
            }
        }
        for (int side = -1; side <= 1; side += 2) {
            Box("Lobby skirting",side*11.5f,.17f,34,.20f,.3f,19.9f,blueWall);
            Box("Wall information strip",side*11.59f,2.55f,34,.10f,.82f,15.9f,blueWall);
        }
        Box("Directional sign panel",0,3.41f,35,6.8f,.65f,.17f,blueWall);
        Label("АУДИТОРИЯ 101   →",new Vector3(0,3.43f,34.90f),.24f,Color.white);
        Box("Rear accent band",0,1.22f,44.37f,22.6f,.16f,.07f,blueWall);
        Box("Reception front", -6,.72f,31.3f,3.7f,1.2f,.10f,blueWall);
        Box("Reception register", -6.8f,1.60f,31.8f,.54f,.14f,.73f,cream);
        for (int side = -1; side <= 1; side += 2) {
            float x = side*9.8f;
            Box("Lobby plant pot",x,.45f,40.8f,1.15f,.9f,1.15f,blueWall,true);
            Ball("Lobby plant",new Vector3(x,1.43f,40.8f),new Vector3(1.45f,1.5f,1.4f),darkLeaf);
            Ball("Lobby plant tips",new Vector3(x+.26f,1.81f,40.7f),new Vector3(.85f,1.25f,.85f),leaf);
        }
    }
    static void Wing(int side){
        float x=side*42;
        Box("Side wing mass",x,8.7f,40,27,17.4f,30,ivory,true);
        Box("Side wing roof",x,17.55f,40,28,.4f,31,white);
        for(int row=0;row<5;row++)for(int col=0;col<8;col++){
            float wx=x-11.5f+col*3.2f,wy=2+row*3.1f;
            Box("Wing window",wx,wy,24.85f,2.25f,2.05f,.12f,glass);
            Box("Wing sill",wx,wy-1.08f,24.65f,2.5f,.13f,.6f,white);
            Box("Wing window split",wx,wy,24.7f,.055f,2.1f,.15f,frame);
        }
    }
    static void Planter(float x,float z,float w,float d){
        Box("Raised flower bed",x,.18f,z,w,.36f,d,stone,true);
        Box("Soil",x,.39f,z,w-.4f,.1f,d-.4f,bark);
        for(int i=0;i<12;i++){
            float fx=x-w*.4f+(i%6)*w*.16f,fz=z-d*.27f+(i/6)*d*.54f;
            Ball("Flower foliage",new Vector3(fx,.6f,fz),new Vector3(1.05f,.45f,1.2f),leaf);
            Ball("Petunia bloom",new Vector3(fx,.85f,fz),new Vector3(.85f,.45f,.85f),i%4==0?white:pink);
        }
    }
    static void Tree(float x,float z,int variant){
        Piece("Tree trunk",PrimitiveType.Cylinder,new Vector3(x,2,z),new Vector3(.55f,2,.55f),bark,true);
        if(variant==0){
            for(int i=0;i<3;i++)Ball("Pine crown",new Vector3(x,3.4f+i*1.5f,z),new Vector3(4.8f-i,3.7f,4.8f-i),darkLeaf);
        }else{
            Ball("Tree crown",new Vector3(x,6,z),new Vector3(6,6,5.6f),leaf);
            Ball("Tree crown shade",new Vector3(x+1.6f,5.6f,z+.8f),new Vector3(4,4.5f,4),darkLeaf);
        }
    }
    static void Bench(float x,float z){
        for(int i=0;i<4;i++)Box("Bench seat slat",x,.65f,z+i*.2f,3.4f,.12f,.16f,wood);
        for(int i=0;i<3;i++)Box("Bench back slat",x,1+i*.18f,z+.75f,3.4f,.14f,.1f,wood);
        foreach(float dx in new[]{-1.25f,1.25f})Box("Bench leg",x+dx,.35f,z+.3f,.12f,.7f,.65f,metal,true);
    }
    static void Lamp(float x,float z){
        Piece("Lamp post",PrimitiveType.Cylinder,new Vector3(x,2.2f,z),new Vector3(.12f,2.2f,.12f),metal,true);
        Ball("Lamp globe",new Vector3(x,4.45f,z),Vector3.one*.6f,white);
    }
    static void Flag(float x,float z){
        Piece("Flag pole",PrimitiveType.Cylinder,new Vector3(x,5,z),new Vector3(.08f,5,.08f),metal);
        Box("Flag white",x+1.2f,9.6f,z,2.4f,.5f,.035f,white);
        Box("Flag blue",x+1.2f,9.1f,z,2.4f,.5f,.035f,blue);
        Box("Flag red",x+1.2f,8.6f,z,2.4f,.5f,.035f,red);
    }
}
}
