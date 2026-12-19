using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    // Haru 16: pure black cyber void below the golden metal wires, leading into the neon skyline, 16/4–6.
    void Faded(Transform world)
    {
        var board = new Cut();
        board.Box(new(0,-8.5f,20),new(130,1,56),"010205");
        Mount(board,"Faded • dark void",world,V.zero);
        var data = new Cut();
        void Bit(float x,float y,float z,float size,bool one)
        {
            V p=new(x,y,z);
            void Stroke(float a,float b,float w,float h,float angle=0) =>
                data.Box(p+size*(X*a+Y*b),new V(w,h,.04f)*size,"EBFAFF",0,angle);
            if(one){ Stroke(0,0,.16f,1);Stroke(-.13f,.33f,.33f,.14f,32);Stroke(0,-.46f,.56f,.13f); }
            else{ data.Ring(p,.52f*size,.13f*size,"F6FFFF",12);Stroke(0,0,.103f,.94f,-42); }
        }
        Bit(-6,2,8,2.4f,false); Bit(-9,5,15,1.5f,true); Bit(11,1,9,1.8f,true);
        Bit(16,-1,18,2.4f,false); Bit(-3,3,22,1.8f,true); Bit(-9,4,24,3,false);
        Bit(19,1,26,1.2f,true);Bit(-6,-1,34,1.3f,false); Bit(9,3,36,2.3f,false);
        for(int n=0;n<44;n++) Bit((n%2==0?1:-1)*(11+n*7%13),-4+n%7,2+n*17%37,.38f+.17f*(n%4),n%3!=0);
        stage.bits=Mount(data,"Faded • 0101",world,V.zero);
        var skyline = new List<Transform>();
        var sources=System.IO.File.ReadAllLines(Root+"Haru16/Towers.txt");
        var night=GlowLacquer("Night","162544",.04f);
        var trace=GlowLacquer("Trace","4AE4FF",.42f);
        foreach(var (kind,p,s) in motifs) if(kind=="city")
        {
            var source=sources[skyline.Count].Split('\t');
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Haru16/"+source[1]+".asset");
            var b=mesh.bounds;
            var roof=Node(source[1]+" • "+source[0],world,new(p.x,Mathf.Min(p.y+s.y,Mathf.Abs(p.x-4)<12?-2.25f:8),p.z));
            var model=Node(mesh.name,roof,V.zero);
            model.localScale=new(s.x/b.size.x,s.y/b.size.y,s.z/b.size.z);
            model.localPosition=-V.Scale(new V(b.center.x,b.max.y,b.center.z),model.localScale);
            model.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            model.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{night,trace};
            skyline.Add(roof);
        }
        stage.buildings=skyline.ToArray();
        stage.roofs=skyline.ConvertAll(o=>o.localPosition).ToArray();
    }
}
}
