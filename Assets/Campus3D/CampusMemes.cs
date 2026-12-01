using System.Collections.Generic;
using UnityEngine;

namespace KubGU.ThreeD {
    public sealed class CampusMemes : MonoBehaviour {
        readonly List<Material> materials = new List<Material>();
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        public static Texture2D Picture(string name) {
            if (!pictures.TryGetValue(name,out var texture)) {
                texture = Resources.Load<Texture2D>("Memes/"+name);
                pictures[name] = texture;
            }
            return texture;
        }
        public static string Caption(int number) {
            switch (number) {
                case 2: return "они что-то добавляют в булочку с корицей от чего нам хочется возвращаться в универ";
                case 5: return "когда на лекции попросили убрать ноутбуки и телефоны и теперь надо слушать лекцию";
                case 6: return "я после столовки";
                default: return "";
            }
        }
        public static void Gallery(Transform parent, bool classroom) {
            var gallery = new GameObject("Student meme posters").AddComponent<CampusMemes>();
            gallery.transform.SetParent(parent,false);
            int[] posters = classroom ? new[]{10,11,12,13,14,16,17,18,19,20,8,9} :
                new[]{2,3,4,5,6,8,9,10,11,12,13,14,16,17,18,19,20};
            for (int i = 0; i < posters.Length; i++) {
                int side = i%2 == 0 ? -1 : 1;
                // Mount in front of the innermost wall trim and structural columns.
                var position = classroom ? new Vector3(side*9.15f,2.65f,-7.3f+(i/2)*2.8f) :
                    new Vector3(side*11.23f,2.2f,25.7f+(i/2)*1.95f);
                gallery.Poster(posters[i],position,side<0?90:-90,classroom?1.7f:1.42f);
            }
        }
        void Poster(int number, Vector3 position, float yaw, float width) {
            var texture = Picture(number==14?"14-15":number.ToString("00"));
            if (!texture) return;
            string caption = Caption(number);
            float header = caption.Length > 30 ? .53f : caption.Length > 0 ? .24f : 0;
            float imageHeight = Mathf.Min(1.5f-header,width*texture.height/texture.width);
            float imageWidth = imageHeight*texture.width/texture.height;
            float height = imageHeight+header;
            var poster = new GameObject("Poster "+number).transform;
            poster.SetParent(transform,false);
            poster.localPosition = position;
            poster.localRotation = Quaternion.Euler(0,yaw+180,0);
            Panel(poster,"Paper backing",Texture2D.whiteTexture,new Vector3(0,0,0),new Vector2(width,height));
            Panel(poster,"Photograph",texture,new Vector3(0,-header*.5f,-.008f),new Vector2(imageWidth,imageHeight));
            if (caption.Length == 0) return;
            var labelObject = new GameObject("Poster caption");
            labelObject.transform.SetParent(poster,false);
            labelObject.transform.localPosition = new Vector3(0,(height-header)*.5f,-.016f);
            var text = labelObject.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize=64; text.characterSize=.1f;
            text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center;
            text.color=new Color(.07f,.12f,.14f);
            var words=caption.Split(' ');
            string line="",wrapped="";
            foreach(string word in words) {
                if(line.Length+word.Length>31) { wrapped+=line.TrimEnd()+"\n";line=""; }
                line+=word+" ";
            }
            text.text=wrapped+line;
            var renderer=labelObject.GetComponent<MeshRenderer>();
            var fontMaterial=new Material(text.font.material);
            fontMaterial.shader=Shader.Find("KubGU/WorldText");
            materials.Add(fontMaterial);
            renderer.sharedMaterial = fontMaterial;
            Vector3 bounds=renderer.localBounds.size;
            if(bounds.x>0 && bounds.y>0)
                labelObject.transform.localScale=Vector3.one*Mathf.Min(width*.94f/bounds.x,header*.84f/bounds.y);
        }
        void Panel(Transform parent,string name,Texture2D texture,Vector3 position,Vector2 size) {
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name=name;
            quad.transform.SetParent(parent,false);
            quad.transform.localPosition=position;
            quad.transform.localScale=new Vector3(size.x,size.y,1);
            Destroy(quad.GetComponent<Collider>());
            var material=new Material(Shader.Find("KubGU/Poster")){mainTexture=texture};
            materials.Add(material);
            quad.GetComponent<Renderer>().sharedMaterial=material;
        }
        void OnDestroy() {
            foreach(var material in materials) Destroy(material);
        }
    }
}
