using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Elnemr
{
    // Only run from the scene builder. All new assets live beside this room's art.
    // A clockmaker's study lit by amber lamps, then by the sky through weathered plaster.
    // Walnut 764734, parchment E0BA83, brass C99654, slate 465968, plaster CAC0AA,
    // patina 618F7A, accent FFD18B. Original maps remain the source of local colour.
    public static class HourArt
    {
        const string Root = "Assets/Elnemr_Env/Atmosphere";
        const string Source = "Assets/Elnemr_Env/Assets/fbx/";
        enum Surface { Timber, Plaster, Sandstone, Iron, Brass, Fabric, Paper }
        static readonly Dictionary<string, Material> variants = new Dictionary<string, Material>();
        static readonly Dictionary<Surface, (Texture2D color, Texture2D normal)> wear =
            new Dictionary<Surface, (Texture2D color, Texture2D normal)>();
        static System.Random rng;
        static float R(float min, float max) => Mathf.Lerp(min,max,(float)rng.NextDouble());

        static T Save<T>(T data,string path) where T : Object
        {
            path = Root + "/" + path;
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old)
            {
                EditorUtility.CopySerialized(data,old);
                EditorUtility.SetDirty(old);
                Object.DestroyImmediate(data);
                return old;
            }
            AssetDatabase.CreateAsset(data,path);
            return data;
        }

        const int Side = 512;
        static int Pixel(int x, int y) => ((y & (Side-1))*Side) + (x & (Side-1));
        // Tileable value noise. Avoid sampling Perlin at a discontinuity on either border.
        static void Layer(float[] values, int columns, int rows, float strength, System.Random random)
        {
            var grid = new float[columns*rows];
            for (int i=0; i<grid.Length; i++) grid[i]=strength*((float)random.NextDouble()-.5f);
            for (int y=0; y<Side; y++)
            {
                float v=(float)y*rows/Side;
                int j=(int)v;
                v-=j; v=v*v*(3-2*v);
                int bottom=j*columns, top=((j+1)%rows)*columns;
                for (int x=0; x<Side; x++)
                {
                    float u=(float)x*columns/Side;
                    int a=(int)u,b=(a+1)%columns;
                    u-=a; u=u*u*(3-2*u);
                    values[Pixel(x,y)] += Mathf.LerpUnclamped(
                        Mathf.LerpUnclamped(grid[bottom+a],grid[bottom+b],u),
                        Mathf.LerpUnclamped(grid[top+a],grid[top+b],u),v);
                }
            }
        }

        static void Fissure(float[] lines, Vector2 p, Vector2 step, int count, float width, int forks,
                            float spread, System.Random random)
        {
            float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
            for (int i=0; i<count; i++)
            {
                var next = p+step+new Vector2(Range(-spread,spread),Range(-spread,spread));
                float w=width*Mathf.Lerp(1,.28f,i/(float)count);
                int steps=Mathf.CeilToInt((next-p).magnitude*1.5f);
                int radius = Mathf.CeilToInt(w);
                for (int k=0; k<=steps; k++)
                {
                    var pt=Vector2.Lerp(p,next,k/(float)Mathf.Max(1,steps));
                    for (int yy=-radius; yy<=radius; yy++)
                        for (int xx=-radius; xx<=radius; xx++)
                        {
                            int x=Mathf.RoundToInt(pt.x)+xx,y=Mathf.RoundToInt(pt.y)+yy;
                            float weight=w+.5f-Vector2.Distance(pt,new Vector2(x,y));
                            int j=Pixel(x,y);
                            lines[j]=Mathf.Max(lines[j],Mathf.Clamp01(weight));
                        }
                }
                if (forks>0 && random.Next(7)==0)
                    Fissure(lines,p,Vector2.Perpendicular(step)*Range(-1,1)+step*.5f,
                        count/3,width*.5f,forks-1,spread*.75f,random);
                p=next;
            }
        }

        static (Texture2D color,Texture2D normal) Weather(Surface type)
        {
            if (wear.TryGetValue(type,out var maps)) return maps;
            var random=new System.Random(1261+(int)type*97);
            int n=Side*Side;
            var deposits=new float[n];
            var cuts=new float[n];
            var pixels=new Color32[n];
            var height=new float[n];
            var normals=new Color32[n];
            for (int i=0; i<7; i++) Layer(deposits,4<<i,4<<i,.94f*Mathf.Pow(.76f,i),random);
            bool plaster=type==Surface.Plaster, timber=type==Surface.Timber;
            if (plaster) Layer(deposits,56,5,.36f,random);
            if (timber) Layer(deposits,10,192,.42f,random);
            if (plaster || type==Surface.Sandstone || timber || type==Surface.Fabric)
            {
                int tracks=timber ? 115 : plaster ? 6 : 18;
                for (int i=0;i<tracks;i++)
                    Fissure(cuts,new Vector2(random.Next(Side),random.Next(Side)),
                        new Vector2(timber ? 3 : random.Next(-4,5), timber ? .25f : 3),
                        random.Next(6,plaster ? 64 : 21),plaster ? 1.9f : .97f,plaster ? 2 : 0,
                        timber ? .34f : 4.1f,random);
            }
            for (int i=0; i<n; i++)
            {
                var grit=(float)random.NextDouble()-.5f;
                var d=deposits[i]+.132f*grit;
                float flake=Mathf.InverseLerp(.29f,.51f,d);
                var shade=new Color(.51f,.49f,.455f)*(1-.48f*d+.12f*grit);
                Color scar;
                switch (type)
                {
                    case Surface.Iron: scar=new Color(.54f,.186f,.097f); break;
                    case Surface.Brass: scar=new Color(.099f,.555f,.44f); break;
                    case Surface.Timber: scar=new Color(.57f,.592f,.64f); break;
                    case Surface.Sandstone: scar=new Color(.181f,.236f,.187f); break;
                    case Surface.Paper: scar=new Color(.37f,.235f,.086f); break;
                    case Surface.Fabric: scar=new Color(.734f,.714f,.655f); break;
                    default: scar=new Color(.19f,.137f,.102f); break;
                }
                Color c=Color.Lerp(shade,scar*(1+grit*.42f),flake);
                float crack=cuts[i];
                c*=1-crack*(timber ? .58f : .92f);
                c.a=1;
                pixels[i]=c;
                height[i]=grit*.068f-.24f*d-flake*.31f-crack*.61f;
            }
            for (int y=0; y<Side; y++)
            for (int x=0; x<Side; x++)
            {
                var v=new Vector3(height[Pixel(x-1,y)]-height[Pixel(x+1,y)],
                    height[Pixel(x,y-1)]-height[Pixel(x,y+1)],.8f).normalized;
                normals[Pixel(x,y)]=new Color(.5f+v.x*.5f,.5f+v.y*.5f,.5f+v.z*.5f,1);
            }
            Texture2D Map(string suffix,Color32[] source)
            {
                string label=type+suffix;
                var map=new Texture2D(Side,Side,TextureFormat.RGBA32,true,true)
                    { name=label, filterMode=FilterMode.Trilinear, anisoLevel=2 };
                map.SetPixels32(source); map.Apply(true,false);
                return Save(map,"Weather/"+label+".asset");
            }
            maps=(Map(" deposits",pixels),Map(" relief",normals));
            wear.Add(type,maps);
            return maps;
        }

        static bool Match(string s, params string[] words)
        {
            foreach (string word in words) if (s.Contains(word)) return true;
            return false;
        }

        static Surface Classify(string label,string name)
        {
            if (Match(name,"brass","bronze","copper","gold")) return Surface.Brass;
            if (Match(name,"iron","nickel","steel","metal")) return Surface.Iron;
            if (Match(name,"oak","walnut","wood")) return Surface.Timber;
            if (Match(name,"velvet","leather","paintings")) return Surface.Fabric;
            if (Match(label,"/stat0","guardian","statue","vase","urne","sandstone","ceramic","masks")) return Surface.Sandstone;
            if (Match(label,"wall0","/roof","plaster")) return Surface.Plaster;
            if (Match(label,"key","hinge","handle","latch","trim","frame")) return Surface.Brass;
            if (Match(label,"fuse","circuit","panel","maquina","lathe","wire")) return Surface.Iron;
            if (Match(label,"paper","journal","book","page","parchment","album","phong5")) return Surface.Paper;
            if (Match(label,"fabric","cloth","cushion","carpet","picture","painting","rug")) return Surface.Fabric;
            return Surface.Timber;
        }

        static Material Variant(Material original, MeshRenderer renderer, bool aged)
        {
            if (!original || !original.shader || original.IsKeywordEnabled("_EMISSION") ||
                (original.HasProperty("_Surface") && original.GetFloat("_Surface") > .5f)) return original;
            var n=original.name.ToLowerInvariant();
            if (Match(n,"glass","indicator","bulb","arrow","recess","glow","emiss","ink")) return original;
            var item=renderer.name.ToLowerInvariant();
            var mesh=renderer.GetComponent<MeshFilter>();
            string path=(mesh && mesh.sharedMesh ? AssetDatabase.GetAssetPath(mesh.sharedMesh) : "").ToLowerInvariant();
            string label=path+" "+item+" "+n;
            var type=Classify(label,n);
            bool room=Match(label,"wall0","/floor/","/roof/") || item=="floor" || item=="roof";
            string period=aged ? "Present" : "Past";
            var id=Hash128.Compute(AssetDatabase.GetAssetPath(original)+":"+original.name+":"+room).ToString().Substring(0,10);
            string key=period+"/"+type+" "+id;
            if (variants.TryGetValue(key,out var variant)) return variant;
            bool urp=original.shader.name=="Universal Render Pipeline/Lit";
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            var m=urp ? new Material(original) : new Material(lit);
            m.name=period+" "+type+" "+id;
            m.enableInstancing=true;
            Color color=original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor")
                : original.HasProperty("_Color") ? original.GetColor("_Color") : new Color(.79f,.68f,.56f);
            Texture albedo=original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap")
                : original.HasProperty("_MainTex") ? original.GetTexture("_MainTex") : null;
            if (!albedo && room)
            {
                string fallback=type==Surface.Timber ? "Floor/Floor/Base Color.jpeg" :
                    Match(label,"roof") ? "Roof/textures/Substance_graph_basecolor.jpg" :
                    aged ? "Room P/Elracma.jpeg" : "Wall01/textures/base color.jpeg";
                albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(Source+fallback);
            }
            if (albedo) m.SetTexture("_BaseMap",albedo);
            if (!urp && original.HasProperty("_BumpMap") && original.GetTexture("_BumpMap"))
            {
                m.SetTexture("_BumpMap",original.GetTexture("_BumpMap"));
                m.EnableKeyword("_NORMALMAP");
            }

            bool metal=type==Surface.Brass || type==Surface.Iron;
            if (aged)
            {
                var tint=type==Surface.Paper ? new Color(1f,.87f,.635f) :
                    type==Surface.Brass ? new Color(.76f,.93f,.86f) :
                    type==Surface.Iron ? new Color(.95f,.77f,.66f) : new Color(.9f,.91f,.92f);
                color*=tint;
                if (type==Surface.Paper || type==Surface.Fabric || type==Surface.Timber)
                {
                    // Bleached fibres and sun damage. Keep ink and interaction lights separate.
                    m.SetColor("_EmissionColor",new Color(.014f,.012f,.009f));
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
                }
                var layers=Weather(type);
                m.SetTexture("_DetailAlbedoMap",layers.color);
                m.SetTexture("_DetailNormalMap",layers.normal);
                m.SetFloat("_DetailNormalMapScale",type==Surface.Paper ? .18f : .69f);
                m.SetFloat("_DetailAlbedoMapScale",1);
                m.SetTextureScale("_DetailAlbedoMap",room ? new Vector2(2,2) : Vector2.one);
                m.DisableKeyword("_DETAIL_SCALED");
                m.EnableKeyword("_DETAIL_MULX2");
            }
            m.SetColor("_BaseColor",color);
            if (metal) m.SetFloat("_Metallic",aged ? .37f : .73f);
            float gloss=metal ? .47f : type==Surface.Timber ? .33f : type==Surface.Sandstone ? .24f : .14f;
            m.SetFloat("_Smoothness",aged ? gloss*.36f : gloss);
            variants[key]=Save(m,key+".mat");
            return variants[key];
        }

        static Transform Place(Transform root, string label, Vector3 p)
        {
            var t=new GameObject(label).transform;
            t.SetParent(root,false);
            t.position=p;
            return t;
        }

        static void Dress(Transform root,bool aged)
        {
            var floor=new Vector3(0,.05f,0);
            var old=root.Find("Room atmosphere");
            if (old) Object.DestroyImmediate(old.gameObject);
            var fixedProps = new List<Bounds>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponentInParent<Canvas>(true) ||
                    Match(r.name.ToLowerInvariant(),"indicator","bulb","arrow","label","caption","hint text","pointer","glow")) continue;
                var filter=r.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                if (r.name=="Floor" || AssetDatabase.GetAssetPath(filter.sharedMesh).EndsWith("/Floor.fbx"))
                    floor=r.bounds.center+Vector3.up*r.bounds.extents.y;
                var source=AssetDatabase.GetAssetPath(filter.sharedMesh).ToLowerInvariant();
                if (Match(source,"/chair/","/desk/","/working desk/","/office desk/","/shelf/","/chair table/","/chest/"))
                    fixedProps.Add(r.bounds);
                var mats=r.sharedMaterials;
                for (int i=0; i<mats.Length; i++) mats[i]=Variant(mats[i],r,aged);
                r.sharedMaterials=mats;
            }
            var atmosphere=Place(root,"Room atmosphere",floor);
            var contact=new Batch();
            foreach (var bounds in fixedProps)
            {
                if (bounds.min.y>floor.y+.12f) continue;
                var p=bounds.center-floor;
                p.y=.0019f;
                var u=Vector3.right*bounds.extents.x*1.32f;
                var v=Vector3.forward*bounds.extents.z*1.38f;
                contact.Quad(p-u-v,p-u+v,p+u+v,p+u-v);
            }
            contact.Build(atmosphere,(aged ? "Present" : "Past")+" contact shadows",
                Haze("Contact",new Color(.038f,.024f,.021f,.71f),false));
            LightRoom(atmosphere,aged);
            Passage(atmosphere,aged);
            if (aged) { Traces(atmosphere); Dust(atmosphere); }
        }

        sealed class Batch
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> triangles = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u=0, float v=0, float u2=1,float v2=1)
            {
                int i=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                uv.Add(new Vector2(u,v)); uv.Add(new Vector2(u,v2));
                uv.Add(new Vector2(u2,v2)); uv.Add(new Vector2(u2,v));
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
                triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
            }

            public void Strip(Vector3 a,Vector3 b,Vector3 normal,float width)
            {
                var side=Vector3.Cross(normal,b-a).normalized*width;
                Quad(a-side,b-side,b+side,a+side);
            }

            public void Turn(Vector3 pivot,params float[] profile)
            {
                const int steps=18;
                Vector3 Vertex(int i,int j)
                {
                    float t=i*(2*Mathf.PI/steps);
                    return pivot+new Vector3(Mathf.Cos(t)*profile[j+1],profile[j],Mathf.Sin(t)*profile[j+1]);
                }
                for (int j=0;j<profile.Length-2;j+=2)
                    for (int i=0;i<steps;i++)
                        Quad(Vertex(i,j),Vertex(i,j+2),Vertex(i+1,j+2),Vertex(i+1,j));
            }

            public void Build(Transform root,string name, Material material)
            {
                if (vertices.Count==0) return;
                var mesh=new Mesh {name=name};
                mesh.SetVertices(vertices); mesh.SetUVs(0,uv);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateBounds(); mesh.RecalculateNormals(); mesh.RecalculateTangents();
                var go=Place(root,name,root.position).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh=Save(mesh,"Details/"+name+".asset");
                var r=go.AddComponent<MeshRenderer>();
                r.sharedMaterial=material;
                r.shadowCastingMode=ShadowCastingMode.Off;
            }
        }

        static Material Finish(string name, Color color, float metallic=0, bool emit=false, Texture map=null)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=name,enableInstancing=true };
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Metallic",metallic);
            m.SetFloat("_Smoothness",.1f+.4f*metallic);
            m.SetFloat("_Cull",0);
            if (emit)
            {
                m.SetColor("_EmissionColor",color*1.8f); m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            }
            if (map) m.SetTexture("_BaseMap",map);
            return Save(m,"Details/"+name+".mat");
        }

        static void LightRoom(Transform root,bool aged)
        {
            string era=aged ? "Present" : "Past";
            var brass=new Batch(); var globes=new Batch();
            for (int i=0;i<2;i++)
            {
                var p=i==0 ? new Vector3(-1.76f,2.36f,1.52f) : new Vector3(2.08f,2.36f,-1.95f);
                brass.Turn(p,-.126f,.002f,-.115f,.055f,-.09f,.063f,-.065f,.046f,-.06f,.106f,-.035f,.123f);
                brass.Turn(p,.127f,.117f,.13f,.223f,.145f,.225f,.169f,.142f,.22f,.076f,
                    .23f,.022f,.394f,.018f,.43f,.122f,.452f,.13f);
                for (int j=0;j<8;j++)
                {
                    float a=j*(Mathf.PI*.25f);
                    var spoke=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var tang=Vector3.Cross(Vector3.up,spoke);
                    brass.Strip(p+spoke*.115f-Vector3.up*.046f,p+spoke*.157f+Vector3.up*.05f,tang,.005f);
                    brass.Strip(p+spoke*.157f+Vector3.up*.05f,p+spoke*.133f+Vector3.up*.136f,tang,.005f);
                }
                if (!aged || i==0)
                    globes.Turn(p,-.04f,.11f,.04f,.151f,.086f,.142f,.15f,.111f);
                var source=Place(root,aged ? "Cold spill" : "Lamp glow",root.position+p+Vector3.down*.21f).gameObject.AddComponent<Light>();
                source.type=LightType.Point;
                source.color=aged ? new Color(.62f,.82f,.92f) : new Color(1,.71f,.42f);
                source.intensity=aged ? (i==0 ? 3.7f : 2.1f) : 6.6f;
                source.range=6.3f;
                source.shadows=LightShadows.None;
            }
            brass.Build(root,era+" pendant bronze",Finish(era+" pendant metal",
                aged ? new Color(.173f,.251f,.219f) : new Color(.689f,.431f,.212f),aged ? .23f : .62f));
            globes.Build(root,era+" oil glass",Finish(era+" lamp glass",
                aged ? new Color(.293f,.338f,.341f) : new Color(1,.625f,.24f),0,!aged));

            var key=Place(root,era+" bounce",root.position+Vector3.up*2.5f).gameObject.AddComponent<Light>();
            key.type=LightType.Directional;
            key.color=aged ? new Color(.702f,.806f,.884f) : new Color(1,.917f,.807f);
            key.transform.rotation=Quaternion.Euler(48,-32,0);
            key.intensity=aged ? .57f : .9f;
            key.shadows=LightShadows.None; // Ceiling encloses the room. Use contact shading instead of projecting the entire roof.
            Carpet(root,aged);
        }

        // The doorway opens onto the same vaulted passage in each era. The game
        // builder owns the floor collider and the completion trigger at the sill.
        static void Passage(Transform root,bool aged)
        {
            var passage=Place(root,"Exit passage",root.position+new Vector3(3.28f,-.002f,-4.98f));
            var stone=new Batch(); var ribs=new Batch(); var glazing=new Batch();
            var era=aged ? "Present" : "Past";
            var front=new Vector3(-.8f,0,0);
            var up=Vector3.up*2.59f;
            var back=Vector3.back*3.09f;
            var right=Vector3.right*1.6f;
            stone.Quad(front,front+up,front+up+back,front+back);
            stone.Quad(front+right,front+right+back,front+right+back+up,front+right+up);
            stone.Quad(front+back,front+back+up,front+back+up+right,front+back+right);
            stone.Quad(front,front+back,front+back+right,front+right);
            stone.Quad(front+up,front+up+right,front+up+right+back,front+up+back);
            foreach (float side in new[]{-.793f,.793f})
            {
                var p=new Vector3(side,.11f,0);
                ribs.Strip(p,p+back,Vector3.right,.095f);
                p.y=.81f;
                ribs.Strip(p,p+back,Vector3.right,.031f);
            }
            for (int frame=0;frame<4;frame++)
            {
                var mid=new Vector3(0,1.74f,-.115f-frame*.94f);
                Vector3 Arc(int k,float radius) => mid+new Vector3(Mathf.Cos(k*Mathf.PI/16),Mathf.Sin(k*Mathf.PI/16),0)*radius;
                foreach (int k in new[]{0,16})
                {
                    var p=Arc(k,.759f);
                    ribs.Strip(p,p-Vector3.up*1.74f,Vector3.forward,.043f);
                }
                for (int k=0;k<16;k++) ribs.Quad(Arc(k,.715f),Arc(k,.816f),Arc(k+1,.816f),Arc(k+1,.715f));
            }
            var center=new Vector3(0,1.38f,-3.063f);
            var u=Vector3.right*.426f;
            var v=Vector3.up*.674f;
            glazing.Quad(center-u-v,center-u+v,center+u+v,center+u-v);
            center.z+=.014f;
            foreach (float x in new[]{-1f,-.87f,.87f,1f})
                ribs.Strip(center+u*x-v,center+u*x+v,Vector3.forward,.018f);
            foreach (float y in new[]{-1f,-.9f,.9f,1f})
                ribs.Strip(center+v*y-u,center+v*y+u,Vector3.forward,.019f);
            // Leaded hourglass motif at the end of the sightline.
            foreach (float sign in new[]{1f,-1f})
            {
                ribs.Strip(center-v*.7f-u*.57f*sign,center+v*.7f+u*.57f*sign,Vector3.forward,.014f);
                ribs.Strip(center+v*.7f*sign-u*.65f,center+v*.7f*sign+u*.65f,Vector3.forward,.024f);
            }
            stone.Build(passage,era+" passage shell",Finish(era+" limestone",new Color(.338f,.287f,.24f),0,false,
                aged ? Weather(Surface.Plaster).color : null));
            ribs.Build(passage,era+" passage trim",Finish(era+" lintel",new Color(.204f,.128f,.085f),.14f));
            glazing.Build(passage,era+" hourglass window",Finish(era+" stained glass",
                aged ? new Color(.295f,.682f,.775f) : new Color(.95f,.652f,.304f),0,true));
        }

        static void Carpet(Transform root,bool aged)
        {
            string era=aged ? "Present" : "Past";
            var pattern=new Texture2D(256,512,TextureFormat.RGBA32,true) {name=era+" loom",anisoLevel=4};
            var gold=new Color(.84f,.61f,.31f);
            var red=new Color(.44f,.092f,.087f);
            var slate=new Color(.127f,.187f,.173f);
            var pixels = new Color32[pattern.width*pattern.height];
            for (int y=0;y<512;y++)
            for (int x=0;x<256;x++)
            {
                float u=Mathf.Abs(x-127.5f),v=Mathf.Abs(y-255.5f);
                float edge=Mathf.Min(127.5f-u,255.5f-v);
                float scallop=Mathf.Abs(Mathf.Repeat(u+12,24)-12)+Mathf.Abs(Mathf.Repeat(v+12,24)-12);
                float mark=u+v*.68f;
                var c=scallop<4 ? gold : red;
                if (mark<107 || mark>198) c=scallop<5 ? gold : slate;
                if (mark<84) c=red;
                if (Mathf.Abs(mark-94)<4 || Mathf.Abs(mark-198)<4 || Mathf.Abs(mark-64)<3) c=gold;
                if (mark<51) c=scallop<4 ? gold : slate;
                if (Mathf.Abs(mark-32)<3 || mark<17) c=gold;
                if (edge<26) c=(scallop<8 || edge<3 || edge>23) ? gold : slate;
                if (edge<1) c=slate;
                c*=R(.84f,1.09f)*(y%2==0 ? .89f : 1);
                if (aged)
                {
                    float wearMask=Mathf.PerlinNoise(x*.042f,y*.033f)+R(-.11f,.12f);
                    c=Color.Lerp(c,new Color(.45f,.36f,.272f),Mathf.Clamp(.13f+wearMask,.44f,1));
                    c*=R(.61f,.96f);
                }
                c.a=1;
                pixels[x+y*256]=c;
            }
            pattern.SetPixels32(pixels); pattern.Apply();
            var runner=new Batch();
            var fringe=new Batch();
            int rows=aged ? 104 : 40;
            Vector3 Edge(float t,int side)
            {
                float torn=aged ? Mathf.Pow(Mathf.PerlinNoise(t*16,side+7.15f),3f)*R(.065f,.51f) : 0;
                return new Vector3((.825f-torn)*side,.005f,-3.16f+t*2.82f);
            }
            Vector3 a=Edge(0,-1), d=Edge(0,1);
            for (int i=0;i<rows;i++)
            {
                float v=(i+1f)/rows;
                Vector3 b=Edge(v,-1), c=Edge(v,1);
                runner.Quad(a,b,c,d,0,(float)i/rows,1,v);
                a=b; d=c;
            }
            for (int i=0;i<78;i++)
            for (int side=-1;side<=1;side+=2)
            {
                if (aged && R(0,1)<.52f) continue;
                var p=new Vector3((i-38.5f)*.0197f,.003f,-1.75f+side*1.408f);
                fringe.Strip(p,p+new Vector3(R(-.009f,.009f),0,side*R(.046f,.071f)),Vector3.up,.005f);
            }
            runner.Build(root,era+" woven runner",Finish(era+" wool",new Color(1,.99f,.94f),0,false,
                Save(pattern,"Details/"+pattern.name+".asset")));
            fringe.Build(root,era+" fringe",Finish(era+" linen",aged ? new Color(.356f,.282f,.191f) : new Color(.76f,.577f,.331f)));
        }

        static Material Haze(string label,Color tint,bool particles)
        {
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,true) {name=label+" falloff",wrapMode=TextureWrapMode.Clamp};
            for (int i=0; i<64; i++)
            for (int j=0; j<64; j++)
            {
                float r=Vector2.Distance(new Vector2(i,j),new Vector2(31.5f,31.5f))/31.5f;
                float alpha=1-Mathf.SmoothStep(0,1,r);
                texture.SetPixel(i,j,new Color(1,1,1,alpha));
            }
            texture.Apply();
            var shader=Shader.Find(particles ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Unlit");
            var m=new Material(shader) {name=label};
            m.SetTexture("_BaseMap",Save(texture,"Details/"+texture.name+".asset"));
            m.SetColor("_BaseColor",tint);
            m.SetFloat("_Surface",1);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite",0); m.SetFloat("_Cull",0);
            m.SetOverrideTag("RenderType","Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue=(int)RenderQueue.Transparent;
            return Save(m,"Details/"+label+".mat");
        }

        static void Traces(Transform root)
        {
            var web=new Batch();
            var fracture=new Batch();
            var flakes=new Batch();
            var grime=new Batch();
            void Stain(Vector3 p,Vector3 u,Vector3 v) => grime.Quad(p-u-v,p-u+v,p+u+v,p+u-v);
            void Split(Vector3 p,Vector3 u,Vector3 normal,float w,int count,int depth)
            {
                for (int i=0;i<count;i++)
                {
                    Vector3 q=p+Vector3.down*R(.031f,.135f)+u*R(-.071f,.071f);
                    fracture.Strip(p,q,normal,w);
                    if (depth>0 && rng.Next(4)==0)
                        Split(q,u,normal,w*.54f,4,depth-1);
                    p=q;w*=.92f;
                }
            }
            for (int i=0;i<4;i++)
            {
                Vector3 n=Quaternion.Euler(0,90*i,0)*Vector3.forward;
                Vector3 u=Vector3.Cross(n,Vector3.up);
                Vector3 wall=-n*4.892f;
                foreach (float x in new[] {-3.8f,-1.7f,1.3f,3.8f})
                {
                    // Leave the southern door clear.
                    if (i==0 && x>3) continue;
                    var p=wall+u*(x+R(-.51f,.51f));
                    if (rng.Next(3)!=0) Split(p+Vector3.up*2.805f,u,n,.011f,13,2);
                    Stain(p+Vector3.up*.38f,u*.91f,Vector3.up*.37f);
                    Stain(p+n*.48f+Vector3.up*.002f,u*1.03f,n*.465f);
                    for (int j=0;j<15;j++)
                    {
                        var pos=p+n*R(.081f,.7f)+u*R(-.317f,.317f)+Vector3.up*.0022f;
                        var v=Quaternion.Euler(0,R(0,180),0)*Vector3.right*R(.009f,.046f);
                        var z=Vector3.Cross(v,Vector3.up)*R(.55f,1.5f);
                        flakes.Quad(pos-v,pos+z,pos+v*.82f+Vector3.up*.006f,pos-z*.68f);
                    }
                }
                var corner=wall-u*4.897f+Vector3.up*2.799f;
                Vector3 along=(u+n).normalized*R(.71f,1.36f);
                Vector3 down=Vector3.down*R(.65f,.98f);
                Vector3 last=Vector3.zero;
                var axis=Vector3.Cross(down,along).normalized;
                for (int spoke=0;spoke<=9;spoke++)
                {
                    float t=spoke/9f;
                    var end=Vector3.Lerp(down,along,t)*(1-.26f*Mathf.Sin(t*Mathf.PI));
                    web.Strip(corner,corner+end,axis,.0025f);
                    if (spoke>0)
                    {
                        for (int j=2;j<=11;j++)
                        {
                            if (rng.Next(7)==0) continue;
                            var a=corner+last*j/11f;
                            var b=corner+end*j/11f;
                            var mid=(a+b)*.5f-Vector3.up*R(.004f,.023f);
                            web.Strip(a,mid,axis,.00175f);
                            web.Strip(mid,b,axis,.00175f);
                        }
                    }
                    last=end;
                }
            }
            web.Build(root,"Corner webs",Finish("Silk",new Color(.68f,.661f,.603f)));
            fracture.Build(root,"Settlement cracks",Finish("Plaster seams",new Color(.124f,.097f,.073f)));
            flakes.Build(root,"Fallen plaster",Finish("Flakes",new Color(.527f,.445f,.334f)));
            grime.Build(root,"Tide marks",Haze("Damp",new Color(.091f,.068f,.043f,.54f),false));
        }

        static void Dust(Transform root)
        {
            var obj=Place(root,"Dust in the lamplight",root.position+Vector3.up*1.59f).gameObject;
            var ps=obj.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.loop=true; main.prewarm=true; main.duration=9;
            main.startColor=new Color(.904f,.81f,.642f,.48f);
            main.startSpeed=0; main.startLifetime=new ParticleSystem.MinMaxCurve(6,11);
            main.startSize=new ParticleSystem.MinMaxCurve(.008f,.027f);
            main.maxParticles=66;
            var emission=ps.emission; emission.rateOverTime=6;
            var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(7,2,7);
            var velocity=ps.velocityOverLifetime; velocity.enabled=true;
            velocity.x=.014f; velocity.y=-.021f; velocity.z=.021f;
            var size=ps.sizeOverLifetime; size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
                new Keyframe(0,0),new Keyframe(.17f,1),new Keyframe(.77f,1),new Keyframe(1,0)));
            var renderer=obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=Haze("Dust",new Color(.957f,.975f,.995f),true);
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        public static void Apply(Transform past, Transform present)
        {
            if (!past || !present || past.gameObject.scene!=present.gameObject.scene)
                throw new ArgumentException("Two room roots from one scene required");
            if (!AssetDatabase.IsValidFolder(Root))
                AssetDatabase.CreateFolder("Assets/Elnemr_Env","Atmosphere");
            foreach (var name in new[]{"Past","Present","Details","Weather"})
                if (!AssetDatabase.IsValidFolder(Root+"/"+name)) AssetDatabase.CreateFolder(Root,name);
            rng=new System.Random(1500);
            variants.Clear(); wear.Clear();
            foreach (var obj in past.gameObject.scene.GetRootGameObjects())
                if (obj.name=="Directional Light" && obj.TryGetComponent<Light>(out var sun)) sun.enabled=false;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.488f,.537f,.597f);
            RenderSettings.ambientEquatorColor=new Color(.434f,.397f,.35f);
            RenderSettings.ambientGroundColor=new Color(.291f,.248f,.204f);
            RenderSettings.ambientIntensity=1;
            RenderSettings.reflectionIntensity=.48f;
            Dress(past,false);
            Dress(present,true);
            foreach (var guid in AssetDatabase.FindAssets("",new[]{Root}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if (!AssetDatabase.IsValidFolder(path))
                    AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
            }
        }
    }
}
