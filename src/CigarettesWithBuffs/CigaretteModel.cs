using System;
using System.IO;
using System.Reflection;
using Jotunn.Utils;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CigarettesWithBuffs
{
    // Loads the embedded mesh and textures, and builds the worn and dropped models.
    internal static class CigaretteModel
    {
        // The mesh is 1 unit long.
        private const float DroppedLength = 0.35f;

        // Turns "face" space (X right, Y up, Z forward) into the axes of the player's Head bone.
        // Measured from the 1.0.32 player prefab, where the bone is tilted 22 degrees.
        private static readonly Quaternion FaceToHeadBone =
            Quaternion.LookRotation(new Vector3(-0.927f, 0.375f, 0f), new Vector3(0.375f, 0.927f, 0f));

        private static Texture2D _puff;

        internal static void Build(GameObject prefab, CigaretteDefinition cig, bool headless)
        {
            Material source = prefab.GetComponentInChildren<MeshRenderer>(true)?.sharedMaterial;
            RemoveOriginalModel(prefab);
            Mesh mesh = null;
            Material material = null;

            if (!headless)
            {
                try
                {
                    material = LoadMaterial(source, cig);
                    mesh = LoadMesh(cig.Model);
                    if (_puff == null)
                    {
                        _puff = LoadTexture("puff.png");
                        _puff.wrapMode = TextureWrapMode.Clamp;
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError("Could not load the model for " + cig.DisplayName + ". The item still works, but is invisible. " + e);
                }
            }

            // The collider keeps a dropped cig from falling through the ground, also on servers without graphics.
            var dropped = new GameObject("model") { layer = prefab.layer };
            dropped.transform.SetParent(prefab.transform, false);
            dropped.AddComponent<BoxCollider>().size = new Vector3(0.08f, 0.08f, DroppedLength);
            if (mesh == null || material == null) return;

            Transform droppedMesh = AddMesh(dropped.transform, mesh, material, Size(cig, DroppedLength));
            // The pipe hangs below its mouthpiece, so center it on the collider.
            droppedMesh.localPosition = -Vector3.Scale(mesh.bounds.center, droppedMesh.localScale);

            // VisEquipment.AttachArmor copies children named attach_<joint> onto that joint and resets their
            // position, so the offset sits one level down. It switches on the child named "equiped" (sic).
            var attach = new GameObject("attach_Head") { layer = prefab.layer };
            attach.SetActive(false);
            attach.transform.SetParent(prefab.transform, false);

            var mouth = new GameObject("mouth") { layer = prefab.layer };
            mouth.transform.SetParent(attach.transform, false);
            AddMesh(mouth.transform, mesh, material, Size(cig, cig.WornLength));

            var equipped = new GameObject("equiped") { layer = prefab.layer };
            equipped.SetActive(false);
            equipped.transform.SetParent(attach.transform, false);
            equipped.transform.localRotation = FaceToHeadBone;
            if (cig.Burns) SmokeEffects.Build(equipped.transform, _puff, cig);

            var worn = attach.AddComponent<WornCigarette>();
            worn.Tip = Vector3.Scale(cig.Ember ?? FindTip(mesh), Size(cig, cig.WornLength));
            // The light sits just outside the ember: in front of a cig, above a bowl.
            worn.GlowOffset = cig.IsPipe ? new Vector3(0f, 0.025f, 0f) : new Vector3(0f, 0f, 0.02f);
            worn.SmokeDensity = cig.SmokeDensity;
        }

        internal static void PlaceInMouth(Transform attach, Vector3 tip, Vector3 glowOffset)
        {
            Transform mouth = attach.Find("mouth");
            Transform equipped = attach.Find("equiped");
            if (mouth == null || equipped == null) return;

            Vector3 offset = ModConfig.MouthOffset.Value;
            Quaternion angle = Quaternion.Euler(ModConfig.MouthRotation.Value);
            mouth.localPosition = FaceToHeadBone * offset;
            mouth.localRotation = FaceToHeadBone * angle;
            SmokeEffects.Place(equipped, offset, offset + angle * tip, glowOffset);
        }

        private static Transform AddMesh(Transform parent, Mesh mesh, Material material, Vector3 size)
        {
            var go = new GameObject("cig") { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        private static Vector3 Size(CigaretteDefinition cig, float length)
        {
            return new Vector3(length * cig.Thickness, length * cig.Thickness, length);
        }

        // The middle of the lit end. Not every cig is straight.
        private static Vector3 FindTip(Mesh mesh)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (Vector3 vertex in mesh.vertices)
            {
                if (vertex.z < 0.97f) continue;
                sum += vertex;
                count++;
            }
            return count > 0 ? sum / count : Vector3.forward;
        }

        private static void RemoveOriginalModel(GameObject prefab)
        {
            foreach (LODGroup lod in prefab.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lod);
            for (int i = prefab.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(prefab.transform.GetChild(i).gameObject);
            }
        }

        private static Material LoadMaterial(Material source, CigaretteDefinition cig)
        {
            if (source == null) throw new InvalidOperationException("The base item has no material to copy.");

            Texture2D baseColor = LoadTexture(cig.Model + "_base.png");
            Texture2D emissive = LoadTexture(cig.Model + "_emissive.png");

            // A copy of the vanilla resin material: Standard shader with glow and a normal map.
            // Both features stay on, because other shader variants may be missing from the game build.
            var material = new Material(source) { name = "Cigarettes_" + cig.PrefabName };
            material.SetTexture("_MainTex", baseColor);
            material.SetTexture("_BumpMap", FlatNormal());
            material.SetTexture("_EmissionMap", emissive);
            material.SetTextureScale("_MainTex", Vector2.one);
            material.SetTextureOffset("_MainTex", Vector2.zero);
            material.SetColor("_Color", Color.white);
            material.SetColor("_EmissionColor", cig.EmissionStrength);
            material.SetFloat("_Glossiness", 0.1f);
            material.SetFloat("_Metallic", 0f);
            return material;
        }

        private static Mesh LoadMesh(string name)
        {
            using (var reader = new BinaryReader(new MemoryStream(ReadAsset(name + ".bin"))))
            {
                int vertexCount = reader.ReadInt32();
                int indexCount = reader.ReadInt32();
                var vertices = new Vector3[vertexCount];
                var normals = new Vector3[vertexCount];
                var uvs = new Vector2[vertexCount];
                var triangles = new int[indexCount];
                for (int i = 0; i < vertexCount; i++) vertices[i] = ReadVector3(reader);
                for (int i = 0; i < vertexCount; i++) normals[i] = ReadVector3(reader);
                for (int i = 0; i < vertexCount; i++) uvs[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                for (int i = 0; i < indexCount; i++) triangles[i] = reader.ReadUInt16();

                var mesh = new Mesh { name = "Cigarettes_" + name, vertices = vertices, normals = normals, uv = uvs, triangles = triangles };
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Vector3 ReadVector3(BinaryReader reader)
        {
            return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }

        private static Texture2D FlatNormal()
        {
            // Unity's packed normal format keeps X in alpha and Y in green.
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { name = "Cigarettes_flat_normal" };
            texture.SetPixel(0, 0, new Color(1f, 0.5f, 1f, 0.5f));
            texture.Apply();
            return texture;
        }

        internal static Texture2D LoadTexture(string name)
        {
            Texture2D texture = AssetUtils.LoadImage(ReadAsset(name));
            if (texture == null) throw new InvalidDataException(name + " is not a readable image.");
            texture.name = "Cigarettes_" + name;
            return texture;
        }

        private static byte[] ReadAsset(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CigarettesWithBuffs.Assets." + name))
            {
                if (stream == null) throw new FileNotFoundException("Embedded file not found: " + name);
                using (var memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    return memory.ToArray();
                }
            }
        }
    }
}
