using Colossal.Entities;
using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Collects <see cref="WEFormulaAttribute.RequiredUpdateGroups"/> from formulae on a text item.
    /// </summary>
    public static class WEUpdateGroupFormulaAnnotations
    {
        public static uint[] CollectRequiredGroups(EntityManager em, Entity entity)
        {
            if (entity == Entity.Null) return Array.Empty<uint>();

            var formulae = new List<string>(24);
            if (em.TryGetComponent<WETextDataMesh>(entity, out var mesh))
                CollectMeshFormulae(mesh, formulae);
            if (em.TryGetComponent<WETextDataMaterial>(entity, out var material))
                CollectMaterialFormulae(material, formulae);
            if (em.TryGetComponent<WETextDataTransform>(entity, out var transform))
                CollectTransformFormulae(transform, formulae);

            var unique = new List<uint>();
            for (int i = 0; i < formulae.Count; i++)
                AppendFromFormulaeString(formulae[i], unique);
            return unique.ToArray();
        }

        private static void CollectMeshFormulae(WETextDataMesh mesh, List<string> dest)
        {
            AddIfPresent(dest, mesh.ValueData.Formulae);
            AddIfPresent(dest, mesh.CustomMeshName.Formulae);
            AddIfPresent(dest, mesh.MaxWidthMeters.Formulae);
            AddIfPresent(dest, mesh.OffsetPositionFormulae.Formulae);
            AddIfPresent(dest, mesh.OffsetRotationFormulae.Formulae);
            AddIfPresent(dest, mesh.ScaleFormulae.Formulae);
        }

        private static void CollectMaterialFormulae(WETextDataMaterial material, List<string> dest)
        {
            AddIfPresent(dest, material.ColorFormulae);
            AddIfPresent(dest, material.EmissiveColorFormulae);
            AddIfPresent(dest, material.GlassColorFormulae);
            AddIfPresent(dest, material.NormalStrengthFormulae);
            AddIfPresent(dest, material.GlassRefractionFormulae);
            AddIfPresent(dest, material.MetallicFormulae);
            AddIfPresent(dest, material.SmoothnessFormulae);
            AddIfPresent(dest, material.EmissiveIntensityFormulae);
            AddIfPresent(dest, material.EmissiveExposureWeightFormulae);
            AddIfPresent(dest, material.CoatStrengthFormulae);
            AddIfPresent(dest, material.GlassThicknessFormulae);
            AddIfPresent(dest, material.ColorMask1Formulae);
            AddIfPresent(dest, material.ColorMask2Formulae);
            AddIfPresent(dest, material.ColorMask3Formulae);
        }

        private static void CollectTransformFormulae(WETextDataTransform transform, List<string> dest)
        {
            AddIfPresent(dest, transform.MustDrawFormulae);
            AddIfPresent(dest, transform.InstanceCountFn.Formulae);
            AddIfPresent(dest, transform.arrayInstancingCount.Formulae);
            AddIfPresent(dest, transform.arrayInstancingGapMeters.Formulae);
        }

        private static void AddIfPresent(List<string> dest, string formulae)
        {
            if (!string.IsNullOrWhiteSpace(formulae))
                dest.Add(formulae);
        }

        private static void AppendFromFormulaeString(string formulae, List<uint> unique)
        {
            var parts = WEFormulaeHelper.GetPathParts(formulae);
            if (parts == null) return;
            for (int i = 0; i < parts.Length; i++)
            {
                var token = parts[i];
                if (token == null || token.Length == 0 || token[0] != '&') continue;
                var split = token.Substring(1).Split(';');
                if (split.Length != 2) continue;
                var className = split[0];
                var methodName = split[1].Split('.')[0];
                var mi = WEFormulaeHelper.FindAvailableStaticFormulaMethod(className, methodName);
                if (mi == null) continue;
                var attr = mi.GetCustomAttribute<WEFormulaAttribute>();
                if (attr?.RequiredUpdateGroups == null) continue;
                for (int g = 0; g < attr.RequiredUpdateGroups.Length; g++)
                {
                    var id = attr.RequiredUpdateGroups[g];
                    if (!unique.Contains(id))
                        unique.Add(id);
                }
            }
        }
    }
}
