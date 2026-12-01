using UnityEngine;

namespace KubGU.ThreeD {
/// <summary>Small articulated character, animated with joint rotations rather than a sliding capsule.</summary>
public sealed class CampusAvatar : MonoBehaviour {
    Transform leftArm,rightArm,leftLeg,rightLeg,model;
    float phase; Material clothes,jeans,skin,hair,shoe,bag;
    Material portraitMaterial;
    Mesh portraitMesh;
    Material Mat(Color c){var m=new Material(Shader.Find("Standard"));m.color=c;return m;}
    Transform Part(string name,PrimitiveType kind,Transform parent,Vector3 p,Vector3 scale,Material material){
        var o=GameObject.CreatePrimitive(kind);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;Destroy(o.GetComponent<Collider>());return o.transform;
    }
    Transform Joint(string name,Vector3 point){var o=new GameObject(name);o.transform.SetParent(model,false);o.transform.localPosition=point;return o.transform;}
    public void Make(bool guard=false, Color? outfit=null, bool professor=false, int variation=0){
        model=new GameObject("Articulated character").transform;model.SetParent(transform,false);
        clothes=Mat(professor ? new Color(.08f,.10f,.15f) : outfit ?? (guard?new Color(.12f,.2f,.3f):new Color(.055f,.34f,.5f)));jeans=Mat(new Color(.07f,.12f,.2f));skin=Mat(professor ? new Color(.74f,.56f,.44f) : new Color(.7f,.45f,.28f));hair=Mat(professor ? new Color(.51f,.5f,.46f) : new Color(.065f,.04f,.025f));shoe=Mat(professor ? new Color(.08f,.06f,.05f) : new Color(.8f,.8f,.74f));bag=Mat(new Color(.7f,.27f,.06f));
        Part("Jacket",PrimitiveType.Capsule,model,new Vector3(0,1.19f,0),new Vector3(.65f,.42f,.4f),clothes);
        Part("Neck",PrimitiveType.Cylinder,model,new Vector3(0,1.62f,0),new Vector3(.16f,.1f,.16f),skin);
        if (variation > 0 && !guard && !professor) {
            skin.color = Color.Lerp(new Color(.73f,.49f,.33f),new Color(.43f,.24f,.14f),(variation%4)/3f);
            hair.color = Color.Lerp(new Color(.06f,.04f,.027f),new Color(.32f,.19f,.09f),(variation%3)/2f);
            model.localScale = Vector3.one * (.93f + variation%5*.029f);
        }
        if (professor) {
            BuildProfessor();
        } else {
            Part("Head",PrimitiveType.Sphere,model,new Vector3(0,1.85f,0),new Vector3(.42f,.49f,.4f),skin);
            Part("Hair",PrimitiveType.Sphere,model,new Vector3(0,2.01f,-.035f),new Vector3(.44f,.27f,.42f),hair);
            if (variation%3 == 2)
                Part("Hair bun",PrimitiveType.Sphere,model,new Vector3(0,2.02f,-.23f),new Vector3(.25f,.24f,.24f),hair);
            for(int side=-1;side<=1;side+=2)
                Part("Eye",PrimitiveType.Sphere,model,new Vector3(side*.092f,1.88f,.188f),new Vector3(.043f,.036f,.025f),hair);
        }
        leftArm=Joint("Left shoulder",new Vector3(-.4f,1.45f,0));rightArm=Joint("Right shoulder",new Vector3(.4f,1.45f,0));
        foreach(var arm in new[]{leftArm,rightArm}){
            Part("Sleeve",PrimitiveType.Capsule,arm,new Vector3(0,-.22f,0),new Vector3(.22f,.27f,.23f),clothes);
            Part("Hand",PrimitiveType.Sphere,arm,new Vector3(0,-.52f,0),new Vector3(.17f,.22f,.17f),skin);
        }
        leftLeg=Joint("Left hip",new Vector3(-.17f,.9f,0));rightLeg=Joint("Right hip",new Vector3(.17f,.9f,0));
        foreach(var leg in new[]{leftLeg,rightLeg}){
            Part("Trouser leg",PrimitiveType.Capsule,leg,new Vector3(0,-.35f,0),new Vector3(.25f,.35f,.27f),jeans);
            Part("Sneaker",PrimitiveType.Cube,leg,new Vector3(0,-.77f,.09f),new Vector3(.26f,.16f,.46f),shoe);
        }
        if(guard&&!professor)Part("Cap",PrimitiveType.Cylinder,model,new Vector3(0,2.14f,.035f),new Vector3(.48f,.065f,.5f),clothes);
        else if(!professor){
            Part("Backpack",PrimitiveType.Cube,model,new Vector3(0,1.23f,-.3f),new Vector3(.47f,.55f,.22f),bag);
            Part("Backpack pocket",PrimitiveType.Cube,model,new Vector3(0,1.1f,-.44f),new Vector3(.32f,.24f,.09f),clothes);
        }
        foreach(var r in GetComponentsInChildren<Renderer>())r.gameObject.layer=2;
    }

