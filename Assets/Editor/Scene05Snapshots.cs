using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Render posts in an isolated preview of the real puzzle scene. Never save the staged scene.
public static class Scene05Snapshots
{
    const string Folder="Assets/TheHucer/Resources/PhoneReading/";
    public static void Capture()
    {
        Directory.CreateDirectory(Folder);
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Scene06.unity");
        var q=Object.FindAnyObjectByType<Scene06Boundary>();
        var cam=q.night.player.view;
        cam.enabled=false;cam.nearClipPlane=.012f;cam.farClipPlane=235;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.71f,.8f,.86f);
        foreach(var l in Object.FindObjectsByType<Light>())l.enabled=false;
        q.held.SetActive(false);
        q.tray.gameObject.SetActive(true);
        q.night.spirit.gameObject.SetActive(false);
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.68f,.68f,.69f);
        RenderSettings.fog=false;
        var light=new GameObject("Phone flash").AddComponent<Light>();
        light.type=LightType.Point;light.range=2.1f;light.color=new Color(1,.96f,.91f);
        var sun=new GameObject("Noon").AddComponent<Light>();
        sun.type=LightType.Directional;sun.intensity=.85f;sun.color=new Color(1,.96f,.9f);
        sun.transform.rotation=Quaternion.Euler(48,67,0);
        void Snap(string id,Vector3 from,Vector3 at,float fov,float roll=0,int width=840,int height=516,float intensity=0)
        {
            cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from)*Quaternion.Euler(0,0,roll));
            cam.fieldOfView=fov;cam.aspect=(float)width/height;
            light.transform.position=from+cam.transform.right*.08f;
            light.intensity=intensity;
            var rt=RenderTexture.GetTemporary(width,height,24);
            var old=RenderTexture.active;
            cam.targetTexture=rt;
            if(id=="report")cam.Render(); // Warm up scene materials before the first capture.
            cam.Render();RenderTexture.active=rt;
            var snap=new Texture2D(width,height,TextureFormat.RGB24,false);
            snap.ReadPixels(new Rect(0,0,width,height),0,0);snap.Apply();
            File.WriteAllBytes(Folder+id+".jpg",snap.EncodeToJPG(92));
            Object.DestroyImmediate(snap);cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
        }
        var signs=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.enabled &&
            (r.name.EndsWith("RoomSignBlue") || r.name.EndsWith("SignLetterWhite"))).ToArray();
        foreach(var sign in signs)sign.enabled=false;
        Snap("report",new Vector3(-6.76f,1.48f,8.7f),new Vector3(-5.82f,1.37f,-5.6f),54);
        foreach(var sign in signs)sign.enabled=true;
        Snap("hall",new Vector3(-42,-13.2f,13),new Vector3(-7,-6,22.7f),39);
        Snap("classroom",new Vector3(-3.87f,1.48f,-1.06f),new Vector3(.4f,1,-8.8f),58,-2);
        Snap("machine",new Vector3(1.91f,-6.06f,30.48f),new Vector3(2.43f,-6.15f,32.60f),55,2);
        Snap("cover",new Vector3(-72,-13,11),new Vector3(-6,-1.3f,22.7f),26,0,840,332);
        sun.intensity=.38f;
        foreach(var item in q.finds)
        {
            string id=item.itemId;var p=item.transform.position;
            bool shelf=id.StartsWith("drawing_") && p.y-(Scene06Boundary.Floor(p)-5)*3.6f<.7f;
            int i=Array.IndexOf(Scene06Boundary.Main,id);
            if(shelf)
            {
                // Slide the paper clear of the metal bracket for the photo, on the same shelf.
                var staged=p+Vector3.forward*.212f;
                item.transform.position=staged;
                Snap(id,staged+new Vector3(.64f,.042f,(i%2==0?.19f:-.15f)),staged,25,i%2==0?-4:4,intensity:.17f);
                item.transform.position=p;
            }
            else if(id.StartsWith("key_"))
            {
                int j=int.Parse(id.Substring(4,1));
                Snap(id,p+new Vector3(-.29f,.28f,j==4?.12f:j==6?-.13f:.045f),p,36,j==2?4:-6,intensity:.10f);
            }
            else if(id=="coin"||id=="eraser")
                Snap(id,p+new Vector3(.19f,.44f,id=="coin"?.06f:-.09f),p,39,4,intensity:.11f);
            else if(id=="pencil")
                Snap(id,p+new Vector3(.036f,.067f,-.57f),p,32,-3,intensity:.16f);
            else
                Snap(id,p+new Vector3(i==3?.26f:.41f,i==6?.27f:.42f,i==3?-.31f:.135f),p,35,i==3?6:-4,intensity:.12f);
            Debug.Log("PHOTO "+id+" "+p);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(string file in Directory.GetFiles(Folder,"*.jpg"))
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));
            imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.wrapMode=TextureWrapMode.Clamp;imp.npotScale=TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
        }
        Debug.Log("PHOTOS_READY "+q.finds.Length);
    }
}
