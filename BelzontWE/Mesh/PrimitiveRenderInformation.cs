using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Commons.Utils.AssetPipeline;
using Colossal.Core;
using Colossal.IO.AssetDatabase.Internal;
using Colossal.IO.AssetDatabase.VirtualTexturing;
using Colossal.Mathematics;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Serialization;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE.Font.Utility
{
    public class PrimitiveRenderInformation : IBasicRenderInformation
    {
        public const string PLACEHOLDER_REFTEXT = "\0Placeholder\0";
        public static readonly PrimitiveRenderInformation LOADING_PLACEHOLDER = new(PLACEHOLDER_REFTEXT, null, null, null, default, null, null, null, Texture2D.whiteTexture);



        public PrimitiveRenderInformation(string refText,
            Vector3[] vertices, int[] triangles, Vector2[] uv, bool2 invertUv,
        Texture main, Texture normal = null, Texture control = null, Texture emissive = null, Texture mask = null)
        {
            m_refText = refText ?? throw new ArgumentNullException("refText");
            m_invertUv = invertUv;
            if (vertices != null && (triangles?.All(x => x < vertices.Length) ?? false))
            {
                m_vertices = vertices;
                m_triangles = triangles;
                m_uv = uv;
                var minUv = new Vector2(float.MaxValue, float.MaxValue);
                var maxUv = new Vector2(float.MinValue, float.MinValue);
                foreach (var uvI in uv)
                {
                    minUv = Vector2.Min(minUv, uvI);
                    maxUv = Vector2.Max(maxUv, uvI);
                }
                BoundsUV = new Bounds2(minUv, maxUv);
                Bounds = vertices.Length == 0 ? default : new Bounds3(vertices.Aggregate((x, y) => Vector3.Min(x, y)), vertices.Aggregate((x, y) => Vector3.Max(x, y)));
            }
            else if (triangles != null && vertices != null)
            {
                LogUtils.DoWarnLog($"m_vertices.Length = {m_vertices?.Length} | m_triangles: [{string.Join(",", m_triangles ?? new int[0])}]");
            }
            MainThreadDispatcher.RunOnMainThread(() =>
            {
                BaseMaterialDecal = WERenderingHelper.GenerateMaterial(WEShader.Decal, main, normal, mask, control, emissive);
                BaseMaterialDefault = WERenderingHelper.GenerateMaterial(WEShader.Default, main, normal, mask, control, emissive);
                BaseMaterialGlass = WERenderingHelper.GenerateMaterial(WEShader.Glass, main, normal, mask, control, emissive);
            });
            Guid = System.Guid.NewGuid();
            handleCheck = GCHandle.Alloc(main, GCHandleType.Weak);
        }

        public PrimitiveRenderInformation(WETextureAtlas textureAtlas, string refText,
           Vector3[] vertices, int[] triangles, Vector2[] uv, bool2 invertUv, bool useDecalBoxExtrusion = false)
        {
            m_refText = refText ?? throw new ArgumentNullException("refText");
            m_invertUv = invertUv;
            m_useDecalBoxExtrusion = useDecalBoxExtrusion;
            if (vertices != null && (triangles?.All(x => x < vertices.Length) ?? false))
            {
                m_vertices = vertices;
                m_triangles = triangles;
                m_uv = uv;
                var minUv = new Vector2(float.MaxValue, float.MaxValue);
                var maxUv = new Vector2(float.MinValue, float.MinValue);
                foreach (var uvI in uv)
                {
                    minUv = Vector2.Min(minUv, uvI);
                    maxUv = Vector2.Max(maxUv, uvI);
                }
                BoundsUV = new Bounds2(minUv, maxUv);
                Bounds = vertices.Length == 0 ? default : new Bounds3(vertices.Aggregate((x, y) => Vector3.Min(x, y)), vertices.Aggregate((x, y) => Vector3.Max(x, y)));
            }
            else if (triangles != null && vertices != null)
            {
                LogUtils.DoWarnLog($"m_vertices.Length = {m_vertices?.Length} | m_triangles: [{string.Join(",", m_triangles ?? [])}]");
            }
            MainThreadDispatcher.RunOnMainThread(() =>
            {
                var tss = World.DefaultGameObjectInjectionWorld.GetExistingSystemManaged<TextureStreamingSystem>();
                BaseMaterialDecal = textureAtlas.GenerateMaterial(WEShader.Decal, tss);
                BaseMaterialDefault = textureAtlas.GenerateMaterial(WEShader.Default, tss);
                BaseMaterialGlass = textureAtlas.GenerateMaterial(WEShader.Glass, tss);
            });
            Guid = System.Guid.NewGuid();
            handleCheck = GCHandle.Alloc(textureAtlas, GCHandleType.Weak);
        }

        public static PrimitiveRenderInformation Fill(BasicRenderInformationJob brij, Texture main)
        {
            if (brij.Invalid)
            {
                return null;
            }
            var bri = new PrimitiveRenderInformation(brij.originalText.ToString(), brij.vertices.ToArray(), brij.triangles.ToArray(), brij.uv1.ToArray(),
                brij.invertUv, main);
            if (bri.Mesh == null) return null;

            bri.m_colors32 = brij.colors.ToArray();

            bri.m_sizeMetersUnscaled = bri.Mesh.bounds.size;
            brij.Dispose();
            return bri;
        }

        private readonly Vector3[] m_vertices;
        private readonly int[] m_triangles;
        private Color32[] m_colors32;
        private readonly Vector2[] m_uv;
        public Bounds3 Bounds { get; private set; }
        public readonly Bounds3 m_boundsCube;

        private Mesh m_mesh;
        private Mesh m_meshBack;
        private Mesh[] m_meshCube;
        private Mesh[] m_meshCubeInverse;
        private Matrix4x4[] m_meshCubeOffsets;
        private GCHandle handleCheck;
        private readonly bool m_useDecalBoxExtrusion;
        private bool m_disposed;
        private static readonly ConcurrentQueue<PrimitiveRenderInformation> s_pendingDispose = new();


        public Bounds2 BoundsUV { get; }

        //  public Mesh GetMesh(WEShader shader) => shader == WEShader.Decal ? MeshCube : Mesh;
        public int MeshCount(WEShader shader) => shader == WEShader.Decal ? MeshCube.Length : 1;
        public Mesh GetMesh(WEShader shader, bool backface, int idx = 0) => shader == WEShader.Decal ? MeshCube[idx] : backface ? MeshBack : Mesh;
        public Mesh GetMeshCube(bool backface) => backface ? MeshCubeInverse[0] : MeshCube[0];
        public Matrix4x4 GetMeshTranslation(WEShader shader, int idx = 0) => shader == WEShader.Decal ? m_meshCubeOffsets[idx] : Matrix4x4.identity;
        public bool UsesDecalBoxExtrusion => m_useDecalBoxExtrusion;

        /// <summary>Per-entity nine-slice plane (atlas-held lifetime); not shared sprite <see cref="CachedBRI"/>.</summary>
        internal bool IsDynamicNineSliceMesh { get; set; }

        [XmlIgnore]
        private Mesh Mesh
        {
            get
            {
                if (m_mesh is null && m_vertices?.Length > 0)
                {
                    m_mesh = new Mesh
                    {
                        vertices = m_vertices,
                        triangles = m_triangles,
                        colors32 = m_colors32,
                        uv = m_uv,
                    };
                    m_mesh.RecalculateBounds();
                    m_mesh.RecalculateNormals();
                    m_mesh.tangents = m_vertices.Select(x => Vector4.zero).ToArray();
                }
                return m_mesh;
            }
        }
        [XmlIgnore]
        private Mesh MeshBack
        {
            get
            {
                if (m_meshBack is null && m_vertices?.Length > 0)
                {
                    m_meshBack = new Mesh
                    {
                        vertices = m_vertices,
                        triangles = [.. m_triangles.Reverse()],
                        colors32 = m_colors32,
                        uv = m_uv,
                    };
                    m_meshBack.RecalculateBounds();
                    m_meshBack.RecalculateNormals();
                    m_meshBack.tangents = [.. m_vertices.Select(x => Vector4.zero)];
                }
                return m_meshBack;
            }
        }
        [XmlIgnore]
        private Mesh[] MeshCube
        {
            get
            {
                if (m_meshCube is null && m_vertices?.Length > 0)
                {
                    if (m_useDecalBoxExtrusion)
                    {
                        WERenderingHelper.DecalBoxFromPlaneMesh(m_vertices, m_triangles, m_uv, out var boxV, out var boxT, out var boxUv);
                        m_meshCubeOffsets = [Matrix4x4.identity];
                        var mesh = new Mesh { vertices = boxV, triangles = boxT, uv = boxUv };
                        mesh.RecalculateBounds();
                        mesh.RecalculateNormals();
                        mesh.tangents = [.. boxV.Select(_ => Vector4.zero)];
                        m_meshCube = [mesh];
                        return m_meshCube;
                    }
                    WERenderingHelper.DecalCubeFromPlanes(m_vertices, m_uv, out var m_verticesCube, out var m_trianglesCube, out var m_uvCube, out m_meshCubeOffsets);
                    m_meshCube = m_verticesCube.Select((x, i) =>
                    {
                        var mesh = new Mesh
                        {
                            vertices = x,
                            triangles = m_trianglesCube[i],
                            uv = m_uvCube[i],
                        };
                        mesh.RecalculateBounds();
                        mesh.RecalculateNormals();
                        mesh.tangents = [.. x.Select(_ => Vector4.zero)];
                        return mesh;
                    }).ToArray();
                }
                return m_meshCube;
            }
        }
        [XmlIgnore]
        private Mesh[] MeshCubeInverse
        {
            get
            {
                if (m_meshCubeInverse is null && m_vertices?.Length > 0)
                {
                    if (m_useDecalBoxExtrusion)
                    {
                        WERenderingHelper.DecalBoxFromPlaneMesh(m_vertices, m_triangles, m_uv, out var boxV, out var boxT, out var boxUv);
                        m_meshCubeOffsets = [Matrix4x4.identity];
                        var mesh = new Mesh { vertices = boxV, triangles = [.. boxT.Reverse()], uv = boxUv };
                        mesh.RecalculateBounds();
                        mesh.RecalculateNormals();
                        mesh.tangents = [.. boxV.Select(_ => Vector4.zero)];
                        m_meshCubeInverse = [mesh];
                        return m_meshCubeInverse;
                    }
                    WERenderingHelper.DecalCubeFromPlanes(m_vertices, m_uv, out var m_verticesCube, out var m_trianglesCube, out var m_uvCube, out m_meshCubeOffsets);
                    m_meshCubeInverse = [.. m_verticesCube.Select((x, i) =>
                    {
                        var mesh = new Mesh
                        {
                            vertices = x,
                            triangles = [.. m_trianglesCube[i].Reverse()],
                            uv = m_uvCube[i],
                        };
                        mesh.RecalculateBounds();
                        mesh.RecalculateNormals();
                        mesh.tangents = [.. x.Select(_ => Vector4.zero)];
                        return mesh;
                    })];
                }
                return m_meshCubeInverse;
            }
        }

        [XmlIgnore]
        private DecalCharCoordinates[] m_cubeCharactersCoordinates;

        [XmlIgnore]
        public DecalCharCoordinates[] CubeCharCoordinates
        {
            get
            {
                if (m_cubeCharactersCoordinates is null && MeshCube is not null)
                {
                    m_cubeCharactersCoordinates = MeshCube.Select(x => new DecalCharCoordinates()).ToArray();
                    for (int i = 0; i < m_cubeCharactersCoordinates.Length; i++)
                    {
                        var uvBounds = (min: new float2(MeshCube[i].uv.Min(x => x.x), MeshCube[i].uv.Min(x => x.y)),
                                       max: new float2(MeshCube[i].uv.Max(x => x.x), MeshCube[i].uv.Max(x => x.y)));
                        var valueArea = new float4(uvBounds.min, uvBounds.max);
                        if (m_invertUv[0])
                        {
                            valueArea = valueArea.zyxw;
                        }
                        if (m_invertUv[1])
                        {
                            valueArea = valueArea.xwzy;
                        }
                        m_cubeCharactersCoordinates[i].textureArea = valueArea;
                        m_cubeCharactersCoordinates[i].meshSize = new float4(MeshCube[i].bounds.size, 0f);
                    }
                }
                return m_cubeCharactersCoordinates;
            }
        }
        public Colossal.Hash128 Guid { get; private set; }

        public bool IsError { get; set; } = false;

        public Material BaseMaterialDefault { get; private set; }

        public Material BaseMaterialDecal { get; private set; }

        public Material BaseMaterialGlass { get; private set; }

        /// <summary>Returns the <see cref="WETextureAtlas"/> backing this BRI when it was created
        /// from an atlas (VT path). Returns <c>null</c> for font/direct-texture BRIs.</summary>
        internal BelzontWE.Font.WETextureAtlas AtlasForVT
            => handleCheck.IsAllocated && handleCheck.Target is BelzontWE.Font.WETextureAtlas atlas ? atlas : null;

        public void NotifyRendering() => AtlasForVT?.MarkToNotify();

        public void BindVTToMaterial(Material material) => AtlasForVT?.BindVTToMaterial(material);

        public Vector2 m_sizeMetersUnscaled;
        public readonly string m_refText;
        private readonly bool2 m_invertUv;
        public bool m_isError = false;

        public override string ToString() => $"BRI [r={m_refText};v={m_vertices?.Length};sz={m_sizeMetersUnscaled};{(IsError ? "ERR" : "")}]";

        internal long GetSize() => GetMeshSize();

        public bool IsValid() => (handleCheck.IsAllocated && handleCheck.Target is not null) || m_refText.TrimToNull() == null;

        private long GetMeshSize()
        {
            unsafe
            {
                return
                    (sizeof(Color32) * (Mesh.colors32?.Length ?? 0))
                    + (sizeof(int) * 4)
                    + sizeof(Bounds)
                    + (sizeof(BoneWeight) * (Mesh.boneWeights?.Length ?? 0))
                    + (sizeof(Matrix4x4) * (Mesh.bindposes?.Length ?? 0))
                    + (sizeof(Vector3) * (Mesh.vertices?.Length ?? 0))
                    + (sizeof(Vector3) * (Mesh.normals?.Length ?? 0))
                    + (sizeof(Vector4) * (Mesh.tangents?.Length ?? 0))
                    + (sizeof(Vector2) * (Mesh.uv?.Length ?? 0))
                    + (sizeof(Vector2) * (Mesh.uv2?.Length ?? 0))
                    + (sizeof(Vector2) * (Mesh.uv3?.Length ?? 0))
                    + (sizeof(Vector2) * (Mesh.uv4?.Length ?? 0))
                    + (sizeof(Color) * (Mesh.colors?.Length ?? 0))
                    + (sizeof(int) * (Mesh.triangles?.Length ?? 0))
                    + sizeof(bool)
                    ;
            }
        }

        internal static void QueueDispose(PrimitiveRenderInformation bri)
        {
            if (bri is null || bri.m_disposed) return;
            s_pendingDispose.Enqueue(bri);
        }

        internal static void FlushQueuedDispose()
        {
            HashSet<PrimitiveRenderInformation> seen = null;
            while (s_pendingDispose.TryDequeue(out var bri))
            {
                if (bri is null) continue;
                seen ??= [];
                if (!seen.Add(bri)) continue;
                bri.Dispose();
            }
        }

        public void Dispose()
        {
            if (m_disposed) return;
            m_disposed = true;
            // Destroy only meshes that were already created. Lazy Mesh/MeshBack getters
            // construct Unity objects and must stay off this path.
            if (m_mesh) GameObject.Destroy(m_mesh);
            if (m_meshBack) GameObject.Destroy(m_meshBack);
            m_mesh = null;
            m_meshBack = null;
            m_meshCube?.ForEach(x => { if (x) GameObject.Destroy(x); });
            m_meshCubeInverse?.ForEach(x => { if (x) GameObject.Destroy(x); });
            m_meshCube = null;
            m_meshCubeInverse = null;
            if (handleCheck.IsAllocated) handleCheck.Free();
        }
    }

    public unsafe struct BasicRenderInformationJob : IDisposable
    {
        public NativeArray<Color32> colors;
        public NativeArray<Vector3> vertices;
        public NativeArray<int> triangles;
        public NativeArray<Vector2> uv1;
        public bool2 invertUv;

        public RangeVector m_YAxisOverflows;
        public RangeVector m_fontBaseLimits;
        public uint AtlasVersion;
        public FixedString512Bytes originalText;
        public bool Invalid => !Valid;
        public bool Valid;

        public void Dispose()
        {
            if (BasicIMod.TraceMode) LogUtils.DoTraceLog("DISPOSING BRIJ");
            colors.Dispose();
            vertices.Dispose();
            triangles.Dispose();
            uv1.Dispose();
        }
    }

    public struct RangeVector
    {
        public float min;
        public float max;

        public readonly float Offset => max - min;
        public readonly float Center => max + (min / 2);

        public override readonly string ToString() => $"[min = {min}, max = {max}]";
    }

    public struct DecalCharCoordinates
    {
        public float4 textureArea;
        public float4 meshSize;
    }
}
