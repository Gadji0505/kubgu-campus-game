using UnityEngine;

namespace KubGU {
/// <summary>Unity adapter: input, UI, audio, persistence. No game rules here.</summary>
public sealed class CampusGame : MonoBehaviour {
    public GameObject wallPrefab;
    CampusSession session;CampusView campusView;AudioSource audioSource;
    public CampusSession Session => session;
    public bool DemoActive { get; set; }
    public Vector2Int DemoDirection { get; set; }
    int unlocked,best;float volume,toastTime;bool muted;string toast="";
    GUIStyle title,body,small,button,eyebrow;
    readonly Color panel=new Color(.025f,.045f,.075f,.97f),accent=new Color(.18f,.8f,1);
    void Awake(){
        Application.targetFrameRate=60;unlocked=Mathf.Clamp(PlayerPrefs.GetInt("KubGU.Unlocked",1),1,3);best=PlayerPrefs.GetInt("KubGU.Best",0);
        volume=Mathf.Clamp01(PlayerPrefs.GetFloat("KubGU.Volume",.35f));muted=PlayerPrefs.GetInt("KubGU.Muted",0)!=0;
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.volume=volume;campusView=gameObject.AddComponent<CampusView>();
        session=new CampusSession();session.LevelStarted+=OnLevel;session.CreditCollected+=OnCredit;session.GuardHit+=OnHit;session.StateChanged+=OnState;
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--record-demo")>=0)gameObject.AddComponent<CampusDemo>();
    }
    void OnLevel(){campusView.Build(session,wallPrefab);unlocked=Mathf.Max(unlocked,session.Floor);Save();Toast("Этаж "+session.Floor+". Собери зачёты и найди зелёную аудиторию.");Tone(720,.2f);}
    void OnCredit(int index){Tone(440+session.Collected*90,.12f);Toast("Зачёт получен: "+session.Collected+" / "+session.Taken.Length);}
    void OnHit(){Tone(130,.2f);Toast("Охранник: пропуск! −1 попытка. Защита на 4 секунды.");}
    void OnState(SessionState state){if(state==SessionState.Lost){Tone(110,.4f);Save();}if(state==SessionState.Won){Tone(880,.4f);Save();}}
    void OnApplicationPause(bool paused){if(paused&&session!=null){if(session.State==SessionState.Playing)session.TogglePause();Save();}}
    void OnApplicationFocus(bool focused){if(!focused&&!DemoActive&&session!=null&&session.State==SessionState.Playing)session.TogglePause();}
    void OnApplicationQuit(){if(session!=null)Save();}
    void OnDestroy(){if(session==null)return;session.LevelStarted-=OnLevel;session.CreditCollected-=OnCredit;session.GuardHit-=OnHit;session.StateChanged-=OnState;}
    void Update(){
        if(Input.GetKeyDown(KeyCode.Escape))session.TogglePause();var direction=Vector2Int.zero;
        if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow))direction=Vector2Int.up;
        else if(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow))direction=Vector2Int.down;
        else if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow))direction=Vector2Int.left;
        else if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow))direction=Vector2Int.right;
        session.Tick(Time.deltaTime,DemoActive?DemoDirection:direction);
        if(session.State==SessionState.Playing){toastTime-=Time.deltaTime;if(Input.GetKeyDown(KeyCode.H)){var path=session.RequestHint();if(path.Count>0){campusView.ShowHint(path);Toast("Маршрут A*: −20 очков. Подсказка видна 4 секунды.");}else Toast("Подсказка будет готова через "+Mathf.CeilToInt(session.HintCooldown)+" с.");}}
        campusView.Display(session,Time.deltaTime);
    }
    void Save(){if(DemoActive)return;best=Mathf.Max(best,session.Score);PlayerPrefs.SetInt("KubGU.Unlocked",unlocked);PlayerPrefs.SetInt("KubGU.Best",best);PlayerPrefs.SetFloat("KubGU.Volume",volume);PlayerPrefs.SetInt("KubGU.Muted",muted?1:0);PlayerPrefs.Save();}
    void Toast(string text){toast=text;toastTime=4;}
    void Tone(float hz,float seconds){if(muted)return;int count=(int)(22050*seconds);var data=new float[count];for(int i=0;i<count;i++)data[i]=Mathf.Sin(2*Mathf.PI*hz*i/22050)*.25f*(1f-(float)i/count);var clip=AudioClip.Create("Campus tone",count,1,22050,false);clip.SetData(data,0);audioSource.PlayOneShot(clip);Destroy(clip,seconds+1);}
    void Styles(){
        if(title!=null)return;title=new GUIStyle(GUI.skin.label){fontSize=36,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};title.normal.textColor=Color.white;
        body=new GUIStyle(title){fontSize=18,fontStyle=FontStyle.Normal};small=new GUIStyle(body){fontSize=14};eyebrow=new GUIStyle(body){fontSize=12,fontStyle=FontStyle.Bold};eyebrow.normal.textColor=accent;button=new GUIStyle(GUI.skin.button){fontSize=19,fontStyle=FontStyle.Bold};
    }
    void Fill(Rect r,Color c){var before=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=before;}
    void OnGUI(){
        Styles();float scale=Mathf.Min(Screen.width/1100f,Screen.height/760f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1100*scale)/2,(Screen.height-760*scale)/2),Quaternion.identity,new Vector3(scale,scale,1));
        if(session.State==SessionState.Playing){DrawHud();return;}
        Fill(new Rect(210,70,680,640),panel);Fill(new Rect(210,70,680,4),accent);GUI.Label(new Rect(240,92,620,30),"КУБГУ / CAMPUS QUEST",eyebrow);
        string heading=session.State==SessionState.Menu?"УСПЕТЬ НА ЭКЗАМЕН":session.State==SessionState.Paused?"ПАУЗА":session.State==SessionState.Won?"СЕССИЯ ЗАКРЫТА!":"ПОПРОБУЙ ЕЩЁ РАЗ";
        GUI.Label(new Rect(240,128,620,70),heading,title);if(session.State==SessionState.Menu)DrawMenu();else DrawResult();
        GUI.Label(new Rect(280,502,540,25),"ГРОМКОСТЬ",eyebrow);float nextVolume=GUI.HorizontalSlider(new Rect(350,540,400,25),volume,0,1);bool nextMuted=GUI.Toggle(new Rect(450,570,250,25),muted,"Без звука");
        if(!Mathf.Approximately(nextVolume,volume)||nextMuted!=muted){volume=nextVolume;muted=nextMuted;audioSource.volume=volume;Save();}
        GUI.Label(new Rect(245,615,610,65),"WASD / стрелки • H: подсказка • Esc: пауза\nЗолотой — зачёт · Зелёный — аудитория\nУчебная игра. Неофициальный проект о КубГУ.",small);
    }
    void DrawMenu(){
        GUI.Label(new Rect(255,208,590,105),"Собери все зачёты и найди экзаменационную аудиторию. Охранник идёт по кратчайшему пути — не стой на месте!\nТри этажа. Три попытки. Одна сессия.",body);
        if(GUI.Button(new Rect(330,332,440,48),"Начать сессию",button))session.Begin();
        if(unlocked>1&&GUI.Button(new Rect(330,394,440,42),"Продолжить с этажа "+unlocked,button))session.Begin(unlocked);
        GUI.Label(new Rect(260,450,580,35),"Рекорд: "+best+" очков",body);
    }
    void DrawResult(){
        string detail=session.State==SessionState.Won?"Все три этажа пройдены. Очки: "+session.Score+"\nВремя сессии: "+Mathf.RoundToInt(session.Elapsed)+" с":session.State==SessionState.Lost?"Закончились попытки или время.\nОчки: "+session.Score:"Таймер, охранник и анимации остановлены.";
        GUI.Label(new Rect(270,212,560,90),detail,body);
        if(GUI.Button(new Rect(330,332,440,48),session.State==SessionState.Paused?"Продолжить":"Новая сессия",button)){if(session.State==SessionState.Paused)session.TogglePause();else session.Begin();}
        if(GUI.Button(new Rect(330,394,440,42),"В меню",button)){Save();session.ReturnToMenu();}
    }
    void DrawHud(){
        Fill(new Rect(15,10,1070,76),panel);Fill(new Rect(15,10,4,76),accent);
        GUI.Label(new Rect(25,12,1050,36),"КУБГУ / ЭТАЖ "+session.Floor+"     Зачёты "+session.Collected+"/"+session.Taken.Length+"     Время "+Mathf.CeilToInt(session.Remaining)+"     Попытки "+session.Lives+"     Очки "+session.Score,body);
        GUI.Label(new Rect(20,49,1060,27),"WASD / стрелки — движение     H — маршрут (−20 очков)     Esc — пауза"+(session.Immunity>0?"     ЩИТ":""),small);
        if(toastTime>0){Fill(new Rect(95,695,910,48),panel);GUI.Label(new Rect(105,700,890,36),toast,body);}
    }
}
}
