using BelzontWE.Commons.Utils.AssetPipeline;
using BelzontWE.Font;
using BelzontWE.Font.Utility;
using BelzontWE.Layout;
using BelzontWE.Sprites;
using Colossal.Mathematics;
using System.Linq;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace BelzontWE
{
    public static class WERenderingHelper
    {
        public static readonly int ControlMask = Shader.PropertyToID("_ControlMask");
        public static readonly int MaskMap = Shader.PropertyToID("_MaskMap");
        public static readonly int NormalMap = Shader.PropertyToID("_NormalMap");
        public static readonly int EmissionMap = Shader.PropertyToID("_EmissiveColorMap");
        public static readonly int DecalLayerMask = Shader.PropertyToID("colossal_DecalLayerMask");
        public static readonly int UV0Offset = Shader.PropertyToID("_UV0Offset");
        public static readonly int TileOffset = Shader.PropertyToID("_TileOffset");
        public static readonly int Transmittance = -1;
        public static readonly int IOR = -1;

        public const string defaultShaderName = "BH/SG_DefaultShader";
        public const string defaultGlassShaderName = "BH/GlsShader";
        public const string defaultDecalShaderName = "BH/Decals/DefaultDecalShader";

        static WERenderingHelper()
        {
            var glassShader = Shader.Find(defaultGlassShaderName);
            var propertyCount = glassShader.GetPropertyCount();
            for (int i = 0; i < propertyCount && (Transmittance == -1 || IOR == -1); i++)
            {
                switch (glassShader.GetPropertyDescription(i))
                {
                    case "IOR":
                        IOR = glassShader.GetPropertyNameId(i);
                        break;
                    case "TransmittanceColor":
                        Transmittance = glassShader.GetPropertyNameId(i);
                        break;
                }
            }
        }


        // Extracted to KGeometryHelper — exposing via properties for backward compatibility.
        public static int[] kTriangleIndices => KGeometryHelper.kTriangleIndices;
        public static int[] kTriangleIndicesCube => KGeometryHelper.kTriangleIndicesCube;
        public static Vector3[] kVerticesPositionsCube => KGeometryHelper.kVerticesPositionsCube;
        public static Vector2[] kUvCube => KGeometryHelper.kUvCube;

        public static IBasicRenderInformation GenerateBri(FixedString32Bytes refName, WEImageInfo imageInfo)
        {
            return GenerateBri(refName, imageInfo.Main, imageInfo.Normal, imageInfo.ControlMask, imageInfo.Emissive, imageInfo.MaskMap);
        }
        // Extracted to KGeometryHelper — delegating for backward compatibility.
        public static void DecalCubeFromPlanes(Vector3[] originalVertices, Vector2[] originalUv, out Vector3[][] cubeVertices, out int[][] cubeTris, out Vector2[][] uvCube, out Matrix4x4[] cubeOffsets)
            => KGeometryHelper.DecalCubeFromPlanes(originalVertices, originalUv, out cubeVertices, out cubeTris, out uvCube, out cubeOffsets);

        public static void DecalBoxFromPlaneMesh(Vector3[] frontVerts, int[] frontTris, Vector2[] frontUv, out Vector3[] boxVertices, out int[] boxTriangles, out Vector2[] boxUv)
            => KGeometryHelper.DecalBoxFromPlaneMesh(frontVerts, frontTris, frontUv, out boxVertices, out boxTriangles, out boxUv);


        public static IBasicRenderInformation GenerateBri(FixedString32Bytes refName, Texture main, Texture normal, Texture control, Texture emissive, Texture mask)
        {
            var proportion = main.width / (float)main.height;
            var bri = new PrimitiveRenderInformation(refName.ToString(),
                new[]
                    {
                        new Vector3(-.5f * proportion, -.5f, 0f),
                        new Vector3(-.5f * proportion,  .5f ,0f),
                        new Vector3(.5f * proportion, .5f, 0f),
                        new Vector3(.5f * proportion, -.5f, 0f),
                    },
                uv: new[]
                    {
                        new Vector2(1, 0),
                        new Vector2(1, 1),
                        new Vector2(0, 1),
                        new Vector2(0, 0),
                    },
                triangles: kTriangleIndices,
                 main: main,
                 normal: normal,
                 control: control,
                 emissive: emissive,
                 mask: mask,
                 invertUv: default
                )
            {
                m_sizeMetersUnscaled = new Vector2(proportion, 1),
            };
            return bri;
        }

        public static Material GenerateMaterial(IBasicRenderInformation bri, WEShader shader)
        {
            Material result;
            switch (shader)
            {
                case WEShader.Default:
                    result = new Material(bri.BaseMaterialDefault);
                    break;
                case WEShader.Decal:
                    result = new Material(bri.BaseMaterialDecal);
                    break;
                case WEShader.Glass:
                    result = new Material(bri.BaseMaterialGlass);
                    break;
                default:
                    return null;
            }
            bri.BindVTToMaterial(result);
            return result;
        }

        public static Material GenerateMaterial(WEShader shader, Texture main, Texture normal = null, Texture mask = null, Texture control = null, Texture emissive = null)
        {
            var material = CreateDefaultMaterial(shader);
            if (material is null) return null;
            material.SetTexture(FontAtlas._BaseColorMap, main);
            if (mask && material.HasTexture(MaskMap)) material.SetTexture(MaskMap, mask);
            if (control && material.HasTexture(ControlMask)) material.SetTexture(ControlMask, control);
            if (normal && material.HasTexture(NormalMap)) material.SetTexture(NormalMap, normal);
            if (emissive && material.HasTexture(EmissionMap)) material.SetTexture(EmissionMap, emissive);
            return material;
        }
        internal static Material CreateDefaultMaterial(WEShader type)
        {
            Material material;
            switch (type)
            {
                case WEShader.Default:
                    material = new Material(Shader.Find(defaultShaderName));
                    material.SetFloat(DecalLayerMask, math.asfloat(8));
                    material.SetTexture("_EmissiveColorMap", Texture2D.whiteTexture);
                    break;
                case WEShader.Glass:
                    material = new Material(Shader.Find(defaultGlassShaderName));
                    material.SetFloat(DecalLayerMask, math.asfloat(8));
                    break;
                case WEShader.Decal:
                    material = new Material(Shader.Find(defaultDecalShaderName));
                    material.SetFloat(DecalLayerMask, math.asfloat(8));
                    material.SetFloat("_AffectAlbedo", 1);
                    material.SetFloat("_AffectNormal", 1);
                    material.SetFloat("_AffectMetal", 1);
                    material.SetFloat("_AffectAO", 1);
                    material.SetFloat("_AffectSmoothness", 1);
                    material.SetFloat("_AffectEmission", 1);
                    break;
                default:
                    return null;
            }
            material.enableInstancing = true;
            HDMaterial.ValidateMaterial(material);
            return material;
        }

        internal static IBasicRenderInformation GenerateBri(WETextureAtlas textureAtlas, WESpriteInfo spriteInfo)
        {
            var proportion = spriteInfo.Region.size.x / spriteInfo.Region.size.y;
            var min = new Vector2(spriteInfo.Region.position.x / textureAtlas.Width, spriteInfo.Region.position.y / textureAtlas.Height);
            var max = min + new Vector2(spriteInfo.Region.size.x / textureAtlas.Width, spriteInfo.Region.size.y / textureAtlas.Height);
            var bri = new PrimitiveRenderInformation(textureAtlas, spriteInfo.Name,
                        new[]
                            {
                                new Vector3(-.5f * proportion, -.5f, 0f),
                                new Vector3(-.5f * proportion, .5f, 0f),
                                new Vector3(.5f * proportion, .5f, 0f),
                                new Vector3(.5f * proportion, -.5f, 0f),
                            },
                        uv: new[]
                            {
                                new Vector2(max.x, min.y),
                                max,
                                new Vector2(min.x, max.y),
                                min
                            },
                        triangles: kTriangleIndices,
                 //verticesCube: kVerticesPositionsCube.Select(x => new Vector3(.5f * x.x, .5f * x.y, .5f * x.z)).ToArray(),
                 //uvCube: kUvCube,
                 //trianglesCube: kTriangleIndicesCube,

                 invertUv: default
            )
            {
                m_sizeMetersUnscaled = new Vector2(proportion, 1),
            };
            return bri;
        }
    }
}