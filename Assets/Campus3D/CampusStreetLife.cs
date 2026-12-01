using System.Collections.Generic;
using UnityEngine;

namespace KubGU.ThreeD {
    public sealed class CampusStreetLife : MonoBehaviour {
        readonly List<GameObject> props=new List<GameObject>();
        readonly List<Material> materials=new List<Material>();
        Transform banker,bookseller;
        CampusAdventure game;
        string message;
        float messageTime;
        bool offeredBank, offeredBook, escaped;
        void Start() {
            game=GetComponent<CampusAdventure>();
            var root=new GameObject("Campus entrance / social encounters");
            props.Add(root);
            banker=Person(root.transform,new Vector3(4,.1f,-36),new Color(.12f,.43f,.26f),"Представитель банка");
            bookseller=Person(root.transform,new Vector3(-4,.1f,-35),new Color(.48f,.28f,.10f),"Продавец книг / Клуб вечного зачёта");
            Prop("Book",bookseller,new Vector3(.4f,1.2f,.22f),new Vector3(.35f,.5f,.1f),new Color(.55f,.10f,.12f));
            Prop("Card",banker,new Vector3(.4f,1.3f,.20f),new Vector3(.20f,.12f,.02f),Color.white);
            for(int i=0;i<5;i++) {
                var smoker=Person(root.transform,new Vector3(-12-i*1.3f,.1f,-38+i%2),new Color(.20f+i*.03f,.22f,.24f),"Курящий студент за воротами");
                Prop("Cigarette",smoker,new Vector3(.4f,1.43f,.15f),new Vector3(.025f,.025f,.17f),Color.white);
                var smoke=new GameObject("Cigarette smoke");
                smoke.transform.SetParent(smoker,false);smoke.transform.localPosition=new Vector3(.4f,1.48f,.25f);
                var ps=smoke.AddComponent<ParticleSystem>();
                var main=ps.main;main.startLifetime=2;main.startSpeed=.25f;main.startSize=.09f;
                main.startColor=new Color(.7f,.7f,.7f,.24f);main.maxParticles=20;main.simulationSpace=ParticleSystemSimulationSpace.World;
                var emission=ps.emission;emission.rateOverTime=4;
                var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=12;shape.radius=.02f;
                smoke.transform.rotation=Quaternion.Euler(-90,0,0);
                var material=new Material(Shader.Find("Sprites/Default"));
                materials.Add(material);ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;
            }
            // Gates leave the centre wide enough for the player and crowd.
            for(int side=-1;side<=1;side+=2) {
                for(int bar=0;bar<17;bar++)
                    Prop("Gate bar",root.transform,new Vector3(side*(7+bar*.5f),1.2f,-33),new Vector3(.06f,2.4f,.06f),new Color(.17f,.19f,.20f));
            }
        }
        Transform Person(Transform parent,Vector3 position,Color color,string name) {
            var person=new GameObject(name);person.transform.SetParent(parent,false);person.transform.position=position;
            person.AddComponent<CampusAvatar>().Make(outfit:color,variation:3);
            return person.transform;
        }
        void Prop(string name,Transform parent,Vector3 position,Vector3 size,Color color) {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.name=name;
            part.transform.SetParent(parent,false);part.transform.localPosition=position;part.transform.localScale=size;
            Destroy(part.GetComponent<Collider>());
            var material=new Material(Shader.Find("Standard")){color=color};materials.Add(material);
            part.GetComponent<Renderer>().sharedMaterial=material;
        }
        void Say(string text) {message=text;messageTime=6;}
        void Update() {
            messageTime-=Time.deltaTime;
            if(!game.Student || game.State!=CampusAdventure.Mode.Playing) return;
            var player=game.Student.position;
            if(!offeredBank && Vector3.Distance(player,banker.position)<5) {
                offeredBank=true;Say("Банк · Молодой человек, карту за две минуты!\n[Shift] У тебя экзамен. Можно просто уйти.");
            } else if(!offeredBook && Vector3.Distance(player,bookseller.position)<5) {
                offeredBook=true;Say("Клуб вечного зачёта · Книга откроет вам истину!\nГерой · В ней есть алгоритм Кируса — Бека?");
            }
            if(offeredBank && !escaped && player.z>-23) {
                escaped=true;Say("Таня · Молодец. До аудитории дошёл без новой карты.");
            }
            if(offeredBank && !escaped) {
                Vector3 direction=player-banker.position;direction.y=0;
                if(direction.sqrMagnitude>2 && direction.sqrMagnitude<49)
                    banker.position+=direction.normalized*Time.deltaTime*1.3f;
                banker.rotation=Quaternion.LookRotation(direction.sqrMagnitude>.01f?direction:Vector3.forward);
            }
        }
        void OnGUI() {
            if(messageTime<=0 || game.State!=CampusAdventure.Mode.Playing) return;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/800f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-800*scale)/2),Quaternion.identity,Vector3.one*scale);
            GUI.Box(new Rect(305,505,670,105),"");
            GUI.Label(new Rect(325,519,630,85),message,new GUIStyle(GUI.skin.label){fontSize=21,wordWrap=true});
        }
        void OnDestroy() {
            foreach(var prop in props) if(prop) Destroy(prop);
            foreach(var material in materials) if(material) Destroy(material);
        }
    }
}