    void BuildProfessor() {
        Part("Head",PrimitiveType.Sphere,model,new Vector3(0,1.96f,-.02f),new Vector3(.59f,.78f,.45f),skin);
        Part("Grey hair back",PrimitiveType.Sphere,model,new Vector3(0,2.12f,-.10f),new Vector3(.56f,.42f,.32f),hair);
        Part("Grey beard",PrimitiveType.Sphere,model,new Vector3(0,1.67f,.012f),new Vector3(.43f,.25f,.22f),hair);
        Part("Shirt collar",PrimitiveType.Cube,model,new Vector3(0,1.40f,.165f),new Vector3(.26f,.34f,.11f),bag);
        bag.color = new Color(.85f,.86f,.83f);
        Part("Dark tie",PrimitiveType.Cube,model,new Vector3(0,1.36f,.228f),new Vector3(.065f,.31f,.024f),clothes);
        if (!ProfessorPortrait.Photo) return;
        portraitMaterial = Mat(Color.white);
        portraitMaterial.mainTexture = ProfessorPortrait.Photo;
        portraitMaterial.SetFloat("_Glossiness", .04f);
        var face = new GameObject("Face from supplied portrait");
        face.transform.SetParent(model, false);
        portraitMesh = ProfessorPortrait.FaceMesh();
        face.AddComponent<MeshFilter>().sharedMesh = portraitMesh;
        face.AddComponent<MeshRenderer>().sharedMaterial = portraitMaterial;
    }

    public void Sit() {
        leftLeg.localRotation = rightLeg.localRotation = Quaternion.Euler(-85, 0, 0);
        leftArm.localRotation = Quaternion.Euler(-55, 0, -7);
        rightArm.localRotation = Quaternion.Euler(-55, 0, 7);
    }
    public void MakeJensen() {
        Make(outfit:new Color(.025f,.025f,.028f));
        foreach(var renderer in model.GetComponentsInChildren<Renderer>()) {
            if(renderer.name=="Head" || renderer.name=="Hair" || renderer.name=="Eye" ||
                renderer.name.StartsWith("Backpack")) renderer.gameObject.SetActive(false);
        }
        clothes.SetFloat("_Glossiness",.7f);
        Part("Jensen head",PrimitiveType.Sphere,model,new Vector3(0,1.95f,-.05f),new Vector3(.62f,.82f,.44f),skin);
        hair.color=new Color(.47f,.47f,.47f);
        Part("Silver hair",PrimitiveType.Sphere,model,new Vector3(0,2.22f,-.06f),new Vector3(.64f,.37f,.44f),hair);
        var zipper=Part("Jacket zipper",PrimitiveType.Cube,model,new Vector3(0,1.25f,.21f),new Vector3(.025f,.55f,.025f),shoe);
        var photo=Resources.Load<Texture2D>("JensenPortrait");
        if(!photo) return;
        // Portrait UVs follow the face silhouette of the official 1920px headshot.
        Vector2[] outline={
            new Vector2(530,220),new Vector2(580,115),new Vector2(720,35),new Vector2(880,20),
            new Vector2(1010,100),new Vector2(1085,245),new Vector2(1100,435),new Vector2(1050,620),
            new Vector2(965,740),new Vector2(850,815),new Vector2(735,790),new Vector2(620,690),
            new Vector2(540,555),new Vector2(510,395)
        };
        var vertices=new Vector3[outline.Length+1];
        var uv=new Vector2[vertices.Length];
        var triangles=new int[outline.Length*3];
        var center=new Vector2(805,430);
        vertices[0]=new Vector3(0,1.95f,.32f);
        uv[0]=new Vector2(center.x/1920,1-center.y/1920);
        for(int i=0;i<outline.Length;i++) {
            vertices[i+1]=new Vector3((outline[i].x-center.x)*.0011f,1.95f+(center.y-outline[i].y)*.00105f,.20f);
            uv[i+1]=new Vector2(outline[i].x/1920,1-outline[i].y/1920);
            triangles[i*3]=0;triangles[i*3+1]=1+(i+1)%outline.Length;triangles[i*3+2]=i+1;
        }
        portraitMesh=new Mesh {vertices=vertices,uv=uv,triangles=triangles};
        portraitMesh.RecalculateNormals();portraitMesh.RecalculateBounds();
        portraitMaterial=new Material(Shader.Find("KubGU/Poster")){mainTexture=photo};
        var face=new GameObject("Jensen Huang portrait face");
        face.transform.SetParent(model,false);
        face.AddComponent<MeshFilter>().sharedMesh=portraitMesh;
        face.AddComponent<MeshRenderer>().sharedMaterial=portraitMaterial;
    }
    public void RaiseHand(float amount) {
        rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(-55,-165,amount),0,7);
    }
    public void Animate(float speed,float dt){
        if(!model)return;phase+=dt*(speed>.1f?9:1.5f);float stride=Mathf.Clamp01(speed/4)*32;
        float swing=Mathf.Sin(phase)*stride;leftLeg.localRotation=Quaternion.Euler(swing,0,0);rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
        leftArm.localRotation=Quaternion.Euler(-swing*.8f,0,-5);rightArm.localRotation=Quaternion.Euler(swing*.8f,0,5);
        model.localPosition=new Vector3(0,Mathf.Abs(Mathf.Sin(phase))*Mathf.Min(speed*.008f,.035f),0);
    }
    void OnDestroy(){foreach(var m in new[]{clothes,jeans,skin,hair,shoe,bag,portraitMaterial})if(m)Destroy(m);if(portraitMesh)Destroy(portraitMesh);}
}
}
