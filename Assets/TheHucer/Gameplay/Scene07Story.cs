using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using static FinaleFilm;

public sealed partial class Scene07Story : MonoBehaviour
{
    public MinhPlayerController player;
    public GameObject room,school,folder,cuffs,drawing,memoryGrille;
    public Transform phone,door,spirit,minh,nam,an,crowd,tall,shorter;
    public Light bulb,window;
    public Renderer tube,screen;
    public Material[] dial;
    public AudioClip slam,steps,tone,ring,operatorVoice,scare;
    public Transform[] leaves;
    public Vector3[] pivots;
    public int leftCount;
    public int Checkpoint {get;private set;}
    internal string Shot=>film?.shot;
    internal string Dialogue=>film?.line;
    internal bool Ended,Choice;
    bool report,started;
    int saved;
    int Index=>report?4:5;
    string Title=>report?"Sẽ có những con cá phải trả gió":"BAD ENDING";
    string error;
    AudioSource audioFX;
    FinaleFilm film;
    Vector3 desk=>folder.transform.position;
    static readonly Vector3 pillow=new Vector3(.55f,.84f,2.53f),sitting=new Vector3(.62f,1.32f,2.42f);
    readonly Vector3 phoneRest=new Vector3(.19f,-.41f,.19f);
    public void Restore(int at)
    {
        saved=at;
        if(started)BeginOrResume(false);
    }
    public void BeginOrResume(bool fresh)
    {
        StopAllCoroutines();
        started=true;player.GameplayInputEnabled=false;Choice=Ended=false;
        film=new FinaleFilm(player);
        audioFX=GetComponent<AudioSource>();audioFX.Stop();
        player.view.farClipPlane=240;
        player.view.nearClipPlane=.012f;
        player.view.clearFlags=CameraClearFlags.SolidColor;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        Checkpoint=fresh?0:saved;
        StartCoroutine(Wake());
    }
    void Bedroom(bool morning)
    {
        school.SetActive(false);room.SetActive(true);spirit.gameObject.SetActive(false);
        door.rotation=Quaternion.identity;
        phone.gameObject.SetActive(false);bulb.enabled=!morning;
        window.intensity=morning?4:.48f;window.color=morning?new Color(1,.93f,.8f):new Color(.35f,.48f,1);
        if(tube)tube.enabled=!morning;
        RenderSettings.ambientLight=morning?new Color(.64f,.65f,.7f):new Color(.23f,.26f,.39f);
        player.view.backgroundColor=morning?new Color(.87f,.91f,.97f):new Color(.04f,.07f,.1f);
    }
    void DeskShot()=>film.Frame(new Vector3(1.79f,1.32f,2.46f),desk,43);
    IEnumerator Wake()
    {
        Bedroom(true);
        if(Checkpoint==0)
        {
            film.shot="Wake";
            yield return film.Move(4.5f,t=>{
                float v=Ease((t-.12f)*1.14f);
                film.black=1-Ease(t*3);
                film.blink=Mathf.Pow(.5f+.5f*Mathf.Cos(t*5*Mathf.PI),5)*(1-Ease(t));
                film.Frame(Vector3.Lerp(pillow,sitting,v),Vector3.Lerp(new Vector3(.7f,2.7f,1.68f),new Vector3(1.15f,1.1f,.25f),v),66,14*(1-v));
            });
            yield return film.Say("MINH","Mơ kiểu *** gì vậy");
            yield return film.Move(3.5f,t=>{
                float p=Ease(t);
                film.Frame(Vector3.Lerp(sitting,new Vector3(1.79f,1.32f,2.46f),p),Vector3.Lerp(new Vector3(1.15f,1.1f,.25f),desk,Ease(t*1.55f)),66-23*p);
            });
            film.shot="Desk";yield return film.Say("MINH","Huh???");
        }
        DeskShot();
        if(Checkpoint<2)
        {
            Checkpoint=1;film.shot="Choice";Choice=true;
            while(Choice)yield return null;
        }
        report=Checkpoint==2;
        if(report)yield return CallAndReport();
        else yield return Ignore();
        film.black=1;film.shot="Ending";Ended=true;
        if(!HucerEndingArchive.Unlock(Index,report?"TRUE ENDING":Title,report?"TRUE ENDING":"BAD ENDING",out var issue))error=issue;
    }
    internal void Decide(bool call)
    {
        if(!Choice || film.Blocked)return;
        report=call;
        if(!HucerEndingArchive.CaptureDecision(Index,"C07_HoSo",player,out error))Debug.LogWarning(error);
        Checkpoint=report?2:3;
        Choice=false;
    }
    void Play(AudioClip clip,float volume=.8f){if(clip)audioFX.PlayOneShot(clip,volume);}
    // The contact point is measured on the actual phone panel, in dial texture coordinates.
    Transform DialHand()
    {
        var palm=new GameObject("Minh · Tay trái").transform;
        palm.SetParent(phone,false);
        var surface=phone.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).First(m=>m.name=="Hand");
        var shape=Resources.Load<Mesh>("Finale/Limb");
        void Segment(Vector3 a,Vector3 b,float w)
        {
            var t=new GameObject("Tay").transform;t.SetParent(palm,false);
            t.localPosition=(a+b)*.5f;t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            t.localScale=new Vector3(w,(a-b).magnitude+.003f,w);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=shape;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=surface;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var joint=new Vector3(.025f,-.014f,-.011f);
        var baseJoint=new Vector3(.061f,-.042f,-.021f);
        Segment(Vector3.zero,joint,.014f);Segment(joint,baseJoint,.016f);
        Segment(baseJoint,new Vector3(.112f,-.103f,-.034f),.047f);
        for(int i=0;i<3;i++)Segment(baseJoint+Vector3.down*(i*.014f+.009f),new Vector3(.041f+i*.004f,-.064f-i*.014f,-.038f),.015f);
        return palm;
    }
    IEnumerator CallAndReport()
    {
        film.shot="Phone";phone.gameObject.SetActive(true);screen.sharedMaterial=dial[0];
        var b=screen.GetComponent<MeshFilter>().sharedMesh.bounds;
        var basis=phone.worldToLocalMatrix*screen.transform.localToWorldMatrix;
        float z=.5f*Mathf.Abs(basis.MultiplyVector(b.size).y)/(Mathf.Tan(player.view.fieldOfView*Mathf.Deg2Rad*.5f)*.87f)-basis.MultiplyPoint3x4(b.center).z;
        yield return film.Move(.81f,t=>{
            phone.localPosition=Vector3.Lerp(phoneRest,new Vector3(0,0,z),Ease(t));
            phone.localRotation=Quaternion.Slerp(Quaternion.Euler(-65,34,-27),Quaternion.identity,Ease(t));
        });
        var finger=DialHand();
        var center=basis.MultiplyPoint3x4(b.center);var size=basis.MultiplyVector(b.size);
        var away=new Vector3(.19f,-.12f,-.025f);
        finger.localPosition=away;
        for(int i=1;i<=4;i++)
        {
            if(i==1)film.shot="Tap";
            var p=finger.localPosition;
            float x=i==4?210:i==3?318:102,y=i==4?735:319;
            var contact=center+new Vector3((.5f-x/420)*Mathf.Abs(size.x),(.5f-y/906)*Mathf.Abs(size.y),-.007f);
            yield return film.Move(i==2?.14f:.32f,t=>finger.localPosition=Vector3.Lerp(p,contact,Ease(t)));
            screen.sharedMaterial=dial[Mathf.Min(i,3)];Play(tone,.45f);
            var lift=i>=3?away:contact+new Vector3(.016f,-.007f,-.009f);
            yield return film.Move(.21f,t=>finger.localPosition=Vector3.Lerp(contact,lift,Ease(t)));
            if(i==3){film.shot="Dial";yield return new WaitForSeconds(.97f);}
        }
        Destroy(finger.gameObject);
        yield return film.Move(.44f,t=>film.black=t);
        film.shot="Ring";phone.gameObject.SetActive(false);
        for(int i=0;i<2;i++){Play(ring);yield return new WaitForSeconds(1.52f);}
        Play(operatorVoice);
        yield return film.Say("113","Alo 113 xin nghe",null,2.55f);
        yield return film.Say("MINH","Dạ vâng, có một vài thứ em muốn gửi lên đồn công an ạ");
        yield return film.Say("MINH","Quanh địa chỉ xxx có trụ sở nào gần nhất ạ?");
        yield return Morning();
        yield return Arrest();
        yield return Rumour();
    }
    IEnumerator Ignore()
    {
        film.shot="Ignore";
        yield return film.Move(2.1f,t=>{
            film.Frame(Vector3.Lerp(new Vector3(1.79f,1.32f,2.46f),new Vector3(1.46f,1.65f,1.63f),Ease(t)),Vector3.Lerp(desk,new Vector3(1.23f,1.21f,0),Ease(t)),43+21*t);
            film.black=Ease((t-.72f)*4);
        });
        yield return Morning();
        yield return Critique();
        Bedroom(false);
        film.shot="Night";
        var start=new Vector3(1.3f,.01f,-.62f);
        var look=new Vector3(1.28f,1.16f,0);
        film.Frame(pillow,look,69,6);
        yield return film.Move(1.8f,t=>film.black=1-Ease(t));
        for(int i=0;i<6;i++)
        {
            bulb.enabled=i%2==1;if(tube)tube.enabled=bulb.enabled;
            if(!bulb.enabled)Play(tone,.28f);
            yield return new WaitForSeconds(i==2?.34f:.115f);
        }
        bulb.enabled=false;if(tube)tube.enabled=false;
        yield return new WaitForSeconds(.66f);
        spirit.gameObject.SetActive(true);spirit.SetPositionAndRotation(start,Quaternion.identity);
        var hair=spirit.GetComponentInChildren<SkinnedMeshRenderer>();
        int spread=hair.sharedMesh.GetBlendShapeIndex("HairSpread");
        hair.SetBlendShapeWeight(spread,0);
        var fear=new MaterialPropertyBlock();
        int skin=Array.FindIndex(hair.sharedMaterials,m=>m.shader.name=="TheHucer/HaFace");
        var light=spirit.gameObject.AddComponent<Light>();light.type=LightType.Point;
        light.range=2.74f;light.intensity=.55f;light.color=new Color(.46f,.62f,1);
        Play(slam);film.shot="Burst";
        yield return film.Move(.52f,t=>{
            door.rotation=Quaternion.Euler(0,-99*(1-Mathf.Pow(1-t,4)),0);
            film.Frame(pillow,look,69,6+Mathf.Sin(t*29)*2*(1-t));
        });
        Play(scare);film.shot="Rush";
        yield return film.Move(1.51f,t=>{
            float p=.5f*t+.5f*t*t;
            var pos=Vector3.Lerp(start,pillow+new Vector3(.075f,-.76f,-.24f),p);
            pos.y+=.055f*Mathf.Abs(Mathf.Sin(t*20));
            spirit.SetPositionAndRotation(pos,Quaternion.LookRotation(Vector3.ProjectOnPlane(pillow-pos,Vector3.up)));
            Walk(spirit,t*2.7f);
            float reveal=Ease((t-.32f)*2.55f);
            hair.SetBlendShapeWeight(spread,74*reveal);
            fear.SetFloat("_Reveal",reveal);hair.SetPropertyBlock(fear,skin);
            film.Frame(pillow,Vector3.Lerp(look,pos+Vector3.up*1.38f,Ease(2*t)),69+5*t,6-8*t);
            film.black=Ease((t-.63f)*2.86f);
        });
        yield return new WaitForSeconds(.8f);
    }
    void OnGUI()
    {
        if(!started)return;
        film.Draw(()=>{
            if(Choice)
            {
                if(film.Button(635,"Báo cảnh sát"))Decide(true);
                if(film.Button(716,"Không báo cảnh sát"))Decide(false);
            }
            if(!Ended)return;
            if(report)film.Caption(237,"TRUE ENDING",25,true);
            film.Caption(302,Title,52);
            if(film.Button(518,"Quay lại lựa chọn"))
            {
                if(!HucerMainMenu.Instance.ReplayEnding(Index))UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Scene07");
            }
            if(film.Button(602,"Về menu chính"))HucerMainMenu.Instance.ShowRoot();
            if(!string.IsNullOrEmpty(error))film.Caption(723,error,18);
        });
    }
}
