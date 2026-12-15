using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Elnemr
{
    // All fittings are generated once, in edit mode, for the two existing east walls.
    public static class StudyWindows
    {
        const string Folder="Assets/Elnemr_Env/Windows";
        const string Root="East windows";
        const float Radius=.416f, Spring=2.02f, Bottom=.985f;
        static T Save<T>(T obj,string name,string ext) where T:Object
        {
            var path=Folder+"/"+name+ext;
            obj.name=name;
            T old=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!old){AssetDatabase.CreateAsset(obj,path);return obj;}
            EditorUtility.CopySerialized(obj,old);
            Object.DestroyImmediate(obj);
            EditorUtility.SetDirty(old);
            AssetDatabase.SaveAssetIfDirty(old);
            return old;
        }

        static Texture2D Map(string name,int w,int h,Color32[] data,bool linear=false)
        {
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true,linear);
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.SetPixels32(data);
            tex.Apply(true,false);
            return Save(tex,name,".asset");
        }

        static float Noise(float x,float y)
        {
            float sum=0, weight=.53f;
            for(int k=0;k<5;k++){
                sum+=weight*PerlinNoise(x,y);
                x=x*2.13f+2.27f;
                y=y*2.05f+8.73f;
                weight*=.5f;
            }
            return sum;
        }
        static float Soft(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));

        // The horizontal coordinate is continuous across the panes. Several layers
        // of wooded hills, a distant village and the lit cloud bank are baked together.
        static Texture2D Horizon(bool night)
        {
            const int W=1280,H=528;
            var sky=new Color32[W*H];
            Color high=night?new Color(.062f,.122f,.253f):new Color(.286f,.592f,.804f);
            Color low=night?new Color(.47f,.662f,.785f):new Color(1f,.871f,.593f);
            Color mist=night?new Color(.678f,.813f,.925f):new Color(1,.991f,.905f);
            var random=new System.Random(1542);
            float R()=> (float)random.NextDouble();
            int PX(float x)=>RoundToInt(W*(x/7.5f+.5f));
            int PY(float y)=>RoundToInt(H*((y-1.60f)/3.10f+.5f));
            void Paint(int x,int y,Color c) { if (x>=0&&x<W&&y>=0&&y<H)sky[y*W+x]=c; }
            for(int x=0;x<W;x++)
            {
                float u=7.5f*(x/(float)W-.5f);
                for(int y=0;y<H;y++)
                {
                    float v=1.60f+3.1f*(y/(float)H-.5f);
                    float f=Soft(1.18f,2.68f,v);
                    float n=Noise(u*2.5f+7,v*9.8f-.92f*Sin(2*u)+.63f*u);
                    float d=Sqrt(Pow(u+1.73f,2)+Pow(v-1.79f,2));
                    float halo=Exp(-4.3f*d);
                    Color c=Color.Lerp(low,high,f);
                    c=Color.Lerp(c,night?new Color(.052f,.094f,.184f):new Color(.86f,.742f,.656f),
                            Soft(.45f,.73f,n)*.77f);
                    c=Color.Lerp(c,mist,Soft(.345f,.64f,n)*(.33f+halo)*(.26f+f*.71f));
                    if(night && v>1.7f && n<.49f && R()<.0028f) c=Color.Lerp(c,mist,R()*.72f);
                    c=Color.Lerp(c,night?new Color(.68f,.813f,1):new Color(1,.945f,.685f),halo);
                    float radius=night?.108f:.095f;
                    float face=Soft(radius+.004f,radius-.004f,d);
                    Color light=night?new Color(.955f,.993f,1f):new Color(1f,1f,.977f);
                    if(night&&face>0)light*=1-.19f*Soft(.42f,.74f,Noise(u*30,v*32));
                    c=Color.Lerp(c,light,face);
                    sky[y*W+x]=c;
                }
            }
            Color Distant(float r,float g,float b)=>night?new Color(r*.43f,g*.55f,b*.87f):new Color(r,g,b);
            void Hill(float elevation,float wave,float offset,Color tint,float trees)
            {
                for(int x=0;x<W;x++)
                {
                    float u=x*7.5f/W;
                    float y0=elevation+wave*(Noise(1.44f*u,offset)-.5f)+.058f*Sin(u*4+offset);
                    int crown=PY(y0+trees*R());
                    for(int y=0;y<crown;y++)
                        Paint(x,y,Color.Lerp(tint,low,.36f*Clamp01((crown-y)/55f)));
                }
            }
            Hill(1.41f,.53f,56.35f,Distant(.716f,.69f,.592f),.011f);
            Hill(1.30f,.37f,32.74f,Distant(.537f,.564f,.518f),.032f);
            Color tower=Distant(.344f,.424f,.43f);
            void Spire(float u,float top,int halfWidth,int roof)
            {
                int mid=PX(u),h=PY(top);
                for(int y=PY(1.06f);y<h;y++)
                {
                    int w=y<h-roof?halfWidth:RoundToInt((halfWidth+2)*(h-y)/(float)roof);
                    for(int x=mid-w;x<=mid+w;x++) Paint(x,y,tower);
                }
                if(roof>14){
                    for(int x=-3;x<4;x++) Paint(mid+x,h+4,tower);
                    for(int y=0;y<9;y++) Paint(mid,h+y,tower);
                    for(int x=-4;x<5;x+=4)
                        for(int y=0;y<5;y++)Paint(mid+x,h-roof-9+y,night?new Color(.93f,.70f,.30f):low);
                }
            }
            for(int i=0;i<54;i++)Spire(.9f+R()*1.8f,1.27f+R()*.15f,4+RoundToInt(R()*9),6);
            Spire(1.36f,1.629f,8,34);Spire(1.47f,1.456f,5,20);
            Hill(1.188f,.29f,9.443f,Distant(.267f,.377f,.339f),.053f);
            for(int i=0;i<560;i++)
            {
                int mid=random.Next(W);
                float u=mid*7.5f/W;
                int h=RoundToInt(19f+R()*58f);
                int baseY=PY(.91f+.124f*Sin(u*7.45f));
                Color tint=Distant(.104f,.204f,.23f)*(.71f+.65f*R());
                for(int dy=0;dy<h;dy++){
                    float b=1-dy/(float)h;
                    int w=RoundToInt(h*.216f*b*(.67f+.18f*Sin(.74f*dy)+.29f*R()));
                    for(int dx=-w;dx<=w;dx++)Paint(mid+dx,baseY+dy,tint);
                }
            }
            return Map(night?"Winter moon":"Midsummer",W,H,sky);
        }

        static Texture2D Glass(bool aged)
        {
            const int w=224,h=384;
            var pixels=new Color32[w*h];
            for(int i=0;i<w*h;i++)
            {
                float x=i%w/(float)w,y=i/w/(float)h;
                float r=Noise(x*21,y*9),g=Noise(x*12+21,y*21);
                float rim=Min(Min(x,1-x),Min(Abs(x-.5f),Min(y,Abs(y-.34f))));
                float dirt=Soft(.12f,.01f,rim+g*.064f)*(aged?.53f:.13f);
                float m=Noise(x*43,y*18);
                pixels[i]=new Color(r,g,1-(r*g*(aged?.42f:.11f)+dirt*m),aged?dirt*r:.04f*dirt);
            }
            return Map(aged?"Condensation":"Crown glass",w,h,pixels,true);
        }

        // All coordinates relative to the window, with depth into the room along local -Z.
        sealed class Shape
        {
            public List<Vector3> vertices=new();
            public List<Vector2> tex=new();
            public List<int> triangles=new();
            public List<Color32> tint=new();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float opacity=1,
                            float u=1,float v=1)
            {
                int j=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                tex.Add(Vector2.zero);tex.Add(new Vector2(0,v));tex.Add(new Vector2(u,v));tex.Add(new Vector2(u,0));
                for(int i=0;i<4;i++)tint.Add(new Color(1,1,1,opacity));
                triangles.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
            }
            public void Rail(Vector2 a,Vector2 b,float w,float depth,float relief)
            {
                var dir=(b-a).normalized;
                var side=new Vector2(dir.y,-dir.x)*(.5f*w);
                Vector3 p=new(a.x,a.y,-depth),q=new(b.x,b.y,-depth);
                var step=Vector3.forward*relief;
                Vector3 s=side;
                var one=p-s;var two=q-s;var three=q+s;var four=p+s;
                float length=(q-p).magnitude;
                Quad(one,two,three,four,1,w,length);
                Quad(one+step,two+step,two,one,1,relief,length);
                Quad(four,three,three+step,four+step,1,relief,length);
                Quad(two,two+step,three+step,three,1,w,relief);
                Quad(one,four,four+step,one+step,1,relief,w);
            }
            public void Arc(Vector2 c,float r,float width,float depth,float relief,
                    float from=0,float to=180,int steps=32)
            {
                Vector3 At(float angle,float radius)
                {
                    float a=angle*Deg2Rad;
                    return new Vector3(c.x+radius*Cos(a),c.y+radius*Sin(a),-depth);
                }
                var step=Vector3.forward*relief;
                for(int i=0;i<steps;i++)
                {
                    float start=Lerp(from,to,(float)i/steps),end=Lerp(from,to,(i+1f)/steps);
                    Vector3 a=At(start,r-width*.5f),b=At(start,r+width*.5f),
                            d=At(end,r-width*.5f),e=At(end,r+width*.5f);
                    Quad(a,d,e,b,1,width,.09f);
                    Quad(a+step,d+step,d,a,1,relief,.09f);
                    Quad(b,e,e+step,b+step,1,relief,.09f);
                }
            }
            public void Band(float r,float w,float depth,float relief)
            {
                Arc(new Vector2(0,Spring),r,w,depth,relief);
                foreach(int sign in new[]{-1,1})
                    Rail(new Vector2(sign*r,Bottom-.015f),new Vector2(sign*r,Spring),w,depth,relief);
            }
            public Mesh Bake(string id)
            {
                var m=new Mesh();
                m.SetVertices(vertices);m.SetUVs(0,tex);m.SetColors(tint);
                m.SetTriangles(triangles,0);m.RecalculateNormals();m.RecalculateBounds();
                return Save(m,id,".asset");
            }
        }

        static Mesh Pane()
        {
            var s=new Shape();
            void Point(float x,float y)
            {
                s.vertices.Add(new Vector3(x,y,-.032f));
                s.tex.Add(new Vector2(x/(2*Radius)+.5f,(y-Bottom)/(Spring+Radius-Bottom)));
            }
            float r=Radius+.006f;
            Point(-r,Bottom-.007f);Point(-r,Spring);
            for(int k=1;k<=32;k++){
                float a=k*PI/32;
                Point(-r*Cos(a),Spring+r*Sin(a));
            }
            Point(r,Bottom-.007f);
            for(int i=1;i<s.vertices.Count-1;i++)s.triangles.AddRange(new[]{0,i,i+1});
            return s.Bake("Arched glazing");
        }

        static void Joinery(Shape wood,Shape fillet,Shape lead)
        {
            wood.Band(.469f,.122f,.086f,.095f);
            wood.Band(.476f,.078f,.109f,.025f);
            wood.Band(.516f,.035f,.133f,.05f);
            wood.Band(.436f,.035f,.142f,.063f);
            wood.Band(.475f,.036f,.128f,.033f);
            fillet.Band(.404f,.013f,.089f,.058f);
            fillet.Band(.458f,.007f,.132f,.037f);
            fillet.Band(.517f,.009f,.139f,.027f);
            void Bar(Shape s,float y,float half,float h,float d,float thick)
                =>s.Rail(new Vector2(-half,y),new Vector2(half,y),h,d,thick);
            Bar(wood,.895f,.50f,.083f,.113f,.117f);
            Bar(fillet,.871f,.52f,.013f,.123f,.032f);
            Bar(wood,.94f,.576f,.065f,.218f,.231f);
            Bar(wood,.981f,.598f,.024f,.239f,.25f);
            Bar(fillet,.949f,.584f,.006f,.224f,.032f);
            Bar(wood,Spring,.424f,.054f,.105f,.074f);
            Bar(fillet,Spring,.421f,.009f,.108f,.011f);
            wood.Rail(new Vector2(0,Bottom),new Vector2(0,Spring-.026f),.046f,.093f,.062f);
            fillet.Rail(new Vector2(0,Bottom),new Vector2(0,Spring-.026f),.007f,.098f,.013f);
            Bar(lead,1.49f,.405f,.026f,.076f,.046f);
            Bar(fillet,1.49f,.408f,.005f,.079f,.007f);
            var crown=new Vector2(0,Spring);
            lead.Arc(crown,.172f,.019f,.068f,.032f);
            fillet.Arc(crown,.152f,.007f,.073f,.021f);
            lead.Arc(crown,.355f,.011f,.065f,.031f);
            for(int j=1;j<8;j++){
                Vector2 v=new(Cos(j*PI/8),Sin(j*PI/8));
                lead.Rail(crown+v*.17f,crown+v*.411f,.013f,.061f,.029f);
                fillet.Rail(crown+v*.322f,crown+v*.338f,.019f,.071f,.016f);
            }
            fillet.Arc(crown+Vector2.up*.086f,.042f,.009f,.071f,.029f,0,360,16);
            fillet.Rail(crown+Vector2.up*.044f,crown+Vector2.up*.128f,.008f,.077f,.02f);
            foreach(var sign in new[]{-1,1})
            {
                float x=sign*.472f;
                void Detail(Shape s,float y,float half,float h,float depth,float thick)
                    =>s.Rail(new Vector2(x-half,y),new Vector2(x+half,y),h,depth,thick);
                Detail(wood,Spring,.083f,.089f,.164f,.173f);
                Detail(wood,Spring+.053f,.096f,.021f,.178f,.194f);
                Detail(fillet,Spring-.036f,.087f,.012f,.173f,.098f);
                Detail(wood,1.04f,.079f,.104f,.157f,.165f);
                Detail(fillet,1.091f,.083f,.017f,.166f,.127f);
                Detail(wood,.813f,.051f,.126f,.116f,.132f);
                Detail(wood,.831f,.054f,.071f,.15f,.07f);
                Detail(fillet,.794f,.048f,.011f,.157f,.078f);
                foreach(float y in new[]{1.041f,Spring})fillet.Arc(new Vector2(x,y),.022f,.018f,.174f,.023f,0,360,10);
                lead.Rail(new Vector2(sign*.348f,Bottom),new Vector2(sign*.348f,Spring),.01f,.054f,.022f);
                if(sign==1)foreach(float y in new[]{1.234f,1.749f})Bar(lead,y,.412f,.007f,.052f,.016f);
                foreach(float y in new[]{1.234f,1.49f,1.749f})
                {
                    Vector2 gem=new(sign*.348f,y);
                    for(int k=0;k<4;k++)
                    {
                        float a=k*PI*.5f;
                        Vector2 A(float theta)=>gem+new Vector2(.037f*Cos(theta),.06f*Sin(theta));
                        fillet.Rail(A(a),A(a+PI*.5f),.006f,.074f,.015f);
                    }
                }
            }
            Bar(wood,2.496f,.048f,.109f,.16f,.176f);
            Bar(fillet,2.538f,.057f,.011f,.17f,.074f);
            fillet.Arc(new Vector2(0,2.486f),.024f,.013f,.172f,.036f,0,360,12);
        }

        static Texture2D Aperture()
        {
            int w=192,h=256;
            var pixels=new Color32[w*h];
            for(int i=0;i<pixels.Length;i++)
            {
                float u=i%w/(float)w,v=i/w/(float)h;
                float x=Abs(u*1.21f-.605f),y=.82f+v*1.8f;
                float s=y-Spring;
                float r=Sqrt(x*x+s*s);
                float shadow=Max((s<0?x:r)-Radius,Bottom-y);
                shadow=Max(shadow,.028f-Abs(s));
                if(s<0)
                {
                    shadow=Max(shadow,.029f-x);
                    shadow=Max(shadow,.021f-Abs(y-1.49f));
                    shadow=Max(shadow,.009f-Abs(x-.348f));
                    shadow=Max(shadow,.008f-Abs(y-1.234f));
                    shadow=Max(shadow,.008f-Abs(y-1.749f));
                }
                else
                {
                    shadow=Max(shadow,.014f-Abs(r-.17f));
                    if(r>.17f)shadow=Max(shadow,.014f-r*Abs(Sin(Atan2(s,x)*8))/8);
                }
                float edge=.024f+.019f*v;
                float a=Soft(edge,-edge,shadow);
                float haze=Soft(.107f,-.09f,shadow);
                float value=(.68f*a+.17f*haze)*(1.1f-.4f*v)*(.79f+.3f*Noise(u*5,v*4));
                pixels[i]=new Color(value,value,value,1);
            }
            return Map("Sun print",w,h,pixels,true);
        }
        static Texture2D Veil()
        {
            int n=128;
            var pixels=new Color32[n*n];
            for(int i=0;i<n*n;i++)
            {
                float u=i%n/(float)n,v=i/n/(float)n;
                float soft=Soft(.5f,.29f,Abs(u-.5f))*Soft(0,.076f,v)*Soft(1,.12f,v);
                float print=Soft(.016f,.065f,Abs(u-.5f));
                float a=soft*(.62f+.38f*print)*(.54f+Noise(u*17f,v*.18f));
                pixels[i]=new Color(a,a,a,1);
            }
            return Map("Lamp dust",n,n,pixels,true);
        }
        static void Spill(Shape rays,Shape floor)
        {
            // The sampled glass silhouette and the floating veils use the same light direction.
            Vector3 End(float x,float y)=>new(x+(y-.05f)*.175f,.055f,-.166f-(y-.05f)*1.12f);
            floor.Quad(End(-.605f,.82f),End(-.605f,2.62f),End(.605f,2.62f),End(.605f,.82f));
            for(int k=0;k<4;k++)
            {
                float y=1.203f+k*.31f,d=k==3?.362f:.514f;
                rays.Quad(new Vector3(-d,y,-.158f),End(-d*1.16f,y),End(d*1.16f,y),new Vector3(d,y,-.158f),.057f);
            }
            for(int j=-1;j<=1;j++)
            {
                float x=j*.273f;
                rays.Quad(new Vector3(x,1f,-.15f),End(x,1f),End(x,2.38f),new Vector3(x,2.38f,-.15f),.029f);
            }
        }

        static Material Lit(string name,Color color,float metal,float gloss,Texture map=null)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){enableInstancing=true};
            if(map)m.SetTexture("_BaseMap",map);
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Metallic",metal);
            m.SetFloat("_Smoothness",gloss);
            return Save(m,name,".mat");
        }
        static Material Pass(string name,bool night,Texture2D pattern,float brightness)
        {
            var m=new Material(Shader.Find("Elnemr/Transmitted light")){enableInstancing=true};
            m.SetColor("_Tint",night?new Color(.557f,.793f,1f):new Color(1f,.819f,.503f));
            m.SetFloat("_Strength",brightness);
            m.SetTexture("_MainTex",pattern);
            return Save(m,name,".mat");
        }
        static void Hang(Transform parent,Mesh mesh,Material mat)
        {
            var child=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            child.transform.SetParent(parent,false);
            child.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=child.GetComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
        public static void Apply(Transform past,Transform present)
        {
            if(!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Elnemr_Env","Windows");
            var timber=new Shape();var brass=new Shape();var metal=new Shape();
            var rays=new Shape();var floor=new Shape();
            Joinery(timber,brass,metal);
            Spill(rays,floor);
            Mesh wood=timber.Bake("Panelled oak"),fillet=brass.Bake("Brass fillets"), 
                lead=metal.Bake("Leaded outlines"),glass=Pane(),shaft=rays.Bake("Airborne light"),
                light=floor.Bake("Light on boards");
            var mask=Aperture();var veil=Veil();
            var grain=AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Elnemr_Env/Assets/fbx/Door/textures/Polished Dark Wood_BaseColor.jpg");
            foreach(Transform room in new[]{past,present})
            {
                var prior=room.Find(Root);
                if(prior) Object.DestroyImmediate(prior.gameObject);
                bool night=room==present;
                string era=night?"Present ":"Past ";
                var parent=new GameObject(Root).transform;
                parent.SetParent(room,false);parent.position=Vector3.zero;
                var oak=Lit(era+"oak",night?new Color(.593f,.594f,.524f):new Color(.931f,.781f,.625f),
                    .02f,night?.17f:.4f,grain);
                var gold=Lit(era+"gold",night?new Color(.474f,.478f,.319f):new Color(.885f,.641f,.328f),
                    night?.35f:.57f,night?.26f:.45f);
                var zinc=Lit(era+"lead",night?new Color(.148f,.23f,.226f):new Color(.203f,.166f,.127f),.31f,.24f);
                var sky=new Material(Shader.Find("Elnemr/Distant garden")){enableInstancing=true};
                sky.SetTexture("_MainTex",Horizon(night));
                sky.SetTexture("_Glass",Glass(night));
                sky.SetFloat("_Gain",night?1.22f:1.49f);
                sky=Save(sky,era+"landscape",".mat");
                var print=Pass(era+"projection",night,mask,night?.244f:.55f);
                var air=Pass(era+"air",night,veil,night?.38f:.69f);
                foreach(float z in new[]{-2.43f,.98f})
                {
                    var unit=new GameObject(z<0?"South casement":"North casement").transform;
                    unit.SetParent(parent,false);
                    unit.SetPositionAndRotation(new Vector3(4.90f,0,z),Quaternion.Euler(0,90,0));
                    Hang(unit,wood,oak);Hang(unit,fillet,gold);Hang(unit,lead,zinc);
                    Hang(unit,glass,sky);Hang(unit,light,print);Hang(unit,shaft,air);
                    var source=new GameObject(night?"Moonlight":"Sunlight").AddComponent<Light>();
                    source.transform.SetParent(unit,false);
                    source.transform.localPosition=new Vector3(.12f,1.71f,-.62f);
                    source.color=night?new Color(.492f,.72f,1f):new Color(1f,.83f,.595f);
                    source.type=LightType.Point;
                    source.shadows=LightShadows.None;
                    source.range=4.9f;
                    source.intensity=night?4.65f:7.2f;
                }
            }
        }
    }
}
