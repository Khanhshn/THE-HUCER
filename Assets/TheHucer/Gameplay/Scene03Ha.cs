using System.Collections;
using System.Linq;
using UnityEngine;
using static HucerSettings;

public sealed partial class Scene02Story
{
    GameObject mist;
    Material smokeInstance;
    SkinnedMeshRenderer haSkin;
    Transform head, leftLeg, rightLeg, leftArm, rightArm, body;
    Quaternion headRest,leftRest,rightRest,armLRest,armRRest;
    int hairIndex,faceIndex;
    MaterialPropertyBlock expression;
    Light spiritLight;
    AudioSource audioFX;
    GUIStyle title2,button2;

    void SetupSpiritEffects()
    {
        body=spirit.GetChild(0);
        haSkin=spirit.GetComponentInChildren<SkinnedMeshRenderer>(true);
        Transform Bone(string id) => haSkin.bones.First(b=>b && b.name==id);
        head=Bone("Head");leftLeg=Bone("LeftUpperLeg");rightLeg=Bone("RightUpperLeg");
        leftArm=Bone("LeftUpperArm");rightArm=Bone("RightUpperArm");
        headRest=head.localRotation;leftRest=leftLeg.localRotation;rightRest=rightLeg.localRotation;
        armLRest=leftArm.localRotation;armRRest=rightArm.localRotation;
        hairIndex=haSkin.sharedMesh.GetBlendShapeIndex("HairSpread");
        faceIndex=System.Array.FindIndex(haSkin.sharedMaterials,m=>m.shader.name=="TheHucer/HaFace");
        expression=new MaterialPropertyBlock();
        mist=new GameObject("H · Sương đen");
        smokeInstance=new Material(mistMaterial);
        for(int i=0;i<8;i++)
        {
            var wisp=GameObject.CreatePrimitive(PrimitiveType.Quad);
            wisp.GetComponent<Collider>().enabled=false;
            wisp.transform.SetParent(mist.transform,false);
            wisp.transform.position=Staff+new Vector3(Mathf.Sin(i*4.5f)*.68f,.42f+(i%3)*.64f,(i-4)*.17f);
            wisp.transform.rotation=Quaternion.Euler(0,-25,i*61);
            wisp.transform.localScale=Vector3.one*(2.1f+.26f*(i%4));
            wisp.GetComponent<Renderer>().sharedMaterial=smokeInstance;
        }
        mist.SetActive(false);
        spiritLight=new GameObject("H · Ánh sáng lạnh").AddComponent<Light>();
        spiritLight.transform.SetParent(spirit,false); spiritLight.transform.localPosition=new Vector3(.22f,1.42f,.64f);
        spiritLight.range=2.9f;spiritLight.color=new Color(.62f,.77f,1);spiritLight.intensity=1.35f;
        audioFX=spirit.gameObject.AddComponent<AudioSource>();audioFX.playOnAwake=false;
        spirit.gameObject.AddComponent<HucerAudioChannel>();
    }
    void FacePlayer()
    {
        Vector3 delta=Vector3.ProjectOnPlane(player.transform.position-spirit.position,Vector3.up);
        if(delta.sqrMagnitude>.0001f) spirit.rotation=Quaternion.LookRotation(delta);
    }
    void AnimateHa(float movement,float time)
    {
        float step=Mathf.Sin(time*8)*movement;
        leftLeg.localRotation=leftRest*Quaternion.Euler(12*step,0,0);
        rightLeg.localRotation=rightRest*Quaternion.Euler(-12*step,0,0);
        leftArm.localRotation=armLRest*Quaternion.Euler(-13*step,0,0);
        rightArm.localRotation=armRRest*Quaternion.Euler(13*step,0,0);
        body.localPosition=Vector3.up*(.018f*Mathf.Abs(step));
        head.localRotation=headRest*Quaternion.Euler(4+Mathf.Sin(time*1.8f)*3,0,-9+step*3);
        if (CurrentPhase!=Phase.Apparition) { spiritLight.enabled=true;spiritLight.intensity=.52f; }
    }
    void SetFright(float amount)
    {
        haSkin.SetBlendShapeWeight(hairIndex,amount*100);
        expression.SetFloat("_Reveal",amount);
        haSkin.SetPropertyBlock(expression,faceIndex);
    }
    IEnumerator Caught()
    {
        CurrentPhase=Phase.Caught; Control(false); noticeUntil=0;
        var cam=player.view.transform;
        player.flashlight.enabled=false;
        var flat=Vector3.ProjectOnPlane(spirit.position-cam.position,Vector3.up);
        if(flat.sqrMagnitude<.001f) flat=player.transform.forward;
        flat.Normalize();
        var look=Quaternion.LookRotation(flat);
        var initial=cam.rotation;
        spirit.rotation=Quaternion.LookRotation(-flat);
        spiritLight.enabled=true;spiritLight.intensity=.22f;
        head.localRotation=headRest;body.localPosition=Vector3.zero;
        audioFX.PlayOneShot(scareSound);
        for(float t=0;t<1.65f;t+=Time.deltaTime)
        {
            while(player.IsPaused || HucerMainMenu.Visible) yield return null;
            float burst=Mathf.SmoothStep(0,1,(t-.09f)/.23f);
            cam.rotation=Quaternion.Slerp(initial,look,Mathf.SmoothStep(0,1,t/.17f))*
                Quaternion.Euler(0,0,Mathf.Sin(t*28)*2.1f*(1-t/1.65f));
            float distance=Mathf.Lerp(.65f,.225f,burst)+.016f*Mathf.Sin(t*17);
            spirit.position=cam.position+flat*distance-Vector3.up*1.444f;
            SetFright(burst);
            fade=Mathf.SmoothStep(0,1,(t-1.2f)/.45f);
            yield return null;
        }
        fade=1;CurrentPhase=Phase.Ending2;
        if (!checkpoint || !HucerEndingArchive.Unlock(1,EndingTitle,"THE ANGRY SPIRIT",out archiveError))
            Debug.LogWarning(archiveError);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    void DrawEnding2()
    {
        if(title2==null)
        {
            title2=new GUIStyle(textStyle){font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold"),fontSize=62};
            button2=new GUIStyle(textStyle){fontSize=25};
        }
        var old=GUI.matrix;
        float s=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*s)/2,(Screen.height-1080*s)/2),Quaternion.identity,Vector3.one*s);
        GUI.Label(new Rect(200,310,1520,170),Text("ENDING 2\n"+EndingTitle,"ENDING 2\nTHE ANGRY SPIRIT"),title2);
        if(!string.IsNullOrEmpty(archiveError)) GUI.Label(new Rect(230,525,1460,70),archiveError,button2);
        if(GUI.Button(new Rect(650,620,620,65),Text("Quay lại lựa chọn","Return to the decision"),button2)) HucerMainMenu.Instance.ReplayEnding(1);
        if(GUI.Button(new Rect(650,715,620,65),Text("Về menu chính","Main menu"),button2)) HucerMainMenu.Instance.ShowRoot();
        GUI.matrix=old;
    }
    void OnDestroy() { ResetVeil505(); if(smokeInstance) Destroy(smokeInstance); }
}
