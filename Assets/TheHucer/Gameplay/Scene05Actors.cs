using System.Linq;
using UnityEngine;

public sealed partial class Scene05Story
{
    // The authored rigs have different bone rolls. Aim each segment in world space.
    sealed class Limb
    {
        readonly Transform upper,lower,end,tip;
        public Limb(Transform root,string side,bool arm)
        {
            var parts=root.GetComponentsInChildren<Transform>(true);
            Transform Bone(string id)=>parts.First(t=>t.name==side+id);
            upper=Bone(arm?"UpperArm":"UpperLeg"); lower=Bone(arm?"LowerArm":"LowerLeg");
            end=Bone(arm?"Hand":"Foot"); tip=Bone(arm?"Fingers":"Toes");
        }
        static void Aim(Transform a,Transform b,Vector3 dir) =>
            a.rotation=Quaternion.FromToRotation(b.position-a.position,dir)*a.rotation;
        public void Bend(Vector3 a,Vector3 b,Vector3 c)
        {
            Aim(upper,lower,a); Aim(lower,end,b); Aim(end,tip,c);
        }
        public void Reach(Vector3 wrist,Vector3 pole,Vector3 fingers)
        {
            float a=Vector3.Distance(upper.position,lower.position);
            float b=Vector3.Distance(lower.position,end.position);
            var d=wrist-upper.position;
            float x=(a*a-b*b+d.sqrMagnitude)/(2*d.magnitude);
            var elbow=d.normalized*x+Vector3.ProjectOnPlane(pole,d).normalized*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            Bend(elbow,d-elbow,fingers);
        }
    }
    Limb[] hands,arms,legs;
    Transform head;
    readonly Transform[] skirt=new Transform[2];
    readonly Quaternion[] rest=new Quaternion[2];
    GameObject lap;
    Mesh trousers;
    void OnDestroy() { DisposeDisplay(); if(trousers) Destroy(trousers); }
    int keyBeat,footBeat;
    bool kicked;
    void SetupActors()
    {
        Limb[] Pair(Transform root,bool arm) => new[]{new Limb(root,"Left",arm),new Limb(root,"Right",arm)};
        hands=Pair(minh,true); arms=Pair(mom,true); legs=Pair(mom,false);
        head=mom.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Head");
        foreach(var leg in Pair(minh,false)) leg.Bend(new Vector3(1,-.14f,0),Vector3.down,new Vector3(1,-.45f,0));
        for(int i=0;i<2;i++)
        {
            skirt[i]=mom.GetComponentsInChildren<Transform>(true).First(t=>t.name==(i==0?"Skirt.L":"Skirt.R"));
            rest[i]=skirt[i].localRotation;
        }
        Type(0);
        // Reuse just the trouser submesh from the seated pose for the pocket shot.
        var skin=minh.GetComponentInChildren<SkinnedMeshRenderer>();
        lap=new GameObject("Minh POV");
        lap.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);
        lap.transform.localScale=skin.transform.lossyScale;
        trousers=new Mesh();
        skin.BakeMesh(trousers);
        int sub=System.Array.FindIndex(skin.sharedMaterials,m=>m.name.Contains("Trousers"));
        var indices=trousers.GetTriangles(sub);
        trousers.subMeshCount=1;
        trousers.SetTriangles(indices,0);
        // Fit the baked FBX in metres even when the importer has applied its 100x scale.
        var vertices=trousers.vertices;
        var bounds=new Bounds(lap.transform.TransformPoint(vertices[indices[0]]),Vector3.zero);
        foreach(var i in indices) bounds.Encapsulate(lap.transform.TransformPoint(vertices[i]));
        float scale=.55f/bounds.size.x;
        lap.transform.localScale*=scale;
        lap.transform.position=new Vector3(2.025f,.377f,2.19f)-(bounds.center-skin.transform.position)*scale;
        lap.AddComponent<MeshFilter>().sharedMesh=trousers;
        lap.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterials[sub];
        lap.SetActive(false);
    }
    void Type(float t)
    {
        int beat=(int)(t*8);
        if(beat!=keyBeat && beat%8!=7) Play(typing,.30f+.075f*(beat%3));
        keyBeat=beat;
        for(int i=0;i<2;i++)
        {
            float k=i==0 ? 1 : -1;
            float tap=k*Mathf.Sin(t*25);
            hands[i].Reach(new Vector3(2.212f+.012f*Mathf.Sin(t*6+i),.858f+.011f*tap,2.151f+k*.103f+.021f*Mathf.Sin(t*5+i)),
                new Vector3(-1,-1,k*.5f),new Vector3(1,-.28f+.14f*tap,-k*.18f));
        }
    }

    void Rush(float t)
    {
        const float impact=1.03f, runStart=1.36f, duration=.86f;
        if(t==0) { kicked=false;footBeat=0; }
        if(t>=impact && !kicked) {kicked=true;Play(slam,.84f);}
        PhonePose(1-Mathf.SmoothStep(0,1,t/.35f));
        phone.gameObject.SetActive(t<.35f);
        float turn=Mathf.SmoothStep(0,1,(t-.12f)/.72f);
        float kick=Mathf.SmoothStep(0,1,(t-.82f)/.23f)*(1-Mathf.SmoothStep(0,1,(t-1.10f)/.29f));
        float swing=Mathf.Clamp01((t-impact)/.18f);
        door.localRotation=Quaternion.Euler(0,-(1-(1-swing)*(1-swing))*94,0);
        float run=Mathf.Clamp01((t-runStart)/duration);
        float stride=run*3.25f*Mathf.PI;
        float beat=Mathf.Sin(stride);
        if((int)(run*4)>footBeat) {footBeat++;Play(step,.55f);}
        var start=new Vector3(1.29f,0,-.54f);
        var target=seat+new Vector3(-.035f,0,-.18f);
        var pos=Vector3.Lerp(start,target,run);
        pos.x-=.142f*Mathf.Sin(run*Mathf.PI);
        pos.y+=.052f*Mathf.Abs(beat);
        var f=(target-start).normalized;
        var r=Vector3.Cross(Vector3.up,f);
        var up=Vector3.up;
        mom.SetPositionAndRotation(pos,Quaternion.LookRotation(f));
        for(int i=0;i<2;i++)
        {
            float k=i==0 ? -1 : 1;
            float q=beat*k, lift=i==0 ? kick : 0;
            skirt[i].localRotation=rest[i];
            skirt[i].rotation=Quaternion.AngleAxis(-30*q-55*lift,r)*skirt[i].rotation;
            legs[i].Bend(f*(.56f*q+.78f*lift)-up*(1-.37f*lift),
                -up*(1-.80f*lift)+f*(Mathf.Min(q,0)*1.2f+lift),f-up*.45f);
            if(i==1) arms[i].Bend((f+r)*.56f+up*.8f,up+f*.42f,up+f*.5f);
            else arms[i].Bend(f*(-q*.88f+.1f)-up-r*.28f, f+up*(.45f-q*.6f),f+up*.34f);
        }
        broom.rotation=Quaternion.LookRotation(f)*Quaternion.Euler(-8,0,Mathf.Lerp(60,38,Mathf.SmoothStep(0,1,run*3))+5*beat);
        var cam=view.transform;
        float shock=Mathf.Sin((t-impact)*72)*Mathf.Clamp01(1-(t-impact)*3)*(kicked?1:0);
        var look=Quaternion.LookRotation(Vector3.Lerp(new Vector3(1.27f,1.15f,0),head.position+up*.067f,Mathf.SmoothStep(0,1,run))-cam.position);
        cam.rotation=Quaternion.Slerp(facing*Quaternion.Euler(13,0,0),look,turn)*Quaternion.Euler(shock,0,shock*2.4f);
        view.fieldOfView=64-8*turn+18*run;
        if(Vector3.ProjectOnPlane(pos-seat,up).magnitude<=.21f) Enter(Phase.Ending);
    }
}
