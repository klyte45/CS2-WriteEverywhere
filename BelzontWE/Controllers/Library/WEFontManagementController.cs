using Belzont.Interfaces;
using Belzont.Systems;
using Belzont.Utils;
using Colossal.OdinSerializer.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.Entities;

namespace BelzontWE
{
    public partial class WEFontManagementController : BindableSystemBase
    {
        private const string PREFIX = "fonts.";
        private FontServer m_fontServer;

        public override void SetupCallBinder(Action<string, Delegate> callBinder)
        {
            callBinder($"{PREFIX}requireFontInstallation", RequireFontInstallation);
            callBinder($"{PREFIX}requireFontsInstallation", RequireFontsInstallation);
            callBinder($"{PREFIX}listCityFonts", ListCityFonts);
            callBinder($"{PREFIX}checkFontExists", CheckFontExists);
            callBinder($"{PREFIX}getFontDetail", GetFontDetail);
            callBinder($"{PREFIX}renameCityFont", RenameCityFont);
            callBinder($"{PREFIX}deleteCityFont", DeleteCityFont);
            callBinder($"{PREFIX}duplicateCityFont", DuplicateCityFont);
            callBinder($"{PREFIX}listModsFonts", ListModsFonts);
            callBinder($"{PREFIX}cleanFontCache", CleanFontCache);
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_fontServer = World.GetOrCreateSystemManaged<FontServer>();
        }

        private bool CheckFontExists(string name) => m_fontServer.FontExists(name);

        private string RequireFontInstallation(string path)
        {
            if (!File.Exists(path)) return "";
            var name = Regex.Replace(Path.GetFileNameWithoutExtension(path), "[^A-Za-z0-9_]", "_").Truncate(30);
            if (FontServer.Instance.TryGetFont(name, out var font))
            {
                var i = 1;
                var baseName = name;
                do
                {
                    if (font.IsWeak)
                    {
                        break;
                    }
                    baseName = baseName.Truncate(29 - i.ToString().Length);
                    name = $"{baseName}_{i}";
                } while (FontServer.Instance.FontExists(name));
            }
            return FontServer.Instance.RegisterFont(name, File.ReadAllBytes(path)) ? name : null;
        }

        private string[] RequireFontsInstallation(string[] paths)
        {
            if (paths is null || paths.Length == 0) return Array.Empty<string>();
            var imported = new List<string>(paths.Length);
            foreach (var path in paths)
            {
                if (path.IsNullOrWhitespace()) continue;
                var name = RequireFontInstallation(path);
                if (!name.IsNullOrWhitespace()) imported.Add(name);
            }
            return [.. imported];
        }

        private Dictionary<string, bool> ListCityFonts() => m_fontServer.GetLoadedFontsNames().ToDictionary(x => x, x => x == FontServer.DEFAULT_FONT_KEY);

        private FontDetailResponse GetFontDetail(string name)
            => name == null || !m_fontServer.TryGetFont(name, out var entity)
                ? null
                : new()
                {
                    name = name,
                    guid = entity.Guid.ToString()
                };

        private void RenameCityFont(string oldName, string newName) => m_fontServer.RenameFont(oldName, newName);
        private void CleanFontCache(string oldName) => m_fontServer.CleanTextCache(oldName);
        private void DeleteCityFont(string name) => m_fontServer.DestroyFont(name);
        private void DuplicateCityFont(string srcName, string newName) => m_fontServer.DuplicateFont(srcName, newName);
        private List<ModFolder> ListModsFonts() => m_fontServer.ListModsExtraFolders();

        private class FontDetailResponse
        {
            public string name;
            public string guid;
        }
    }
}