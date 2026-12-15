using UnityEngine;
using System.Collections.Generic;

// Собираем траву, разметку и другие мелкие детали карты в одну сетку.
public sealed class Landscape : MonoBehaviour
{
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    Mesh mesh;
    Material material;
    Transform core;
    System.Random rng;
    float R(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
    static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out var c); return c; }

    public static void Create()
    {
        var map=GameObject.Find("Map");
        if(map) map.AddComponent<Landscape>().Draw(LevelCatalog.Current);
    }

    void Triangle(Vector3 a,Vector3 b,Vector3 c,Color tint)
    {
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        for(int i=0;i<3;i++) colors.Add(tint);
    }

    void Tile(Vector3 p,float w,float h,float angle,Color tint)
    {
        var q=Quaternion.Euler(0,angle,0);
        Vector3 u=q*Vector3.right*w*.5f,v=q*Vector3.forward*h*.5f;
        Triangle(p-u-v,p-u+v,p+u+v,tint);
        Triangle(p-u-v,p+u+v,p+u-v,tint);
    }

    void Spire(Vector3 p,float radius,float height,Color tint)
    {
        for(int i=0;i<7;i++)
        {
            Vector3 a=Quaternion.Euler(0,360f*i/7,0)*Vector3.forward;
            Vector3 b=Quaternion.Euler(0,360f*(i+1)/7,0)*Vector3.forward;
            Color face=tint*(.85f+.2f*a.x-.09f*a.z);
            face.a=1;
            Triangle(p+a*radius,p+Vector3.up*height,p+b*radius,face);
        }
    }

    public static readonly Vector2[] Pines={
        new Vector2(-9,4),new Vector2(-6.9f,4.7f),new Vector2(-4.8f,4.65f),
        new Vector2(-2.7f,4.8f),new Vector2(2,4.75f),new Vector2(4.4f,4.65f),
        new Vector2(6.6f,4.3f),new Vector2(8.9f,4.8f),new Vector2(-2.3f,-5.15f),
        new Vector2(-.15f,-5.15f),new Vector2(8,-5.15f)
    };

    void Draw(int id)
    {
        bool pine=id==0, ice=id==2;
        var crystals=new[]{new Vector2(-8.6f,4.4f),new Vector2(-5,4.9f),new Vector2(-1.9f,4.8f),
                new Vector2(3,4.9f),new Vector2(8.5f,4.4f),new Vector2(-7.3f,-5.1f),new Vector2(0,-5.2f),
                new Vector2(4,-4.8f),new Vector2(8.6f,-5.1f)};
        if(ice) {
            foreach(var at in crystals) {
                var p=new Vector3(at.x,0,at.y);
                Spire(p,.69f,1.96f,Hex("88D9FA"));
                Spire(p+new Vector3(.57f,0,-.17f),.41f,1.13f,Hex("BDEFFF"));
                Spire(p+new Vector3(-.48f,0,-.34f),.35f,.86f,Hex("5EA5EF"));
            }
        }
        rng=new System.Random(81+id);
        core=transform.Find("Decor/Core");
        RenderSettings.ambientLight=new Color(.36f,.4f,.48f);
        var sun=FindObjectOfType<Light>();
        if(sun) sun.intensity=.84f;
        transform.Find("Ground").GetComponent<Renderer>().material.color=Hex(ice?"5275A0":pine?"327C63":"AC5540");
        var route=LevelCatalog.Routes[id];
        var sites=LevelCatalog.Sites[id];
        foreach(Transform segment in transform.Find("Road"))
            segment.GetComponent<Renderer>().material.color=Hex(ice?"B1E4F6":pine?"CFAD79":"EFB56F");
        int index=0;
        foreach(Transform tree in transform.Find("Decor"))
        {
            if(tree.name!="Tree") continue;
            if(index<Pines.Length) {
                var at=Pines[index++];
                tree.localPosition=new Vector3(at.x,0,at.y);
                tree.localScale=Vector3.one*(.77f+.08f*Mathf.Sin(at.x*4));
            }
            tree.Find("Crown").gameObject.SetActive(false);
            tree.Find("Top").gameObject.SetActive(false);
            float k=tree.localScale.x;
            for(int j=0;j<3;j++)
                Spire(tree.position+Vector3.up*k*(.48f+j*.52f),k*(.89f-j*.16f),1.32f*k,
                    Hex(j==0?"124E47":j==1?"19715D":"35A27A"));
        }
        for(int i=0;i<410;i++)
        {
            var p=new Vector3(R(-9.7f,9.7f),.012f,R(-5.65f,5.65f));
            bool free=true;
            if(ice || pine)
                foreach(var c in ice ? crystals : Pines)
                    if(Mathf.Abs(p.x-c.x)<1.07f && p.z>c.y-.75f && p.z<c.y+1.65f) free=false;
            foreach(var s in sites)
                if(Vector2.Distance(s,new Vector2(p.x,p.z))<1.12f) free=false;
            for(int j=1;j<route.Length;j++)
            {
                var a=route[j-1]; var d=route[j]-a;
                a.y=p.y;
                if((p-a-d*Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude)).magnitude<1.04f) free=false;
            }
            if(!free) continue;
            if(i%4==0)
            {
                for(int j=-1;j<=1;j++)
                    Spire(p+Vector3.right*j*.1f,R(.035f,.09f),R(.09f,.32f),
                        Hex(ice?"8CCBEA":pine?(i%12==0?"B5CC67":"298362"):(i%12==0?"FFBA5A":"793C36")));
            }
            else Tile(p,R(.07f,.36f),R(.06f,.15f),R(-18,18),Hex(ice?"739FD1":pine?"43946B":"CC7049"));
        }
        for(int i=1;i<route.Length;i++)
        {
            Vector3 d=route[i]-route[i-1];
            float angle=Quaternion.LookRotation(d).eulerAngles.y;
            Vector3 side=Vector3.Cross(Vector3.up,d.normalized);
            for(float t=.82f;t<d.magnitude-.75f;t+=.53f)
            {
                var p=route[i-1]+d.normalized*t;
                p.y=.055f;
                foreach(int sign in new[]{-1,1})
                    Tile(p+side*sign*.69f,.09f,.45f,angle,Hex(ice?"5996BF":pine?"AE885B":"CC844D"));
            }
            var mid=(route[i]+route[i-1])*.5f;
            mid.y=.061f;
            foreach(int sign in new[]{-1,1})
                Tile(mid+side*.121f*sign,.10f,.4f,angle-sign*44,Hex(ice?"3874A1":"FFF0BC"));
        }
        mesh=new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        int[] indices=new int[vertices.Count];
        for(int i=0;i<indices.Length;i++) indices[i]=i;
        mesh.triangles=indices;
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        material=new Material(Shader.Find("Sprites/Default"));
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    void Update()
    {
        if(!core) return;
        core.Rotate(Vector3.up,50*Time.deltaTime,Space.World);
        var p=core.position;
        p.y=1+.14f*Mathf.Sin(Time.time*2.7f);
        core.position=p;
    }

    void OnDestroy() { Destroy(mesh); Destroy(material); }
}
