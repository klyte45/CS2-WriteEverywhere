using Belzont.Utils;
using Colossal.Entities;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE.Utils
{
    public static class WEXmlExtensions
    {
        public static WETextDataXml ToXml(Entity e, EntityManager em)
        {
            var hasMain = em.TryGetComponent<WETextDataMain>(e, out var weMain);
            var hasMat = em.TryGetComponent<WETextDataMaterial>(e, out var weMat);
            var hasMesh = em.TryGetComponent<WETextDataMesh>(e, out var weMesh);
            var hasTransf = em.TryGetComponent<WETextDataTransform>(e, out var weTransf);
            return BuildXmlFromComponents(hasMain, weMain, hasMat, weMat, hasMesh, weMesh, hasTransf, weTransf);
        }

        internal static WETextDataXml BuildXmlFromComponents(
            bool hasMain, WETextDataMain weMain,
            bool hasMat, WETextDataMaterial weMat,
            bool hasMesh, WETextDataMesh weMesh,
            bool hasTransf, WETextDataTransform weTransf)
        {
            var result = hasMain ? weMain.ToXml() : null;
            if (result is null) return result;
            if (hasMat)
            {
                switch (weMat.Shader)
                {
                    case WEShader.Default:
                        result.defaultStyle = weMat.ToDefaultXml();
                        break;
                    case WEShader.Glass:
                        result.glassStyle = weMat.ToGlassXml();
                        break;
                    case WEShader.Decal:
                        result.decalStyle = weMat.ToDecalXml();
                        break;
                }
            }
            if (hasMesh)
            {
                switch (weMesh.TextType)
                {
                    case WESimulationTextType.Text:
                        result.textMesh = weMesh.ToTextMeshXml();
                        break;
                    case WESimulationTextType.Image:
                        result.imageMesh = weMesh.ToImageMeshXml();
                        break;
                    case WESimulationTextType.Placeholder:
                        result.layoutMesh = weMesh.ToPlaceholderXml();
                        break;
                    case WESimulationTextType.WhiteTexture:
                        result.whiteMesh = weMesh.ToWhiteTextureXml();
                        break;
                    case WESimulationTextType.WhiteCube:
                        result.whiteCubeMesh = weMesh.ToWhiteCubeXml();
                        break;
                    case WESimulationTextType.MatrixTransform:
                        result.matrixTransform = weMesh.ToScalerXml();
                        break;
                    case WESimulationTextType.GameProp:
                        result.gameProp = weMesh.ToGamePropXml();
                        break;
                    case WESimulationTextType.NineSlice:
                        result.nineSliceMesh = weMesh.ToNineSliceXml();
                        break;
                }
            }
            result.transform = hasTransf ? weTransf.ToXml() : default;
            return result;
        }

        public static Entity ToEntity(this WETextDataXml xml, EntityManager em, out WETextDataMain main)
        {
            var result = em.CreateEntity();
            ToComponents(xml, out main, out WETextDataMesh mesh, out WETextDataMaterial material, out WETextDataTransform transform);
            em.AddComponentData(result, main);
            em.AddComponentData(result, mesh);
            em.AddComponentData(result, material);
            em.AddComponentData(result, transform);
            em.AddComponent<WETextComponentValid>(result);
            return result;
        }

        public static void ToComponents(this WETextDataXml xml, out WETextDataMain main, out WETextDataMesh mesh, out WETextDataMaterial material, out WETextDataTransform transform)
        {
            if (xml is null)
            {
                main = new() { ItemName = "<EMPTY NODE>" };
                material = default;
                mesh = default;
                transform = default;
                return;
            }
            main = xml.ToComponent();
            transform = xml.transform.ToComponent();
            if (xml.defaultStyle != null)
                material = WETextDataMaterial.ToComponent(xml.defaultStyle);
            else if (xml.glassStyle != null)
                material = WETextDataMaterial.ToComponent(xml.glassStyle);
            else if (xml.decalStyle != null)
                material = WETextDataMaterial.ToComponent(xml.decalStyle);
            else material = default;

            mesh = xml.textMesh?.ToComponent()
                ?? xml.imageMesh?.ToComponent()
                ?? xml.layoutMesh?.ToComponent()
                ?? xml.whiteMesh?.ToComponent()
                ?? xml.matrixTransform?.ToComponent()
                ?? xml.whiteCubeMesh?.ToComponent()
                ?? xml.gameProp?.ToComponent()
                ?? xml.nineSliceMesh?.ToComponent()
                ?? new() { TextType = WESimulationTextType.Archetype };

        }


        public static WETextDataXml ToXml(this WETextDataMain value)
            => new()
            {
                itemName = value.ItemName.ToString(),
            };
        public static WETextDataMain ToComponent(this WETextDataXml value)
            => new()
            {
                ItemName = value.itemName ?? ""
            };

        public static WETextDataXml.TransformXml ToXml(this WETextDataTransform value)
            => new()
            {
                offsetPosition = (Vector3Xml)value.offsetPosition,
                offsetRotation = (Vector3Xml)((Quaternion)value.offsetRotation).eulerAngles,
                scale = value.scaleFormulae.ToXml(),
                isAbsoluteScale = value.useAbsoluteSizeEditing,
                pivot = value.pivot,
                mustDraw = value.MustDrawFn.ToXml(),
                useFormulaeToCheckIfDraw = value.useFormulaeToCheckIfDraw,
                arrayAxisOrder = value.arrayAxisGrowthOrder,
                arrayInstancesData = value.arrayInstancingCount.ToXml(),
                arraySpacingData = value.arrayInstancingGapMeters.ToXml(),
                alignment = value.alignment,
                instanceCount = value.InstanceCountFn.ToXml(),
                pivotZ = value.pivotZ,
                propagateFormulaeFrozen = value.propagateFormulaeFrozen,

            };
        public static WETextDataTransform ToComponent(this WETextDataXml.TransformXml value)
            => value is null
            ? new WETextDataTransform
            {
                propagateFormulaeFrozen = false,
                scaleFormulae = new WETextDataValueFloat3 { defaultValue = new float3(1, 1, 1) }
            }
            : new()
            {
                offsetPosition = value.offsetPosition ?? default,
                offsetRotation = Quaternion.Euler(value.offsetRotation ?? default),
                scaleFormulae = value.scale?.ToComponent() ?? new WETextDataValueFloat3 { defaultValue = new float3(1, 1, 1) },
                useAbsoluteSizeEditing = value.isAbsoluteScale,
                pivot = value.pivot,
                MustDrawFn = value.mustDraw.ToComponent(),
                useFormulaeToCheckIfDraw = value.useFormulaeToCheckIfDraw,
                arrayInstancingCount = value.arrayInstancesData.ToComponent(),
                arrayInstancingGapMeters = value.arraySpacingData.ToComponent(),
                arrayAxisGrowthOrder = value.arrayAxisOrder,
                alignment = value.alignment,
                InstanceCountFn = value.instanceCount.ToComponent(),
                pivotZ = value.pivotZ,
                propagateFormulaeFrozen = value.propagateFormulaeFrozen,
            };


        public static WETextDataXml.MeshDataTextXml ToTextMeshXml(this WETextDataMesh value)
            => new()
            {
                fontName = value.originalName.Length > 0 ? value.originalName.ToString() : value.FontName.ToString(),
                MaxWidthMeters = value.MaxWidthMeters.ToXml(),
                rescaleHeightOnTextOverflow = value.RescaleHeightOnTextOverflow,
                text = value.ValueData.ToXml()
            };
        public static WETextDataMesh ToComponent(this WETextDataXml.MeshDataTextXml value)
            => value is null ? default : new()
            {
                FontName = value.fontName ?? "",
                originalName = $"{value.fontName}",
                MaxWidthMeters = value.MaxWidthMeters?.ToComponent() ?? default,
                ValueData = value.text?.ToComponent() ?? default,
                TextType = value.textType,
                RescaleHeightOnTextOverflow = value.rescaleHeightOnTextOverflow
            };
        public static WETextDataXml.MeshDataImageXml ToImageMeshXml(this WETextDataMesh value)
            => new()
            {
                atlas = value.Atlas.ToString(),
                mesh = value.CustomMeshName.ToXml(),
                image = value.ValueData.ToXml(),
            };
        public static WETextDataMesh ToComponent(this WETextDataXml.MeshDataImageXml value)
            => value is null ? default : new()
            {
                Atlas = value.atlas ?? "",
                originalName = $"{value.atlas}",
                CustomMeshName = value.mesh?.ToComponent() ?? default,
                ValueData = value.image?.ToComponent() ?? default,
                TextType = value.textType
            };
        public static WETextDataXml.MeshDataPlaceholderXml ToPlaceholderXml(this WETextDataMesh value)
            => new()
            {
                layout = value.ValueData.ToXml()
            };
        public static WETextDataMesh ToComponent(this WETextDataXml.MeshDataPlaceholderXml value)
            => value is null ? default : new()
            {
                ValueData = value.layout.ToComponent(),
                TextType = value.textType,
                originalName = $"{value.layout.defaultValue}",
            };

        public static WETextDataXml.MeshDataWhiteTextureXml ToWhiteTextureXml(this WETextDataMesh value)
            => new() { };
        public static WETextDataMesh ToComponent(this WETextDataXml.MeshDataWhiteTextureXml value)
            => value is null ? default : new()
            {
                TextType = value.textType
            };

        public static WETextDataXml.MeshDataWhiteCubeXml ToWhiteCubeXml(this WETextDataMesh value)
            => new()
            {
                childrenRefersToFrontFace = value.childrenRefersToFrontFace
            };
        public static WETextDataMesh ToComponent(this WETextDataXml.MeshDataWhiteCubeXml value)
            => value is null ? default : new()
            {
                TextType = value.textType,
                childrenRefersToFrontFace = value.childrenRefersToFrontFace
            };

        public static WETextDataXml.MeshDataMatrixTransformXml ToScalerXml(this WETextDataMesh value)
            => new()
            {
                scale = value.ScaleFormulae.ToXml(),
                offsetPosition = value.OffsetPositionFormulae.ToXml(),
                offsetRotation = value.OffsetRotationFormulae.ToXml(),
            };
        public static WETextDataMesh ToComponent(this WETextDataXml.MeshDataMatrixTransformXml value)
            => new()
            {
                ScaleFormulae = value?.scale.ToComponent() ?? new WETextDataValueFloat3
                {
                    defaultValue = new float3(1, 1, 1)
                },
                OffsetPositionFormulae = value?.offsetPosition.ToComponent() ?? new WETextDataValueFloat3(),
                OffsetRotationFormulae = value?.offsetRotation.ToComponent() ?? new WETextDataValueFloat3(),
                TextType = value.textType
            };

        public static WETextDataXml.MeshDataGamePropXml ToGamePropXml(this WETextDataMesh value)
            => new()
            {
                propName = value.ValueData.ToXml()
            };
        public static WETextDataMesh ToComponent(this WETextDataXml.MeshDataGamePropXml value)
                => value is null ? default : new()
                {
                    ValueData = value.propName.ToComponent(),
                    TextType = value.textType
                };

        public static WETextDataXml.MeshDataNineSliceXml ToNineSliceXml(this WETextDataMesh value)
            => new()
            {
                atlas = value.Atlas.ToString(),
                image = value.ValueData.ToXml(),
                pixelsPerMeter = value.PixelsPerMeter > 0f ? value.PixelsPerMeter : 256f,
                borderPixels = value.SliceBorderPixels.ToXml(),
            };
        public static WETextDataMesh ToComponent(this WETextDataXml.MeshDataNineSliceXml value)
            => value is null ? default : new()
            {
                Atlas = value.atlas ?? "",
                originalName = $"{value.atlas}",
                ValueData = value.image?.ToComponent() ?? default,
                PixelsPerMeter = value.pixelsPerMeter > 0f ? value.pixelsPerMeter : 256f,
                SliceBorderPixels = value.borderPixels?.ToComponent() ?? default,
                TextType = value.textType
            };



        public static WETextDataXml.FormulaeStringXml ToXml(this WETextDataValueString value) => new()
        {
            defaultValue = value.DefaultValue,
            formulae = value.Formulae
        };
        public static WETextDataXml.FormulaeFloatXml ToXml(this WETextDataValueFloat value) => new()
        {
            defaultValue = value.defaultValue,
            formulae = value.Formulae
        };
        public static WETextDataXml.FormulaeFloat3Xml ToXml(this WETextDataValueFloat3 value) => new()
        {
            defaultValue = (Vector3Xml)value.defaultValue,
            formulae = value.Formulae
        };
        public static WETextDataXml.FormulaeInt3Xml ToXml(this WETextDataValueInt3 value) => new()
        {
            defaultValue = (Vector3Xml)value.defaultValue,
            formulae = value.Formulae
        };
        public static WETextDataXml.FormulaeUShort4Xml ToXml(this WETextDataValueUshort4 value) => new()
        {
            defaultValue = (Vector4Xml)value.defaultValue,
            formulae = value.Formulae
        };
        public static WETextDataValueUshort4 ToComponent(this WETextDataXml.FormulaeUShort4Xml value)
        {
            if (value is null) return default;
            var result = new WETextDataValueUshort4
            {
                defaultValue = value.defaultValue,
                Formulae = value.formulae ?? ""
            };
            result.ApplyFixedDefault();
            return result;
        }
        public static WETextDataXml.FormulaeIntXml ToXml(this WETextDataValueInt value) => new()
        {
            defaultValue = value.defaultValue,
            formulae = value.Formulae
        };
        public static WETextDataXml.FormulaeColorRgbaXml ToRgbaXml(this WETextDataValueColor value) => new()
        {
            defaultValue = value.defaultValue,
            formulae = value.Formulae
        };
        public static WETextDataXml.FormulaeColorRgbXml ToRgbXml(this WETextDataValueColor value) => new()
        {
            defaultValue = value.defaultValue,
            formulae = value.Formulae
        };

        public static WETextDataValueString ToComponent(this WETextDataXml.FormulaeStringXml value)
        {
            if (value is null) return default;
            var result = new WETextDataValueString
            {
                DefaultValue = value.defaultValue ?? "",
                Formulae = value.formulae ?? ""
            };
            result.ApplyFixedDefault();
            return result;
        }
        public static WETextDataValueFloat ToComponent(this WETextDataXml.FormulaeFloatXml value)
        {
            if (value is null) return default;
            var result = new WETextDataValueFloat
            {
                defaultValue = value.defaultValue,
                Formulae = value.formulae ?? ""
            };
            result.ApplyFixedDefault();
            return result;
        }
        public static WETextDataValueFloat3 ToComponent(this WETextDataXml.FormulaeFloat3Xml value)
        {
            if (value is null) return default;
            var result = new WETextDataValueFloat3
            {
                defaultValue = value.defaultValue,
                Formulae = value.formulae ?? ""
            };
            result.ApplyFixedDefault();
            return result;
        }
        public static WETextDataValueInt3 ToComponent(this WETextDataXml.FormulaeInt3Xml value)
        {
            if (value is null) return default;
            var result = new WETextDataValueInt3
            {
                defaultValue = value.defaultValue,
                Formulae = value.formulae ?? ""
            };
            result.ApplyFixedDefault();
            return result;
        }
        public static WETextDataValueInt ToComponent(this WETextDataXml.FormulaeIntXml value)
        {
            if (value is null) return default;
            var result = new WETextDataValueInt
            {
                defaultValue = value.defaultValue,
                Formulae = value.formulae ?? ""
            };
            result.ApplyFixedDefault();
            return result;
        }
        public static WETextDataValueColor ToComponent(this WETextDataXml.FormulaeColorRgbaXml value)
        {
            if (value is null) return default;
            var result = new WETextDataValueColor
            {
                defaultValue = value.defaultValue,
                Formulae = value.formulae ?? ""
            };
            result.ApplyFixedDefault();
            return result;
        }
        public static WETextDataValueColor ToComponent(this WETextDataXml.FormulaeColorRgbXml value)
        {
            if (value is null) return default;
            var result = new WETextDataValueColor
            {
                defaultValue = value.defaultValue,
                Formulae = value.formulae ?? ""
            };
            result.ApplyFixedDefault();
            return result;
        }
    }
}
