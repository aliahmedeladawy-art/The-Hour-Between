using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEngine.Rendering;
namespace Nour.Bedroom
{
    [CustomEditor(typeof(WindowAtmosphere))]
    public class WindowAtmosphereEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (GUILayout.Button("Rebuild dust and rays")) Build((WindowAtmosphere)target);
        }

        public static void Build(WindowAtmosphere w)
        {
            var pos=new List<Vector3>();
            var uv=new List<Vector2>();
            var extra=new List<Vector4>();
            var triangles=new List<int>();
            var random=new System.Random(w.seed);
            float R() => (float)random.NextDouble();
            var anchor=w.window ? w.window : w.transform;
            var dir=w.direction.normalized;
            var across=Vector3.Cross(Vector3.up,dir).normalized;
            var top=anchor.position+Vector3.up*w.height*.29f;
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector4 info)
            {
                int i=pos.Count;
                foreach(var p in new[]{a,b,c,d}){
                    pos.Add(w.transform.InverseTransformPoint(p));
                    extra.Add(info);
                }
                uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                triangles.AddRange(new[]{i,i+1,i+2,i+2,i+3,i});
            }
            for(int i=0;i<w.rays;i++){
                float f=(i+.5f)/w.rays;
                var start=top+across*((f-.5f)*w.width*.7f)-Vector3.up*(R()*.35f);
                var side=Quaternion.AngleAxis(f*120-60,dir)*Vector3.up*(.32f+R()*.14f);
                var end=start+dir*Mathf.Min(w.depth,(start.y-w.floorY-.56f)/Mathf.Max(.01f,-dir.y));
                Quad(start-side*.72f,end-side*1.2f,end+side*1.2f,start+side*.72f,new Vector4(0,0,.58f+R()*.42f,0));
            }
            for(int i=0;i<w.count;i++){
                float z=R();
                var p=top+dir*(.12f+z*z*(w.depth-.12f))+across*((R()-.5f)*w.width)
                    +Vector3.up*((R()-.76f)*.71f*w.height);
                p.y=Mathf.Max(p.y,w.floorY+.15f+R()*.14f);
                Quad(p,p,p,p,new Vector4(Mathf.Lerp(w.minSize,w.maxSize,R()),R()*6.283f,.54f+R()*.56f,.65f+.7f*R()));
            }
            var mf=w.GetComponent<MeshFilter>();
            var mesh=mf.sharedMesh;
            if (!mesh || !AssetDatabase.GetAssetPath(mesh).StartsWith("Assets/Environment/WindowAtmosphere/Meshes/")){
                mesh=new Mesh { name=w.name };
                AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath("Assets/Environment/WindowAtmosphere/Meshes/"+w.name+".asset"));
                mf.sharedMesh=mesh;
            }
            mesh.Clear();
            mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetUVs(1,extra);mesh.SetTriangles(triangles,0);
            var bounds=mesh.bounds;bounds.Expand(.75f);mesh.bounds=bounds;
            var renderer=w.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            EditorUtility.SetDirty(mesh);EditorUtility.SetDirty(mf);EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssetIfDirty(mesh);
        }
    }
}