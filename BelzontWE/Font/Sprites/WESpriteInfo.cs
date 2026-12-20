using BelzontWE.Commons.Utils.AssetPipeline;
using BelzontWE.Font.Utility;
using BelzontWE.Layout;
using System;
using System.Xml.Serialization;

namespace BelzontWE.Sprites
{
    // WE-specific sprite info: extends KSpriteInfo with CachedBRI for render caching.
    public class WESpriteInfo : KSpriteInfo, IComparable<WESpriteInfo>, IEquatable<WESpriteInfo>
    {
        [XmlIgnore] public IBasicRenderInformation CachedBRI { get; set; }
        [XmlIgnore] public bool HasImageInfo { get; set; }
        [XmlIgnore] public float PixelsPerMeters { get; set; } = 100f;
        [XmlIgnore] public int BorderLeft { get; set; }
        [XmlIgnore] public int BorderRight { get; set; }
        [XmlIgnore] public int BorderTop { get; set; }
        [XmlIgnore] public int BorderBottom { get; set; }

        public void CopyImageInfo(WEImageInfo entry)
        {
            if (entry == null) return;
            HasImageInfo = entry.HasImageInfo;
            PixelsPerMeters = entry.PixelsPerMeters;
            BorderLeft = entry.BorderLeft;
            BorderRight = entry.BorderRight;
            BorderTop = entry.BorderTop;
            BorderBottom = entry.BorderBottom;
        }

        public void CopyImageInfo(WESpriteInfo entry)
        {
            if (entry == null) return;
            HasImageInfo = entry.HasImageInfo;
            PixelsPerMeters = entry.PixelsPerMeters;
            BorderLeft = entry.BorderLeft;
            BorderRight = entry.BorderRight;
            BorderTop = entry.BorderTop;
            BorderBottom = entry.BorderBottom;
        }

        public void CopyImageInfo(WEImageInfoXml xmlInfo)
        {
            if (xmlInfo == null) return;
            HasImageInfo = true;
            PixelsPerMeters = xmlInfo.pixelsPerMeters;
            if (xmlInfo.borders != null)
            {
                BorderLeft = xmlInfo.borders.left;
                BorderRight = xmlInfo.borders.right;
                BorderTop = xmlInfo.borders.top;
                BorderBottom = xmlInfo.borders.bottom;
            }
        }

        public int CompareTo(WESpriteInfo other) => m_Name.CompareTo(other.m_Name);

        public bool Equals(WESpriteInfo other) => m_Name.Equals(other.m_Name);

        public override bool Equals(object obj) => obj is WESpriteInfo spriteInfo && m_Name.Equals(spriteInfo.m_Name);

        public override int GetHashCode() => m_Name.GetHashCode();

        public override void Dispose() => CachedBRI?.Dispose();

        public static bool operator ==(WESpriteInfo lhs, WESpriteInfo rhs) => ReferenceEquals(lhs, rhs) || (lhs is not null && rhs is not null && lhs.m_Name.Equals(rhs.m_Name));

        public static bool operator !=(WESpriteInfo lhs, WESpriteInfo rhs) => !(lhs == rhs);
    }
}