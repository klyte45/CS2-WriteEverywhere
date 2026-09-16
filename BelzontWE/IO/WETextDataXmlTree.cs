using Belzont.Serialization;
using Belzont.Utils;
using BelzontWE.Utils;
using Colossal.Entities;
using Colossal.Serialization.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using Unity.Entities;

namespace BelzontWE
{
    [XmlRoot("WELayout")]
    public class WETextDataXmlTree : IEquatable<WETextDataXmlTree>, ISerializable
    {
        public const int CURRENT_VERSION = 2;

        [XmlElement("self")]
        public WETextDataXml self;
        [XmlIgnore] public Colossal.Hash128 Guid { get; private set; } = System.Guid.NewGuid();

        [XmlElement("children")]
        public WETextDataXmlTree[] children = new WETextDataXmlTree[0];

        [XmlElement("variable")]
        public WETemplateVariable[] variables = new WETemplateVariable[0];

        [XmlElement("metadata")]
        public WEXmlMetadata[] metadatas = new WEXmlMetadata[0];


        [XmlElement("hideMesh")]
        public int[] MeshesToHide = new int[0];

        /// <summary>Repeating sibling elements; omit all when empty. Each value is <c>0x</c> + 8 hex digits.</summary>
        [XmlElement("updateGroup")]
        public string[] updateGroup = Array.Empty<string>();

        public bool ShouldSerializechildren() => self.layoutMesh is null;
        public bool ShouldSerializeupdateGroup() => updateGroup is { Length: > 0 };

        internal string ModSource { get; set; }
        public static WETextDataXmlTree FromEntity(Entity e, EntityManager em)
        {
            var result = new WETextDataXmlTree
            {
                self = WEXmlExtensions.ToXml(e, em)
            };
            if (em.TryGetBuffer<WESubTextRef>(e, true, out var subTextData))
            {
                result.children = new WETextDataXmlTree[subTextData.Length];
                for (int i = 0; i < subTextData.Length; i++)
                {
                    result.children[i] = FromEntity(subTextData[i].m_weTextData, em);
                }
            }
            if (em.TryGetBuffer<WETextDataVariable>(e, true, out var varData))
            {
                result.variables = new WETemplateVariable[varData.Length];
                for (int i = 0; i < varData.Length; i++)
                {
                    result.variables[i] = new()
                    {
                        key = varData[i].Key.ToString(),
                        value = varData[i].Value.ToString()
                    };
                }
            }
            var updateGroupIds = WEUpdateGroup.GetIds(em, e);
            if (updateGroupIds.Length > 0)
                result.updateGroup = WEUpdateGroupIdFormatting.FormatMany(updateGroupIds);
            return result;
        }

        public string ToXML(bool pretty = true) => XmlUtils.DefaultXmlSerialize(this, pretty);
        public static WETextDataXmlTree FromXML(string text)
        {
            try
            {
                return XmlUtils.DefaultXmlDeserialize<WETextDataXmlTree>(text);
            }
            catch { return null; }
        }

        public override bool Equals(object obj) => Equals(obj as WETextDataXmlTree);

        public bool Equals(WETextDataXmlTree other) => other is not null &&
                   EqualityComparer<WETextDataXml>.Default.Equals(self, other.self) &&
                   EqualityComparer<WETextDataXmlTree[]>.Default.Equals(children, other.children);

        public override int GetHashCode() => HashCode.Combine(self, children);

        public static bool operator ==(WETextDataXmlTree left, WETextDataXmlTree right) => EqualityComparer<WETextDataXmlTree>.Default.Equals(left, right);

        public static bool operator !=(WETextDataXmlTree left, WETextDataXmlTree right) => !(left == right);

        public void MergeChildren(WETextDataXmlTree other)
        {
            children = children.Concat(other.children).ToArray();
            Guid = System.Guid.NewGuid();
        }

        public WETextDataXmlTree Clone() => XmlUtils.CloneViaXml(this);

        public void PreCompileFormulas()
        {
            self?.PreCompileFormulas();
            if (children != null)
                foreach (var child in children)
                    child?.PreCompileFormulas();
        }

        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            writer.Write(CURRENT_VERSION);
            writer.WriteNullCheck(self);
            writer.Write(children?.Length ?? 0);
            for (int i = 0; i < children?.Length; i++)
            {
                writer.Write(children[i]);
            }
            writer.Write(variables?.Length ?? 0);
            for (int i = 0; i < variables?.Length; i++)
            {
                writer.Write(variables[i]);
            }
            var updateGroupIds = WEUpdateGroupIdFormatting.ParseMany(updateGroup);
            writer.Write(updateGroupIds.Length);
            for (int i = 0; i < updateGroupIds.Length; i++)
            {
                writer.Write(updateGroupIds[i]);
            }
        }

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            reader.Read(out int version);
            if (version > CURRENT_VERSION)
            {
                LogUtils.DoWarnLog($"Invalid version for {GetType()}: {version}");
                return;
            }
            reader.ReadNullCheck(out self);
            reader.Read(out int count);
            children = new WETextDataXmlTree[count];
            for (int i = 0; i < count; i++)
            {
                children[i] = new();
                reader.Read(children[i]);
            }
            if (version >= 1)
            {
                reader.Read(out int countVar);
                variables = new WETemplateVariable[countVar];
                for (int i = 0; i < countVar; i++)
                {
                    variables[i] = new();
                    reader.Read(variables[i]);
                }
            }
            if (version >= 2)
            {
                reader.Read(out int countGroups);
                var ids = new uint[countGroups];
                for (int i = 0; i < countGroups; i++)
                    reader.Read(out ids[i]);
                updateGroup = WEUpdateGroupIdFormatting.FormatMany(ids);
            }
            else
            {
                updateGroup = Array.Empty<string>();
            }
        }

        internal void MapFontAtlasesTemplates(string modId, HashSet<string> dictAtlases, HashSet<string> dictFonts, HashSet<string> dictTemplates, HashSet<string> dictMeshes)
        {
            if (self is null)
            {
                LogUtils.DoWarnLog($"WETextDataXmlTree: self is null for a file on modId {modId}");
                return;
            }

            self.MapFontAtlasesTemplates(modId, dictAtlases, dictFonts, dictTemplates, dictMeshes);
            if (children?.Length > 0)
            {
                foreach (var child in children)
                {
                    child.MapFontAtlasesTemplates(modId, dictAtlases, dictFonts, dictTemplates, dictMeshes);
                }
            }
        }
    }
}