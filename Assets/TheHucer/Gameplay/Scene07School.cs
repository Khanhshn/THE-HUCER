using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using static FinaleFilm;

public sealed partial class Scene07Story
{
    readonly Dictionary<Transform,Dictionary<string,Transform>> skeletons=new Dictionary<Transform,Dictionary<string,Transform>>();
    Transform Bone(Transform actor,string id)
    {
        if(!skeletons.TryGetValue(actor,out var skeleton))
            skeletons[actor]=skeleton=actor.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
        return skeleton[id];
    }
    void Arms(Transform a,string side,Vector3 upper,Vector3 lower)
    {
        var elbow=Bone(a,side+"LowerArm");
        Aim(Bone(a,side+"UpperArm"),elbow,a.TransformDirection(upper));
        Aim(elbow,Bone(a,side+"Hand"),a.TransformDirection(lower));
    }
    void Walk(Transform a,float beat,bool restrained=false)
    {
        foreach(var side in new[]{"Left","Right"})
        {
            float swing=(side=="Left"?1:-1)*Mathf.Sin(beat*6.283f);
            var knee=Bone(a,side+"LowerLeg");
            Aim(Bone(a,side+"UpperLeg"),knee,a.TransformDirection(new Vector3(0,-1,.48f*swing)));
            Aim(knee,Bone(a,side+"Foot"),a.TransformDirection(new Vector3(0,-1,.28f*swing-.28f)));
            if(!restrained)Arms(a,side,new Vector3(0,-1,-.46f*swing),new Vector3(0,-1,.35f-.4f*swing));
        }
    }
    readonly Vector3 podium=new Vector3(.15f,0,-10.78f);
    readonly Vector3 friends=new Vector3(-2.55f,1.23f,-2.66f);
    void Exterior(float t)
    {
        film.Frame(Vector3.Lerp(new Vector3(-36,-7,22.7f),new Vector3(-112,2,22.7f),t),new Vector3(-5,-4.4f,22.7f),54);
    }
    IEnumerator Morning()
    {
        film.shot="Morning";room.SetActive(false);school.SetActive(true);
        RenderSettings.ambientLight=new Color(.75f,.78f,.82f);
        player.view.backgroundColor=new Color(.66f,.81f,.91f);
        an.SetPositionAndRotation(podium,Quaternion.Euler(0,-10,0));
        Exterior(.34f);
        yield return film.Move(2.8f,t=>{Exterior(.34f-.19f*t);film.black=1-Ease(t*2);});
        film.shot="Class";
        yield return film.Move(3.35f,t=>{
            film.Frame(Vector3.Lerp(new Vector3(-3.8f,2.03f,-.85f),new Vector3(-2.29f,1.77f,-3.62f),Ease(t)),podium+Vector3.up*1.28f,62);
            Arms(an,"Right",new Vector3(.23f,-.6f,.6f),new Vector3(0,.36f+.33f*Mathf.Sin(12*t),.66f));
        });
    }
    void Open(float t)
    {
        for(int i=0;i<leaves.Length;i++)
        {
            var pivot=pivots[i<leftCount?0:1];
            leaves[i].RotateAround(pivot,Vector3.up,(i<leftCount?-84:84)*t);
        }
    }
    IEnumerator Arrest()
    {
        film.shot="Entry";
        tall.gameObject.SetActive(true);shorter.gameObject.SetActive(true);
        var doorPos=(pivots[0]+pivots[1])*.5f;doorPos.y=0;
        var first=doorPos+Vector3.left*1.05f;
        var second=first+Vector3.left*.95f;
        var beside=podium+new Vector3(-.68f,0,.16f);
        var near=podium+new Vector3(.67f,0,.14f);
        var heads=crowd.GetComponentsInChildren<Transform>().Where(t=>t.name=="Head").Concat(new[]{Bone(minh,"Head"),Bone(nam,"Head")}).ToArray();
        var rests=heads.Select(t=>t.rotation).ToArray();
        float opened=0;
        Play(slam,.64f);Play(steps);
        yield return film.Move(3.35f,t=>{
            float amount=Ease(t*6);
            Open(amount-opened);opened=amount;
            float a=Ease(t*1.3f),b=Ease((t-.08f)*1.09f);
            tall.SetPositionAndRotation(Vector3.Lerp(first,beside,a),Quaternion.Euler(0,90,0));
            shorter.SetPositionAndRotation(Vector3.Lerp(second,near,b)+Vector3.forward*(.83f*Mathf.Sin(b*Mathf.PI)),Quaternion.Euler(0,90-180*Ease((b-.8f)*5),0));
            Walk(tall,a*5);Walk(shorter,b*6);
            for(int i=0;i<heads.Length;i++)heads[i].rotation=Quaternion.Euler(0,(33+i%4*4)*Ease(t*3)*(1-a*.8f),0)*rests[i];
            an.rotation=Quaternion.Euler(0,-10-57*Mathf.Sin(t*Mathf.PI),0);
            film.Frame(new Vector3(-1.42f,1.67f,-7.92f),Vector3.Lerp(doorPos,podium,Ease(t))+Vector3.up*1.11f,58);
        });
        film.shot="Cuff";
        yield return film.Move(1.62f,t=>{
            film.Frame(new Vector3(-.38f,1.43f,-8.50f),podium+Vector3.up*1.16f,50-8*t);
            foreach(var side in new[]{"Left","Right"})
            {
                int sign=side=="Left"?1:-1;
                Arms(an,side,new Vector3(0,-1,.47f),new Vector3(.60f*sign,.12f,1));
                var officer=sign==1?tall:shorter;
                var sleeve=sign==1?"Left":"Right";
                Arms(officer,sleeve,new Vector3(0,-1,.81f),new Vector3(-sign*.42f,.21f,Ease(t)));
                var elbow=Bone(officer,sleeve+"LowerArm");
                var wrist=Bone(officer,sleeve+"Hand");
                var target=Bone(an,side+"Hand").position+Vector3.left*sign*.1f;
                Aim(elbow,wrist,Vector3.Lerp(Vector3.down,target-elbow.position,Ease(t)));
            }
        });
        var l=Bone(an,"LeftHand");var r=Bone(an,"RightHand");
        cuffs.transform.position=(l.position+r.position)*.5f;
        cuffs.transform.right=(r.position-l.position).normalized;
        cuffs.transform.GetChild(0).position=l.position;
        cuffs.transform.GetChild(1).position=r.position;
        cuffs.transform.GetChild(2).localScale=new Vector3(Vector3.Distance(l.position,r.position),.013f,.013f);
        cuffs.SetActive(true);Play(tone);film.shot="Wrists";
        var center=cuffs.transform.position;
        yield return film.Move(1.65f,t=>{
            film.Frame(center+new Vector3(-.09f,.42f,.65f-.10f*Ease(t)),center,34);
            Arms(tall,"Left",new Vector3(0,-1,.81f),new Vector3(-.14f,-Ease(t)*.48f,1));
            Arms(shorter,"Right",new Vector3(0,-1,.81f),new Vector3(.14f,-Ease(t)*.48f,1));
        });
        film.shot="Escort";Play(steps);
        yield return film.Move(4.6f,t=>{
            float p=Ease(t);
            var pos=Vector3.Lerp(podium,doorPos+Vector3.left*2.05f,p);
            an.SetPositionAndRotation(pos,Quaternion.Euler(0,-10-80*Ease(t*5),0));
            tall.SetPositionAndRotation(pos+Vector3.Lerp(beside-podium,new Vector3(-.88f,0,.23f),Ease(t*4)),Quaternion.Euler(0,90+180*Ease(t*4),0));
            shorter.SetPositionAndRotation(pos+Vector3.Lerp(near-podium,new Vector3(.79f,0,-.21f),Ease(t*4)),Quaternion.Euler(0,-90,0));
            Walk(an,p*6,true);Walk(tall,p*6);Walk(shorter,p*6);
            film.Frame(new Vector3(-2.01f,1.86f,-7.28f),pos+Vector3.up*1.09f,53);
        });
        tall.gameObject.SetActive(false);shorter.gameObject.SetActive(false);an.gameObject.SetActive(false);
    }
    void Pair()
    {
        film.Frame(new Vector3(-2.58f,1.41f,-4.33f),friends,47);
    }
    IEnumerator Rumour()
    {
        film.shot="Talk";Pair();
        var m=Bone(minh,"Head");var n=Bone(nam,"Head");var mr=m.rotation;var nr=n.rotation;
        yield return film.Say("NAM","Ê, nghe nói thầy A nhiều năm trước đã ép cho một đàn chị của mình đến tự vẫn đấy",t=>{
            m.rotation=Quaternion.Euler(0,-52*Ease(t*2),0)*mr;
            n.rotation=Quaternion.Euler(0,57*Ease(t*3),0)*nr;
        });
        yield return film.Say("MINH","Thật á?");
        film.shot="Memory";
        RenderSettings.ambientLight=new Color(.66f,.54f,.42f);
        film.sepia=1;
        memoryGrille.SetActive(false);
        var ha=Instantiate(Resources.Load<GameObject>("Finale/Ha"),new Vector3(-5.91f,.02f,1.36f),Quaternion.Euler(0,-9,0));
        Part(ha.transform,"Head").Rotate(Vector3.right,15);
        var pages=Enumerable.Range(0,6).Select(i=>Instantiate(Resources.Load<GameObject>("Finale/Sheet"))).ToArray();
        yield return film.Say("NAM","Ừ, nghe nói chị ấy mất ở tầng 5, ngay trước cửa phòng 505.",t=>{
            film.Frame(new Vector3(-5.46f,1.38f,4.16f-t*.48f),new Vector3(-6.03f,1.18f-.78f*Ease((t-.53f)*2.3f),1.17f),49,-1.4f);
            film.black=Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(.46f-t)*10),2);
            ha.SetActive(t<.46f);
            for(int i=0;i<pages.Length;i++)
            {
                float u=Mathf.Clamp01((t-.46f)*2.95f-i*.085f);
                pages[i].SetActive(t>=.46f);
                pages[i].transform.SetPositionAndRotation(new Vector3(-5.79f+.31f*Mathf.Sin(i+u*7),1.18f*(1-u*u)+.024f+i*.004f,1.24f+u*i*.32f),Quaternion.Euler(90+47*Mathf.Sin(u*9+i)*(1-u),i*63+u*130,0));
            }
        },5.3f);
        Destroy(ha);foreach(var p in pages)Destroy(p);
        memoryGrille.SetActive(true);
        film.sepia=0;film.black=0;RenderSettings.ambientLight=new Color(.75f,.78f,.82f);
        Pair();yield return film.Say("MINH","....");
        yield return film.Say("NAM","Mà hình như cũng chỉ là lời đồn, tao không biết được, tao cũng chỉ nghe kể thôi");
        film.shot="Wide";
        film.Frame(new Vector3(-4.34f,3.03f,-.48f),new Vector3(-.5f,.92f,-5.07f),73);
        yield return film.Say("MINH","Ừ, chắc là vậy đấy");
        yield return film.Say("NAM","Ồ, mày giấu gì à");
        yield return film.Say("MINH","Không, ai biết gì đâu");
        film.shot="Facade";
        string[] lines={"Phét","Haha, thôi lớp nghỉ sớm rồi đi nét không?","Đi, mày bao nha?","Có cái ***","Haha"};
        for(int i=0;i<lines.Length;i++)
            yield return film.Say(i%2==0?"NAM":"MINH",lines[i],p=>Exterior((i+p)/6f));
        yield return film.Move(2.7f,p=>{Exterior((5+p)/6);film.black=Ease(p);});
    }
    IEnumerator Critique()
    {
        film.shot="Review";
        minh.SetPositionAndRotation(new Vector3(-1.1f,.012f,-10.69f),Quaternion.Euler(0,90,0));
        an.rotation=Quaternion.Euler(0,-90,0);
        Walk(minh,0);
        foreach(string side in new[]{"Left","Right"})
            Arms(minh,side,new Vector3(0,-1,.7f),new Vector3(0,.34f,1));
        drawing.SetActive(true);
        drawing.transform.rotation=Quaternion.Euler(71,90,0);
        drawing.transform.position=(Bone(minh,"LeftHand").position+Bone(minh,"RightHand").position)*.5f+new Vector3(.09f,.032f,0);
        film.Frame(new Vector3(.16f,1.91f,-8.63f),new Vector3(-.43f,1.26f,-10.73f),49);
        yield return film.Say("MINH","Thưa thầy, em đã sửa lại theo góp ý lần trước rồi ạ.");
        yield return film.Say("THẦY A.","Bố cục thì rối, kích thước sai, nét vẽ cẩu thả. Đây mà cũng gọi là đồ án à?",t=>{
            Arms(an,"Right",new Vector3(0,-1,.6f),new Vector3(0,-.3f+.35f*Mathf.Sin(16*t),.77f));
        });
        film.Frame(new Vector3(-1.34f,1.68f,-9.95f),podium+Vector3.up*1.4f,49);
        yield return film.Say("THẦY A.","Tôi không chấm. Mời cậu ra khỏi lớp!",t=>Arms(an,"Right",new Vector3(0,.03f,1),new Vector3(0,.05f,1)));
        yield return film.Move(1,t=>film.black=Ease(t));
    }
}
