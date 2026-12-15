using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Elnemr
{
    /// <summary>Separate loose items without editing the imported FBX or enabling GPU mesh readback.</summary>
    public static class DeskDetails
    {
        const string Folder = "Assets/Elnemr_Env/Rig";
        static readonly string[] Labels = {
            "Portrait frame", "Large portrait frame", "Globe", "Bookcase",
            "Landscape frame", "Portrait miniature", "Writing set", "Shelf ornament",
            "Trinket", "Glass bottle", "Book"
        };

        // Each book has a separate shell in the same material slot. Rejoin the split
        // UV seams for connectivity only. Preserve the original vertices when copying.
        static IEnumerable<int[]> Books(Vector3[] positions, int[] triangles)
        {
            var roots = Enumerable.Range(0, positions.Length).ToArray();
            var locations = new Dictionary<Vector3Int, int>();
            int Root(int index)
            {
                while (roots[index] != index)
                {
                    roots[index] = roots[roots[index]];
                    index = roots[index];
                }
                return index;
            }
            foreach (int index in triangles.Distinct())
            {
                var point = Vector3Int.RoundToInt(positions[index] * 4000);
                if (locations.TryGetValue(point, out int match)) roots[index] = match;
                else locations.Add(point, index);
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int root = Root(triangles[i]);
                roots[Root(triangles[i+1])] = root;
                roots[Root(triangles[i+2])] = root;
            }
            return triangles.GroupBy(Root).OrderBy(g => g.Min()).Select(g => g.ToArray());
        }

        // Fit an oriented bounding box to leaning books in the plane of the shelves.
        static Quaternion BookTilt(Vector3[] points)
        {
            float best = float.PositiveInfinity;
            int angle = 0;
            for (int degrees = -45; degrees <= 45; degrees++)
            {
                var q = Quaternion.AngleAxis(-degrees, Vector3.forward);
                Bounds b = new Bounds(q * points[0], Vector3.zero);
                foreach (var v in points) b.Encapsulate(q * v);
                float area = b.size.x * b.size.y;
                if (area < best)
                {
                    best = area;
                    angle = degrees;
                }
            }
            return Quaternion.AngleAxis(angle, Vector3.forward);
        }

        static void Shelves(GameObject casing)
        {
            void Solid(float x0, float y0, float z0, float x1, float y1, float z1)
            {
                Vector3 start = new Vector3(x0,y0,z0), end = new Vector3(x1,y1,z1);
                var col = casing.AddComponent<BoxCollider>();
                col.center = (start + end) * .5f;
                col.size = end - start;
            }
            // Source model coordinates in metres. Keep the middle cubby and its two
            // book stacks reachable. Inset the shelf tops slightly under the bindings.
            Solid(1.313f,.12f,4.809f,3.215f,2.613f,4.855f);
            Solid(1.268f,2.613f,4.041f,3.260f,2.824f,4.870f);
            Solid(1.275f,.000f,4.017f,3.253f,.119f,4.862f);
            Solid(1.305f,.119f,4.059f,1.947f,.791f,4.809f);
            Solid(2.581f,.119f,4.059f,3.223f,.791f,4.809f);
            Solid(1.305f,.851f,4.059f,1.346f,2.613f,4.809f);
            Solid(3.181f,.851f,4.059f,3.223f,2.613f,4.809f);
            Solid(1.346f,.851f,4.093f,1.454f,2.613f,4.204f);
            Solid(3.047f,.851f,4.093f,3.181f,2.613f,4.204f);
            Solid(1.947f,.307f,4.069f,2.581f,.336f,4.809f);
            Solid(1.947f,.605f,4.069f,2.581f,.635f,4.809f);
            Solid(1.264f,.791f,4.041f,3.264f,.840f,4.870f);
            Solid(1.313f,1.249f,4.183f,3.215f,1.276f,4.809f);
            Solid(1.313f,1.718f,4.183f,3.215f,1.744f,4.809f);
            Solid(1.313f,2.196f,4.183f,3.215f,2.219f,4.809f);
        }

        public static Vector3 Prepare(Transform room, Action<Transform, string> grab)
        {
            // The writing desk's papers, scroll and spines are sculpted into the same
            // connected surface as the desk. Preserve this original model intact.
            Transform desk = room.Find("Fbx (12)");
            Vector3 paper = (desk ? desk : room).TransformPoint(-4.175f, .822f, .663f);
            Transform shelf = room.Find("Fbx (20)");
            if (!shelf || !shelf.TryGetComponent<MeshFilter>(out var filter)) return paper;
            var renderer = filter.GetComponent<MeshRenderer>();
            var materials = renderer.sharedMaterials;
            var source = filter.sharedMesh;
            if (source.vertexCount != 8126 || source.subMeshCount != Labels.Length ||
                materials.Length != Labels.Length) return paper;

            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Elnemr_Env", "Rig");
            using var data = MeshUtility.AcquireReadOnlyMeshData(source);
            var mesh = data[0];
            using var positions = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
            using var normals = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
            using var tangents = new NativeArray<Vector4>(mesh.vertexCount, Allocator.Temp);
            using var uvs = new NativeArray<Vector2>(mesh.vertexCount, Allocator.Temp);
            mesh.GetVertices(positions);
            mesh.GetNormals(normals);
            mesh.GetTangents(tangents);
            mesh.GetUVs(0, uvs);
            Vector3[] vertices = positions.ToArray();
            string path = Folder + "/LibraryParts_" + AssetDatabase.GetAssetDependencyHash(
                AssetDatabase.GetAssetPath(source)) + ".asset";
            var rootAsset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var cached = rootAsset
                ? AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name)
                : new Dictionary<string, Mesh>();
            // Unity synchronizes the main object's name with the filename on import.
            if (rootAsset) cached[Labels[0]] = rootAsset;
            for (int sub = 0; sub < Labels.Length; sub++)
            {
                using var raw = new NativeArray<int>(mesh.GetSubMesh(sub).indexCount, Allocator.Temp);
                mesh.GetIndices(raw, sub);
                IEnumerable<int[]> groups = sub == 10 ? Books(vertices, raw.ToArray()) : new[] { raw.ToArray() };
                int index = 0;
                foreach (var tris in groups)
                {
                    bool fixedPart = sub == 3;
                    string name = sub == 10 ? $"Book {++index:00}" : Labels[sub];
                    var original = tris.Distinct().ToArray();
                    var points = original.Select(i => vertices[i]).ToArray();
                    Quaternion angle = sub == 10 ? BookTilt(points) : Quaternion.identity;
                    var inverse = Quaternion.Inverse(angle);
                    var bounds = new Bounds(inverse * points[0], Vector3.zero);
                    foreach (var v in points) bounds.Encapsulate(inverse * v);
                    var center = fixedPart ? Vector3.zero : bounds.center;
                    if (!cached.TryGetValue(name, out var part))
                    {
                        var map = original.Select((old, i) => (old,i)).ToDictionary(p => p.old, p => p.i);
                        part = new Mesh
                        {
                            name = name,
                            vertices = points.Select(v => inverse * v - center).ToArray(),
                            normals = original.Select(i => inverse * normals[i]).ToArray(),
                            tangents = original.Select(i => {
                                var t = tangents[i];
                                Vector3 dir = inverse * (Vector3)t;
                                return new Vector4(dir.x, dir.y, dir.z, t.w);
                            }).ToArray(),
                            uv = original.Select(i => uvs[i]).ToArray(),
                            triangles = tris.Select(i => map[i]).ToArray()
                        };
                        if (!rootAsset)
                        {
                            AssetDatabase.CreateAsset(part, path);
                            rootAsset = part;
                        }
                        else AssetDatabase.AddObjectToAsset(part, rootAsset);
                    }
                    if (fixedPart)
                    {
                        filter.sharedMesh = part;
                        renderer.sharedMaterials = new[] { materials[sub] };
                        PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                        Shelves(shelf.gameObject);
                        continue;
                    }
                    var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                    obj.transform.SetParent(room, false);
                    obj.transform.position = shelf.TransformPoint(angle * center);
                    obj.GetComponent<MeshFilter>().sharedMesh = part;
                    obj.GetComponent<MeshRenderer>().sharedMaterial = materials[sub];
                    grab(obj.transform, name);
                    if (obj.TryGetComponent<BoxCollider>(out var col))
                    {
                        col.center = part.bounds.center;
                        var size = part.bounds.size * .97f;
                        col.size = Vector3.Max(size, Vector3.one * .005f);
                    }
                    obj.transform.rotation = shelf.rotation * angle;
                }
            }
            AssetDatabase.SaveAssetIfDirty(rootAsset);
            return paper;
        }
    }
}
