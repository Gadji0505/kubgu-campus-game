using System;
using System.Collections.Generic;
using UnityEngine;

namespace KubGU.ThreeD {
    public sealed class CampusTramIntro : MonoBehaviour {
        Camera view;
        Action arrive;
        bool demo;
        float elapsed;
        public float Elapsed => elapsed;
        Transform scenery, cabin;
        readonly List<Material> materials=new List<Material>();
        Material Mat(Color color) {
            var material=new Material(Shader.Find("Standard")){color=color};
            materials.Add(material);
            return material;
        }
        void Box(string name,Vector3 position,Vector3 size,Material material,Transform parent) {
            var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name=name;
            part.transform.SetParent(parent,false);
            part.transform.localPosition=position;
            part.transform.localScale=size;
            part.GetComponent<Renderer>().sharedMaterial=material;
            Destroy(part.GetComponent<Collider>());
        }
        public void Begin(Camera camera,Action onArrival,bool automatic) {
            view=camera;arrive=onArrival;demo=automatic;
            cabin=new GameObject("Tram opening cinematic").transform;
            cabin.position=new Vector3(0,0,-220);
            scenery=new GameObject("Moving Stavropolskaya street").transform;
            scenery.SetParent(cabin,false);
            var red=Mat(new Color(.56f,.10f,.08f));
            var cream=Mat(new Color(.72f,.73f,.66f));
            var dark=Mat(new Color(.13f,.15f,.16f));
            var blue=Mat(new Color(.12f,.27f,.40f));
            Box("Tram floor",new Vector3(0,0,0),new Vector3(3.6f,.2f,13),dark,cabin);
            Box("Tram roof",new Vector3(0,3,0),new Vector3(3.6f,.18f,13),cream,cabin);
            for(int side=-1;side<=1;side+=2) {
                Box("Window lower wall",new Vector3(side*1.75f,.65f,0),new Vector3(.15f,1.3f,13),cream,cabin);
                for(int i=0;i<6;i++) {
                    Box("Window frame",new Vector3(side*1.75f,2,-5+i*2),new Vector3(.13f,1.8f,.12f),cream,cabin);
                    Box("Seat",new Vector3(side*1.1f,.6f,-4+i*1.7f),new Vector3(.8f,.22f,.7f),red,cabin);
                    Box("Seat back",new Vector3(side*1.1f,1,-4.4f+i*1.7f),new Vector3(.8f,.9f,.13f),red,cabin);
                }
            }
            Box("Handrail",new Vector3(.3f,1.5f,-1),new Vector3(.045f,3,.045f),cream,cabin);
            for(int i=0;i<12;i++) {
                Box("Street building",new Vector3(-10,4,-60+i*12),new Vector3(8,8+(i%3)*2,7),cream,scenery);
                Box("Street window",new Vector3(-5.94f,4,-60+i*12),new Vector3(.05f,3,4),blue,scenery);
            }
            for(int i=0;i<4;i++) {
                var person=new GameObject("Tram passenger");
                person.transform.SetParent(cabin,false);
                person.transform.localPosition=new Vector3(1.1f,-.2f,-3+i*1.7f);
                person.transform.localRotation=Quaternion.Euler(0,180,0);
                var avatar=person.AddComponent<CampusAvatar>();
                avatar.Make(variation:i+1);avatar.Sit();
            }
            view.transform.position=cabin.position+new Vector3(.55f,1.65f,2);
            view.transform.LookAt(cabin.position+new Vector3(-2.5f,1.55f,-2));
        }
        void Update() {
            elapsed+=Time.deltaTime;
            scenery.localPosition=new Vector3(0,0,Mathf.Repeat(elapsed*6,12));
            view.transform.position=cabin.position+new Vector3(.55f,1.65f+Mathf.Sin(elapsed*13)*.008f,2);
            if(elapsed>18 || (!demo && Input.GetKeyDown(KeyCode.Return))) {
                arrive?.Invoke();
                Destroy(this);
            }
        }
        void OnGUI() {
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/800f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-800*scale)/2),Quaternion.identity,Vector3.one*scale);
            var text=new GUIStyle(GUI.skin.label){fontSize=22,wordWrap=true};
            var small=new GUIStyle(text){fontSize=17};
            GUI.Box(new Rect(695,55,540,690),"");
            GUI.Label(new Rect(720,80,485,40),"Telegram · Таня, староста",text);
            GUI.Label(new Rect(720,143,485,110),"Ребят, автомат по «Основам компьютерной графики» отменяется. Будет экзамен. Все в 101-ю!",text);
            if(elapsed>3) {
                var meme=CampusMemes.Picture("07");
                if(meme) GUI.DrawTexture(new Rect(720,266,485,307),meme,ScaleMode.ScaleToFit);
                GUI.Label(new Rect(720,590,480,75),"Я · Уже еду.\nТаня · Главное, не оформляй карту у ворот.",text);
            }
            GUI.Label(new Rect(45,690,600,72),"Трамвай · Ставропольская\nEnter — приехать к университету",small);
        }
        void OnDestroy() {
            if(cabin) Destroy(cabin.gameObject);
            foreach(var material in materials) Destroy(material);
        }
    }
}
