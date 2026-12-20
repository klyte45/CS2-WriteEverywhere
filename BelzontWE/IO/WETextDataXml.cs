using Belzont.Serialization;
using Belzont.Utils;
using Colossal.OdinSerializer.Utilities;
using Colossal.Serialization.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;



#pragma warning disable IDE1006
using System.Xml.Serialization;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE
{
    public class WETemplateVariable : ISerializable
    {
        private const int CURRENT_VERSION = 0;
        [XmlAttribute][DefaultValue("")] public string key = "";
        [XmlAttribute][DefaultValue("")] public string value = "";

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            reader.CheckVersionK45(CURRENT_VERSION, GetType());
            reader.Read(out key);
            reader.Read(out value);
        }

        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            writer.Write(CURRENT_VERSION);
            writer.Write(key ?? "");
            writer.Write(value ?? "");
        }
    }
    public class WETextDataXml : ISerializable
    {
        private const int CURRENT_VERSION = 5;
        [XmlAttribute] public string itemName;

        [XmlElement] public TransformXml transform;
        [XmlElement][DefaultValue(null)] public MeshDataTextXml textMesh;
        [XmlElement][DefaultValue(null)] public MeshDataImageXml imageMesh;
        [XmlElement][DefaultValue(null)] public MeshDataPlaceholderXml layoutMesh;
        [XmlElement][DefaultValue(null)] public MeshDataWhiteTextureXml whiteMesh;
        [XmlElement][DefaultValue(null)] public MeshDataWhiteCubeXml whiteCubeMesh;
        [XmlElement][DefaultValue(null)] public MeshDataMatrixTransformXml matrixTransform;
        [XmlElement][DefaultValue(null)] public MeshDataGamePropXml gameProp;
        [XmlElement][DefaultValue(null)] public MeshDataNineSliceXml nineSliceMesh;
        [XmlElement] public DefaultStyleXml defaultStyle;
        [XmlElement] public GlassStyleXml glassStyle;
        [XmlElement] public DecalStyleXml decalStyle;

        public bool ShouldSerializetextMesh() => textMesh != null;
        public bool ShouldSerializeimageMesh() => imageMesh != null;
        public bool ShouldSerializelayoutMesh() => layoutMesh != null;
        public bool ShouldSerializewhiteMesh() => whiteMesh != null;
        public bool ShouldSerializewhiteCubeMesh() => whiteCubeMesh != null;
        public bool ShouldSerializegameProp() => gameProp != null;
        public bool ShouldSerializenineSliceMesh() => nineSliceMesh != null;
        public bool ShouldSerializedefaultStyle() => matrixTransform is null && layoutMesh is null && defaultStyle != null;
        public bool ShouldSerializeglassStyle() => matrixTransform is null && layoutMesh is null && glassStyle != null;
        public bool ShouldSerializedecalStyle() => matrixTransform is null && layoutMesh is null && decalStyle != null;
        public bool ShouldSerializescaler() => matrixTransform != null;

        public void PreCompileFormulas()
        {
            transform?.PreCompileFormulas();
            textMesh?.PreCompileFormulas();
            imageMesh?.PreCompileFormulas();
            layoutMesh?.PreCompileFormulas();
            matrixTransform?.PreCompileFormulas();
            defaultStyle?.PreCompileFormulas();
            glassStyle?.PreCompileFormulas();
            decalStyle?.PreCompileFormulas();
            gameProp?.PreCompileFormulas();
            nineSliceMesh?.PreCompileFormulas();
        }
        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            writer.Write(CURRENT_VERSION);
            writer.Write(itemName ?? "");
            writer.WriteNullCheck(transform);
            writer.WriteNullCheck(textMesh);
            writer.WriteNullCheck(imageMesh);
            writer.WriteNullCheck(layoutMesh);
            writer.WriteNullCheck(whiteMesh);
            writer.WriteNullCheck(defaultStyle);
            writer.WriteNullCheck(glassStyle);
            writer.WriteNullCheck(decalStyle);
            writer.WriteNullCheck(matrixTransform);
            writer.WriteNullCheck(whiteCubeMesh);
            writer.WriteNullCheck(gameProp);
            writer.WriteNullCheck(nineSliceMesh);
        }

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            reader.Read(out int version);
            if (version > CURRENT_VERSION)
            {
                LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                return;
            }
            reader.Read(out itemName);
            reader.ReadNullCheck(out transform);
            reader.ReadNullCheck(out textMesh);
            reader.ReadNullCheck(out imageMesh);
            reader.ReadNullCheck(out layoutMesh);
            reader.ReadNullCheck(out whiteMesh);
            reader.ReadNullCheck(out defaultStyle);
            reader.ReadNullCheck(out glassStyle);
            if (version >= 1)
            {
                reader.ReadNullCheck(out decalStyle);
            }
            if (version >= 2)
            {
                reader.ReadNullCheck(out matrixTransform);
            }
            if (version >= 3)
            {
                reader.ReadNullCheck(out whiteCubeMesh);
            }
            if (version >= 4)
            {
                reader.ReadNullCheck(out gameProp);
            }
            if (version >= 5)
            {
                reader.ReadNullCheck(out nineSliceMesh);
            }

        }

        internal void MapFontAtlasesTemplates(string modId, HashSet<string> dictAtlases, HashSet<string> dictFonts, HashSet<string> dictTemplates, HashSet<string> dictMeshes)
        {
            if (imageMesh != null || nineSliceMesh != null)
            {
                var atlasHolder = imageMesh?.atlas ?? nineSliceMesh?.atlas;
                if (atlasHolder.TrimToNull() != null && (atlasHolder.StartsWith($"{modId}:") || !atlasHolder.Contains(":")))
                {
                    var targetAtlas = atlasHolder.Split(":").Last();
                    dictAtlases.Add(targetAtlas);
                    if (imageMesh != null) imageMesh.atlas = $"{modId}:{targetAtlas}";
                    if (nineSliceMesh != null) nineSliceMesh.atlas = $"{modId}:{targetAtlas}";
                }
                if (imageMesh?.mesh != null && imageMesh.mesh.defaultValue.TrimToNull() != null && imageMesh.mesh.formulae.TrimToNull() is null && (imageMesh.mesh.defaultValue.StartsWith($"{modId}:") || !imageMesh.mesh.defaultValue.Contains(":")))
                {
                    var targetMesh = imageMesh.mesh.defaultValue.Split(":").Last();
                    dictMeshes.Add(targetMesh);
                    imageMesh.mesh.defaultValue = $"{modId}:{targetMesh}";
                }
            }
            else if (!modId.StartsWith(WEModIntegrationUtility.PREFIX_ASSET_STUFF) && textMesh != null && textMesh.fontName.TrimToNull() != null && (textMesh.fontName.StartsWith($"{modId}:") || !textMesh.fontName.Contains(":")))
            {
                var targetFont = textMesh.fontName.Split(":").Last();
                dictFonts.Add(targetFont);
                textMesh.fontName = $"{modId}:{targetFont}";
            }
            else if (layoutMesh != null && layoutMesh.layout.defaultValue is string layoutName && layoutName.TrimToNull() != null && (layoutName.StartsWith($"{modId}:") || !layoutName.Contains(":")))
            {
                var targetLayout = layoutName.Split(":").Last();
                dictTemplates.Add(targetLayout);
                layoutMesh.layout.defaultValue = $"{modId}:{targetLayout}";
            }

        }

        /// <summary>
        /// XML for transform scale: legacy <c>&lt;scale x=".." y=".." z=".."/&gt;</c> (plain Vector3) or
        /// <c>&lt;scale&gt;&lt;defaultValue .../&gt;&lt;/scale&gt;</c> with optional <c>formulae</c>.
        /// </summary>
        public class TransformScaleXml
        {
            [XmlAttribute("x")] public float x;
            [XmlAttribute("y")] public float y;
            [XmlAttribute("z")] public float z;
            [XmlAttribute] public string formulae;
            [XmlElement] public Vector3Xml defaultValue;

            public FormulaeFloat3Xml ToFormulaeFloat3Xml()
            {
                var dv = defaultValue ?? new Vector3Xml { x = x, y = y, z = z };
                return new FormulaeFloat3Xml
                {
                    defaultValue = dv,
                    formulae = formulae,
                };
            }

            public static TransformScaleXml From(FormulaeFloat3Xml source)
            {
                if (source is null) return null;
                return new TransformScaleXml
                {
                    defaultValue = source.defaultValue,
                    formulae = source.formulae,
                };
            }
        }

        public class TransformXml : ISerializable
        {
            private const int CURRENT_VERSION = 8;
            public Vector3Xml offsetPosition = new();
            public Vector3Xml offsetRotation = new();
            [XmlIgnore] public FormulaeFloat3Xml scale = new() { defaultValue = (Vector3Xml)new Vector3(1, 1, 1) };
            [XmlElement("scale")]
            public TransformScaleXml scaleXml
            {
                get => ShouldSerializescale() ? TransformScaleXml.From(scale) : null;
                set
                {
                    if (value is null) return;
                    scale = value.ToFormulaeFloat3Xml() ?? new FormulaeFloat3Xml { defaultValue = (Vector3Xml)Vector3.one };
                }
            }
            public bool ShouldSerializescaleXml() => ShouldSerializescale();
            [XmlAttribute][DefaultValue(WEPlacementPivot.MiddleCenter)] public WEPlacementPivot pivot = WEPlacementPivot.MiddleCenter;
            [XmlAttribute][DefaultValue(WEZPlacementPivot.Middle)] public WEZPlacementPivot pivotZ = WEZPlacementPivot.Middle;
            [XmlAttribute] public WEPlacementAlignment alignment = default;
            [XmlAttribute][DefaultValue(false)] public bool isAbsoluteScale;
            [XmlAttribute][DefaultValue(false)] public bool useFormulaeToCheckIfDraw;
            /// <summary>PSL: when true, freeze walk bit propagates to children (default false).</summary>
            [XmlAttribute][DefaultValue(false)] public bool propagateFormulaeFrozen = false;
            [XmlElement] public FormulaeFloatXml mustDraw;
            [XmlElement] public FormulaeIntXml instanceCount = new() { defaultValue = -1 };
            public void PreCompileFormulas()
            {
                WEFormulaeHelper.WarmCache<float>(mustDraw?.formulae);
                WEFormulaeHelper.WarmCache<int>(instanceCount?.formulae);
                WEFormulaeHelper.WarmCache<float3>(scale?.formulae);
            }
            public bool ShouldSerializescale() => scale != null && (scale.defaultValue != (Vector3Xml)Vector3.one || scale.ShouldSerializeformulae());
            [DefaultValue(null)]
            public Vector3Xml arrayInstances
            {
                set
                {
                    if (arrayInstancesData == null)
                    {
                        arrayInstancesData = new() { defaultValue = value };
                    }
                    else
                    {
                        arrayInstancesData.defaultValue = value;
                    }
                }
                get => default;
            }
            [DefaultValue(null)]
            public Vector3Xml arraySpacing
            {
                set
                {
                    if (arraySpacingData == null)
                    {
                        arraySpacingData = new() { defaultValue = value };
                    }
                    else
                    {
                        arraySpacingData.defaultValue = value;
                    }
                }
                get => default;
            }
            public WETextDataXml.FormulaeFloat3Xml arraySpacingData = new();
            public WETextDataXml.FormulaeInt3Xml arrayInstancesData = new();
            [XmlAttribute] public WETextDataTransform.ArrayInstancingAxisOrder arrayAxisOrder;

            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write((Vector3)offsetPosition);
                writer.Write((Vector3)offsetRotation);
                writer.WriteNullCheck(scale);
                writer.Write(isAbsoluteScale);
                writer.Write(pivot);
                writer.Write(useFormulaeToCheckIfDraw);
                writer.WriteNullCheck(mustDraw);
                writer.WriteNullCheck(arrayInstancesData);
                writer.WriteNullCheck(arraySpacingData);
                writer.Write(arrayAxisOrder);
                writer.WriteNullCheck(instanceCount);
                writer.Write(alignment);
                writer.Write(pivotZ);
                writer.Write(propagateFormulaeFrozen);


            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out float3 offsetPosition);
                reader.Read(out float3 offsetRotation);

                this.offsetPosition = (Vector3Xml)(Vector3)offsetPosition;
                this.offsetRotation = (Vector3Xml)(Vector3)offsetRotation;
                if (version <= 7)
                {
                    reader.Read(out float3 legacyScale);
                    scale = new FormulaeFloat3Xml { defaultValue = (Vector3Xml)(Vector3)legacyScale };
                }
                else
                {
                    reader.ReadNullCheck(out scale);
                    scale ??= new FormulaeFloat3Xml { defaultValue = (Vector3Xml)Vector3.one };
                }
                if (version >= 1)
                {
                    reader.Read(out isAbsoluteScale);
                }
                if (version >= 2)
                {
                    reader.Read(out pivot, WEPlacementPivot.MiddleCenter);
                }
                else
                {
                    pivot = WEPlacementPivot.MiddleCenter;
                }
                if (version >= 3)
                {
                    reader.Read(out useFormulaeToCheckIfDraw);
                    reader.ReadNullCheck(out mustDraw);


                    if (version <= 5)
                    {
                        reader.Read(out float3 arrayInstances);
                        this.arrayInstances = (Vector3Xml)(Vector3)arrayInstances;
                    }
                    else
                    {
                        reader.ReadNullCheck(out arrayInstancesData);
                    }
                    if (version <= 4)
                    {
                        reader.Read(out float3 arraySpacing);
                        this.arraySpacing = (Vector3Xml)(Vector3)arraySpacing;
                    }
                    else
                    {
                        reader.ReadNullCheck(out arraySpacingData);
                    }
                    reader.Read(out arrayAxisOrder);
                }
                if (version >= 4)
                {
                    reader.ReadNullCheck(out instanceCount);
                    reader.Read(out alignment);
                    reader.Read(out pivotZ);
                }
                else
                {
                    instanceCount = new()
                    {
                        defaultValue = -1
                    };
                }
                if (version >= 7)
                {
                    reader.Read(out propagateFormulaeFrozen);
                }
                else
                {
                    propagateFormulaeFrozen = false;
                }
            }
        }

        public class MeshDataWhiteTextureXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlIgnore] public WESimulationTextType textType => WESimulationTextType.WhiteTexture;
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
            }
        }
        public class MeshDataWhiteCubeXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlIgnore] public WESimulationTextType textType => WESimulationTextType.WhiteCube;
            [XmlAttribute][DefaultValue(false)] public bool childrenRefersToFrontFace = false;

            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(childrenRefersToFrontFace);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out childrenRefersToFrontFace);
            }
        }

        public class MeshDataMatrixTransformXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlIgnore] public WESimulationTextType textType => WESimulationTextType.MatrixTransform;
            [XmlElement] public FormulaeFloat3Xml scale = new() { defaultValue = (Vector3Xml)new Vector3(1, 1, 1) };
            [XmlElement] public FormulaeFloat3Xml offsetPosition;
            [XmlElement] public FormulaeFloat3Xml offsetRotation;
            public void PreCompileFormulas()
            {
                WEFormulaeHelper.WarmCache<float3>(scale?.formulae);
                WEFormulaeHelper.WarmCache<float3>(offsetPosition?.formulae);
                WEFormulaeHelper.WarmCache<float3>(offsetRotation?.formulae);
            }

            public bool ShouldSerializescale() => scale.defaultValue != Vector3.one || scale.ShouldSerializeformulae();
            public bool ShouldSerializeoffsetPosition() => offsetPosition != null && (offsetPosition.ShouldSerializedefaultValue() || offsetPosition.ShouldSerializeformulae());
            public bool ShouldSerializeoffsetRotation() => offsetRotation != null && (offsetRotation.ShouldSerializedefaultValue() || offsetRotation.ShouldSerializeformulae());

            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.WriteNullCheck(offsetPosition);
                writer.WriteNullCheck(offsetRotation);
                writer.WriteNullCheck(scale);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.ReadNullCheck(out offsetPosition);
                reader.ReadNullCheck(out offsetRotation);
                reader.ReadNullCheck(out scale);
            }
        }
        public class MeshDataTextXml : ISerializable
        {
            private const int CURRENT_VERSION = 1;
            [XmlIgnore] public WESimulationTextType textType => WESimulationTextType.Text;
            [XmlAttribute] public string fontName;
            [XmlAttribute][DefaultValue(false)] public bool rescaleHeightOnTextOverflow;
            [XmlElement] public FormulaeStringXml text;
            public void PreCompileFormulas()
            {
                WEFormulaeHelper.WarmCache<string>(text?.formulae);
                WEFormulaeHelper.WarmCache<float>(MaxWidthMeters?.formulae);
            }
            [XmlAttribute("maxWidthMeters")]
            [DefaultValue(default(float))]
            public float maxWidthMeters
            {
                set
                {
                    if (MaxWidthMeters == null)
                    {
                        MaxWidthMeters = new FormulaeFloatXml { defaultValue = value };
                    }
                    else
                    {
                        MaxWidthMeters.defaultValue = value;
                    }
                }
                get => default;
            }
            [XmlElement] public FormulaeFloatXml MaxWidthMeters;
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(fontName ?? "");
                writer.WriteNullCheck(text);
                writer.WriteNullCheck(MaxWidthMeters);
                writer.Write(rescaleHeightOnTextOverflow);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out fontName);
                reader.ReadNullCheck(out text);
                if (version == 0)
                {
                    reader.Read(out float maxWidthMeters);
                    MaxWidthMeters = new FormulaeFloatXml
                    {
                        defaultValue = maxWidthMeters
                    };
                }
                else
                {
                    reader.ReadNullCheck(out MaxWidthMeters);
                    reader.Read(out rescaleHeightOnTextOverflow);
                }
            }
        }
        public class MeshDataImageXml : ISerializable
        {
            private const int CURRENT_VERSION = 2;
            [XmlIgnore] public WESimulationTextType textType => WESimulationTextType.Image;
            [XmlAttribute] public string atlas;
            public void PreCompileFormulas()
            {
                WEFormulaeHelper.WarmCache<string>(mesh?.formulae);
                WEFormulaeHelper.WarmCache<string>(image?.formulae);
            }
            [XmlAttribute("mesh")]
            [DefaultValue("")]
            public string meshAttribute
            {
                set
                {
                    mesh.defaultValue = value;
                }
                get => null;
            }
            [XmlElement] public FormulaeStringXml mesh = new();
            [XmlElement] public FormulaeStringXml image;
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(atlas ?? "");
                writer.WriteNullCheck(image);
                writer.WriteNullCheck(mesh);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out atlas);
                reader.ReadNullCheck(out image);
                if (version == 1)
                {
                    reader.Read(out string meshName);
                    mesh = new FormulaeStringXml
                    {
                        defaultValue = meshName
                    };
                }
                else if (version >= 2)
                {
                    reader.ReadNullCheck(out mesh);
                }
                else
                {
                    mesh = new();
                }
            }
        }
        public class MeshDataPlaceholderXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlIgnore] public WESimulationTextType textType => WESimulationTextType.Placeholder;
            [XmlElement] public FormulaeStringXml layout;
            public void PreCompileFormulas() => WEFormulaeHelper.WarmCache<string>(layout?.formulae);
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.WriteNullCheck(layout);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.ReadNullCheck(out layout);
            }
        }

        public class MeshDataNineSliceXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlIgnore] public WESimulationTextType textType => WESimulationTextType.NineSlice;
            [XmlAttribute] public string atlas;
            [XmlAttribute][DefaultValue(256f)] public float pixelsPerMeter = 256f;
            public void PreCompileFormulas()
            {
                WEFormulaeHelper.WarmCache<string>(image?.formulae);
                WEFormulaeHelper.WarmCache<ushort4>(borderPixels?.formulae);
            }
            [XmlElement] public FormulaeStringXml image;
            [XmlElement] public FormulaeUShort4Xml borderPixels = new();
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(atlas ?? "");
                writer.Write(pixelsPerMeter);
                writer.WriteNullCheck(image);
                writer.WriteNullCheck(borderPixels);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out atlas);
                reader.Read(out pixelsPerMeter);
                reader.ReadNullCheck(out image);
                reader.ReadNullCheck(out borderPixels);
                if (!(pixelsPerMeter > 0f)) pixelsPerMeter = 256f;
                borderPixels ??= new();
            }
        }

        public class MeshDataGamePropXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlIgnore] public WESimulationTextType textType => WESimulationTextType.GameProp;
            [XmlElement] public FormulaeStringXml propName;
            public void PreCompileFormulas() => WEFormulaeHelper.WarmCache<string>(propName?.formulae);
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.WriteNullCheck(propName);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.ReadNullCheck(out propName);
            }
        }

        public class DefaultStyleXml : ISerializable
        {
            private const int CURRENT_VERSION = 2;
            [XmlIgnore] public WEShader shader => WEShader.Default;
            [XmlAttribute][DefaultValue(WETextDataMaterial.DEFAULT_DECAL_FLAGS)] public int decalFlags = WETextDataMaterial.DEFAULT_DECAL_FLAGS;
            [XmlAttribute][DefaultValue(false)] public bool renderBackface = false;
            [XmlAttribute][DefaultValue(false)] public bool useGlobalLight = false;
            [XmlElement] public FormulaeColorRgbaXml color = new() { defaultValue = Color.white };
            [XmlElement] public FormulaeColorRgbaXml emissiveColor = new() { defaultValue = Color.white };
            [XmlElement] public FormulaeFloatXml metallic;
            [XmlElement] public FormulaeFloatXml smoothness;
            [XmlElement] public FormulaeFloatXml emissiveIntensity;
            [XmlElement] public FormulaeFloatXml emissiveExposureWeight;
            [XmlElement] public FormulaeFloatXml coatStrength;
            [XmlElement] public FormulaeColorRgbXml colorMask1 = new() { defaultValue = Color.white };
            [XmlElement] public FormulaeColorRgbXml colorMask2 = new() { defaultValue = Color.white };
            [XmlElement] public FormulaeColorRgbXml colorMask3 = new() { defaultValue = Color.white };
            public void PreCompileFormulas()
            {
                WEFormulaeHelper.WarmCache<Color>(color?.formulae);
                WEFormulaeHelper.WarmCache<Color>(emissiveColor?.formulae);
                WEFormulaeHelper.WarmCache<float>(metallic?.formulae);
                WEFormulaeHelper.WarmCache<float>(smoothness?.formulae);
                WEFormulaeHelper.WarmCache<float>(emissiveIntensity?.formulae);
                WEFormulaeHelper.WarmCache<float>(emissiveExposureWeight?.formulae);
                WEFormulaeHelper.WarmCache<float>(coatStrength?.formulae);
                WEFormulaeHelper.WarmCache<Color>(colorMask1?.formulae);
                WEFormulaeHelper.WarmCache<Color>(colorMask2?.formulae);
                WEFormulaeHelper.WarmCache<Color>(colorMask3?.formulae);
            }
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(decalFlags);
                writer.WriteNullCheck(color);
                writer.WriteNullCheck(emissiveColor);
                writer.WriteNullCheck(metallic);
                writer.WriteNullCheck(smoothness);
                writer.WriteNullCheck(emissiveIntensity);
                writer.WriteNullCheck(emissiveExposureWeight);
                writer.WriteNullCheck(coatStrength);
                writer.WriteNullCheck(colorMask1);
                writer.WriteNullCheck(colorMask2);
                writer.WriteNullCheck(colorMask3);
                writer.Write(renderBackface);
                writer.Write(useGlobalLight);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out decalFlags);
                reader.ReadNullCheck(out color);
                reader.ReadNullCheck(out emissiveColor);
                reader.ReadNullCheck(out metallic);
                reader.ReadNullCheck(out smoothness);
                reader.ReadNullCheck(out emissiveIntensity);
                reader.ReadNullCheck(out emissiveExposureWeight);
                reader.ReadNullCheck(out coatStrength);
                reader.ReadNullCheck(out colorMask1);
                reader.ReadNullCheck(out colorMask2);
                reader.ReadNullCheck(out colorMask3);
                if (version >= 1)
                {
                    reader.Read(out renderBackface);
                }
                else
                {
                    renderBackface = false;
                }
                if (version >= 2)
                {
                    reader.Read(out useGlobalLight);
                }
                else
                {
                    useGlobalLight = false;
                }
            }
        }

        public class DecalStyleXml : ISerializable
        {
            /// <summary>v3: savegame migration forces RenderBackface true for older decals; XML uses inverted <see cref="projectFrontOnly"/>.</summary>
            private const int CURRENT_VERSION = 3;
            [XmlIgnore] public WEShader shader => WEShader.Decal;
            [XmlAttribute][DefaultValue(WETextDataMaterial.DEFAULT_DECAL_FLAGS)] public int decalFlags = WETextDataMaterial.DEFAULT_DECAL_FLAGS;
            [XmlElement] public FormulaeColorRgbaXml color = new() { defaultValue = Color.white };
            [XmlElement] public FormulaeFloatXml metallic;
            [XmlElement] public FormulaeFloatXml smoothness;
            [XmlElement] public FormulaeFloatXml normalOpacity;
            [XmlElement] public FormulaeFloatXml metallicOpacity;
            [XmlAttribute] public bool affectSmoothness;
            [XmlAttribute] public float drawOrder;
            /// <summary>
            /// Binary/component mirror of <see cref="WETextDataMaterial.RenderBackface"/> (not written to layout XML).
            /// Defaults true so inverted <see cref="projectFrontOnly"/> defaults false/absent (360°).
            /// </summary>
            [XmlIgnore] public bool renderBackface = true;
            /// <summary>
            /// Layout XML only — direct get/set inversion of <see cref="renderBackface"/>.
            /// Default false/absent = project on backfaces (360°). True = front-only (180°).
            /// </summary>
            [XmlAttribute][DefaultValue(false)]
            public bool projectFrontOnly
            {
                get => !renderBackface;
                set => renderBackface = !value;
            }
            public void PreCompileFormulas()
            {
                WEFormulaeHelper.WarmCache<Color>(color?.formulae);
                WEFormulaeHelper.WarmCache<float>(metallic?.formulae);
                WEFormulaeHelper.WarmCache<float>(smoothness?.formulae);
                WEFormulaeHelper.WarmCache<float>(normalOpacity?.formulae);
                WEFormulaeHelper.WarmCache<float>(metallicOpacity?.formulae);
            }

            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(decalFlags);
                writer.WriteNullCheck(color);
                writer.WriteNullCheck(metallic);
                writer.WriteNullCheck(smoothness);
                writer.Write(affectSmoothness);
                writer.Write(drawOrder);
                writer.WriteNullCheck(normalOpacity);
                writer.WriteNullCheck(metallicOpacity);
                writer.Write(renderBackface);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out decalFlags);
                reader.ReadNullCheck(out color);
                reader.ReadNullCheck(out metallic);
                reader.ReadNullCheck(out smoothness);
                reader.Read(out affectSmoothness);
                if (version == 0)
                {
                    reader.Read(out bool _);
                    reader.Read(out bool _);
                }
                reader.Read(out drawOrder);
                if (version >= 1)
                {
                    reader.ReadNullCheck(out normalOpacity);
                    reader.ReadNullCheck(out metallicOpacity);
                }
                if (version >= 2)
                {
                    reader.Read(out renderBackface);
                }
                else
                {
                    renderBackface = false;
                }
                // Pre-v3 decals used a centered (360°) volume regardless of RenderBackface; preserve that.
                if (version < 3)
                {
                    renderBackface = true;
                }
            }
        }
        public class GlassStyleXml : ISerializable
        {
            private const int CURRENT_VERSION = 2;
            [XmlIgnore] public WEShader shader => WEShader.Glass;
            [XmlAttribute][DefaultValue(WETextDataMaterial.DEFAULT_DECAL_FLAGS)] public int decalFlags = WETextDataMaterial.DEFAULT_DECAL_FLAGS;
            [XmlElement] public FormulaeColorRgbaXml color = new() { defaultValue = Color.clear };
            [XmlElement] public FormulaeColorRgbXml glassColor = new() { defaultValue = Color.white };
            [XmlElement] public FormulaeFloatXml glassRefraction = new() { defaultValue = 1 };
            public void PreCompileFormulas()
            {
                WEFormulaeHelper.WarmCache<Color>(color?.formulae);
                WEFormulaeHelper.WarmCache<Color>(glassColor?.formulae);
                WEFormulaeHelper.WarmCache<float>(glassRefraction?.formulae);
                WEFormulaeHelper.WarmCache<float>(metallic?.formulae);
                WEFormulaeHelper.WarmCache<float>(smoothness?.formulae);
                WEFormulaeHelper.WarmCache<float>(normalStrength?.formulae);
                WEFormulaeHelper.WarmCache<float>(glassThickness?.formulae);
            }
            [XmlElement] public FormulaeFloatXml metallic;
            [XmlElement] public FormulaeFloatXml smoothness;
            [XmlElement] public FormulaeFloatXml normalStrength;
            [XmlElement] public FormulaeFloatXml glassThickness = new() { defaultValue = .5f };
            [XmlAttribute][DefaultValue(false)] public bool renderBackface = false;
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(decalFlags);
                writer.WriteNullCheck(color);
                writer.WriteNullCheck(glassColor);
                writer.WriteNullCheck(glassRefraction);
                writer.WriteNullCheck(metallic);
                writer.WriteNullCheck(smoothness);
                writer.WriteNullCheck(normalStrength);
                writer.WriteNullCheck(glassThickness);
                writer.Write(renderBackface);
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                if (version >= 1)
                {
                    reader.Read(out decalFlags);
                }
                reader.ReadNullCheck(out color);
                reader.ReadNullCheck(out glassColor);
                reader.ReadNullCheck(out glassRefraction);
                reader.ReadNullCheck(out metallic);
                reader.ReadNullCheck(out smoothness);
                reader.ReadNullCheck(out normalStrength);
                reader.ReadNullCheck(out glassThickness);
                if (version >= 2)
                {
                    reader.Read(out renderBackface);
                }
                else
                {
                    renderBackface = false;
                }
            }
        }

        public class FormulaeStringXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlText] public string defaultValue;
            [XmlAttribute] public string formulae;
            public bool ShouldSerializeformulae() => !formulae.IsNullOrWhitespace();
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(defaultValue ?? "");
                writer.Write(formulae ?? "");
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out defaultValue);
                reader.Read(out formulae);
            }
        }
        public class FormulaeFloatXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlText] public float defaultValue;
            [XmlAttribute] public string formulae;
            public bool ShouldSerializeformulae() => !formulae.IsNullOrWhitespace();
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(defaultValue);
                writer.Write(formulae ?? "");
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out defaultValue);
                reader.Read(out formulae);
            }
        }
        public class FormulaeFloat3Xml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            public Vector3Xml defaultValue = new();
            [XmlAttribute] public string formulae;
            public bool ShouldSerializeformulae() => !formulae.IsNullOrWhitespace();
            public bool ShouldSerializedefaultValue() => (Vector3)(defaultValue) != Vector3.zero;
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write((float3)defaultValue);
                writer.Write(formulae ?? "");
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out float3 defaultValue);
                this.defaultValue = (Vector3Xml)defaultValue;
                reader.Read(out formulae);
            }
        }
        public class FormulaeInt3Xml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            public Vector3Xml defaultValue = new();
            [XmlAttribute] public string formulae;
            public bool ShouldSerializeformulae() => !formulae.IsNullOrWhitespace();
            public bool ShouldSerializedefaultValue() => (Vector3Int)(defaultValue) != Vector3Int.zero;
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write((int3)defaultValue);
                writer.Write(formulae ?? "");
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out int3 defaultValue);
                this.defaultValue = (Vector3Xml)defaultValue;
                reader.Read(out formulae);
            }
        }
        public class FormulaeUShort4Xml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            public Vector4Xml defaultValue = new();
            [XmlAttribute] public string formulae;
            public bool ShouldSerializeformulae() => !formulae.IsNullOrWhitespace();
            public bool ShouldSerializedefaultValue()
            {
                ushort4 v = defaultValue;
                return v.x != 0 || v.y != 0 || v.z != 0 || v.w != 0;
            }
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                ushort4 v = defaultValue;
                writer.Write((int)v.x);
                writer.Write((int)v.y);
                writer.Write((int)v.z);
                writer.Write((int)v.w);
                writer.Write(formulae ?? "");
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out int x);
                reader.Read(out int y);
                reader.Read(out int z);
                reader.Read(out int w);
                defaultValue = (Vector4Xml)new ushort4(
                    (ushort)math.clamp(x, 0, ushort.MaxValue),
                    (ushort)math.clamp(y, 0, ushort.MaxValue),
                    (ushort)math.clamp(z, 0, ushort.MaxValue),
                    (ushort)math.clamp(w, 0, ushort.MaxValue));
                reader.Read(out formulae);
            }
        }
        public class FormulaeIntXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlText] public int defaultValue;
            [XmlAttribute] public string formulae;
            public bool ShouldSerializeformulae() => !formulae.IsNullOrWhitespace();
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(defaultValue);
                writer.Write(formulae ?? "");
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out defaultValue);
                reader.Read(out formulae);
            }
        }
        public class FormulaeColorRgbXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlIgnore] public Color32 defaultValue;
            [XmlText] public string defaultValueRGB { get => defaultValue.ToRGB(); set => defaultValue = ColorExtensions.FromRGB(value); }
            [XmlAttribute] public string formulae;
            public bool ShouldSerializeformulae() => !formulae.IsNullOrWhitespace();
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(defaultValue);
                writer.Write(formulae ?? "");
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out defaultValue);
                reader.Read(out formulae);
            }
        }
        public class FormulaeColorRgbaXml : ISerializable
        {
            private const int CURRENT_VERSION = 0;
            [XmlIgnore] public Color32 defaultValue;
            [XmlText] public string defaultValueRGBA { get => defaultValue.ToRGBA(); set => defaultValue = ColorExtensions.FromRGBA(value); }
            [XmlAttribute] public string formulae;
            public bool ShouldSerializeformulae() => !formulae.IsNullOrWhitespace();
            public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
            {
                writer.Write(CURRENT_VERSION);
                writer.Write(defaultValue);
                writer.Write(formulae ?? "");
            }
            public void Deserialize<TReader>(TReader reader) where TReader : IReader
            {
                reader.Read(out int version);
                if (version > CURRENT_VERSION)
                {
                    LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                    return;
                }
                reader.Read(out defaultValue);
                reader.Read(out formulae);
            }
        }
    }
}
