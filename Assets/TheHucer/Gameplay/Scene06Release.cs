using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using static FinaleFilm;

public sealed partial class Scene06Boundary
{
    FinaleFilm film;
    internal string ReleaseShot=>film?.shot;
    Transform human,folder;
    Renderer veil;
    Material[] former,glowing;
    BoxCollider yard;
    Vector3 lastFeet;
    bool torch;
    internal bool Accepted;
    void ResetRelease()
    {
        if(veil && former!=null)veil.sharedMaterials=former;
        former=null;
        if(glowing!=null)foreach(var m in glowing)Destroy(m);
        glowing=null;
        if(human)Destroy(human.gameObject);
        if(folder)Destroy(folder.gameObject);
        if(film!=null)Player.view.fieldOfView=70;
        film=null;Accepted=false;
    }
    void SetDeparture(bool ready)
    {
        if(!yard)yard=GameObject.Find("Giới hạn sân").GetComponent<BoxCollider>();
        yard.enabled=!ready;
        var altar=GameObject.Find("c6_ritual");
        if(altar)altar.GetComponent<WorldInteractable>().available=!ready;
        if(!ready)return;
        night.spirit.tag="Untagged";
        night.spirit.gameObject.SetActive(false);
        night.PoseDoors(1,1);
        lastFeet=transform.position;
    }
    internal static bool LeavingH1(Vector3 before,Vector3 now)
    {
        if(now.y> -13.85f || now.y< -15.65f)return false;
        if(before.x>=-11.67f && now.x< -11.67f)
            for(int i=0;i<3;i++)if(Mathf.Abs(now.z-26.01f+3.3f*i)<1.51f)return true;
        return before.x<=7.49f && now.x>7.49f && Mathf.Abs(now.z-29.6f)<1.14f ||
               before.x>=-15.75f && now.x< -15.75f && now.z>=-36.65f && now.z<=-34.05f;
    }
    internal void CheckDeparture()
    {
        if(LeavingH1(lastFeet,transform.position))night.LeaveSchool();
        lastFeet=transform.position;
    }
    IEnumerator Release()
    {
        var h=night.spirit;
        film=new FinaleFilm(Player){shot="Arrival",black=1};
        torch=Player.flashlight && Player.flashlight.enabled;
        if(Player.flashlight)Player.flashlight.enabled=false;
        h.tag="Untagged";h.gameObject.SetActive(true);
        var start=new Vector3(-6.14f,.02f,1.23f);
        var end=new Vector3(1.30f,.02f,4.28f);
        var face=Quaternion.identity;
        var pivot=new Vector3(-3.96f,.02f,1.23f);
        var turn=new Vector3(-1.42f,.02f,1.23f);
        var wide=new Vector3(1.74f,1.07f,7.03f);
        Sound(2);
        yield return film.Move(5.2f,u=>{
            // Pass between the open leaves before curving towards the centre aisle.
            float t=Mathf.Clamp01((u-.24f)/.76f);
            var pos=u<.24f?Vector3.Lerp(start,pivot,u/.24f):
                Vector3.Lerp(Vector3.Lerp(pivot,turn,t),Vector3.Lerp(turn,end,t),t);
            var dir=Vector3.Lerp(turn-pivot,end-turn,t);
            h.SetPositionAndRotation(pos,Quaternion.Slerp(Quaternion.LookRotation(dir),face,Ease((u-.83f)/.17f)));
            night.EnterClass(5.2f*u);
            var eye=Vector3.Lerp(new Vector3(-1.1f,1.34f,2.35f),wide,Ease(u*1.45f));
            film.Frame(eye,h.position+Vector3.up*.94f,47);
            film.black=1-Ease(u*4);
        });
        veil=h.GetComponentInChildren<SkinnedMeshRenderer>();
        former=veil.sharedMaterials;
        glowing=VeilMaterials(former);
        veil.sharedMaterials=glowing;
        film.shot="Light";Sound(4);
        yield return film.Move(3.45f,u=>{
            h.SetPositionAndRotation(end+Vector3.up*(.87f*Ease(u*1.8f)),face*Quaternion.Euler(0,1440*Ease(u),0));
            foreach(var m in glowing)m.SetFloat("_White",Ease((u-.25f)*2));
            film.Frame(wide+Vector3.up*(.87f*Ease(u*1.8f))-Vector3.forward*.22f*u,h.position+Vector3.up*.9f,46);
            film.white=Ease((u-.79f)*5);
        });
        h.gameObject.SetActive(false);
        human=Instantiate(Resources.Load<GameObject>("Finale/Ha"),end,face).transform;
        var block=new MaterialPropertyBlock();
        var skin=human.GetComponentInChildren<SkinnedMeshRenderer>();
        var head=Part(human,"Head");
        var rest=head.localRotation;
        var close=end+new Vector3(.09f,1.50f,1.52f);
        var look=end+Vector3.up*1.30f;
        yield return film.Move(1.95f,u=>{
            human.position=end+Vector3.up*(.87f*(1-Ease(u*1.6f)));
            film.white=1-Ease(u*2.6f);
            block.SetFloat("_White",1-Ease(u*1.6f));skin.SetPropertyBlock(block);
            film.Frame(Vector3.Lerp(wide+Vector3.up*.87f-Vector3.forward*.22f,close,Ease(u)),human.position+Vector3.up*Mathf.Lerp(.9f,1.3f,Ease(u)),44);
        });
        film.shot="Ha";
        int n=0;
        foreach(string line in new[]{"Cảm ơn, vì đã cứu lấy tâm hồn của tôi","Nhưng việc tố cáo thằng cặn bã đấy tôi sẽ chưa thể làm được","Lần này dựa vào cậu hết đấy"})
        {
            int beat=n++;
            yield return film.Say("HÀ",line,u=>{
                float weight=Mathf.Sin(Mathf.PI*u);
                head.localRotation=rest*Quaternion.Euler((beat==1?12:5)*weight,beat==1?-8*weight:0,0);
                film.Frame(close+Vector3.back*.075f*(beat+u),look,44);
            });
        }
        film.shot="Hand";
        folder=Instantiate(Resources.Load<GameObject>("Finale/File")).transform;
        var upper=Part(human,"RightUpperArm");var lower=Part(human,"RightLowerArm");var hand=Part(human,"RightHand");
        var upRest=upper.localRotation;var loRest=lower.localRotation;
        Aim(upper,lower,human.forward*.83f-Vector3.up*.53f);
        Aim(lower,hand,human.forward+Vector3.up*.24f-human.right*.23f);
        var ua=upper.localRotation;var la=lower.localRotation;
        yield return film.Move(1.95f,u=>{
            float p=Ease(u*1.45f);
            upper.localRotation=Quaternion.Slerp(upRest,ua,p);lower.localRotation=Quaternion.Slerp(loRest,la,p);
            folder.SetPositionAndRotation(hand.position+human.forward*.125f+Vector3.up*.056f,Quaternion.Euler(13,180,1));
            film.Frame(close+Vector3.back*.18f+Vector3.up*.17f*Ease(u)+Vector3.forward*.19f*Ease(u),Vector3.Lerp(look,folder.position+Vector3.up*.14f,Ease(u)),46);
        });
        Sound(5);film.papers=true;film.shot="File";
        yield return film.Move(.5f,u=>{});
        while(!Accepted && (film.Blocked || !(Mouse.current?.leftButton.wasPressedThisFrame==true || Keyboard.current?.spaceKey.wasPressedThisFrame==true)))yield return null;
        film.papers=false;folder.gameObject.SetActive(false);film.shot="Farewell";
        yield return film.Move(3.1f,u=>{
            upper.localRotation=Quaternion.Slerp(ua,upRest,Ease(3*u));lower.localRotation=Quaternion.Slerp(la,loRest,Ease(3*u));
            head.localRotation=rest*Quaternion.Euler(8*Ease(u*2),0,0);
            block.SetFloat("_Opacity",1-Ease((u-.16f)*1.5f));skin.SetPropertyBlock(block);
            film.Frame(close+Vector3.forward*u,look,45);
            film.black=Ease((u-.83f)*6);
        });
        ResetRelease();
        Player.SetStoryView(Vector3.up*(Player.IsCrouched?1.05f:1.64f),0);
        if(Player.flashlight)Player.flashlight.enabled=torch;
        data.ritual=6;SetDeparture(true);PanelControl(false);
        Say("Đã nhận hồ sơ của Hà");
    }
}
