using Belzont.Utils;
using BelzontWE.Utils;
using Colossal.OdinSerializer.Utilities;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    public struct WETextDataValueString
    {
        private int defaultValueStrBnk;
        private int formulaeStrBnk;
        public byte formulaeCompilationStatus;
        public bool InitializedEffectiveText { get; private set; }
        public FixedString512Bytes EffectiveValue { get; private set; }
        private bool loadingFnDone;
        private bool runtimeErrorLogged;

        private static readonly WEFormulaeEvalCore.EvalConfig<string> s_config = new()
        {
            nullFnFallback = "<InvalidFn2>",
            errorFallback = "<ERROR>",
            postProcess = v => v?.ToString().Trim().Truncate(500) ?? "<InvlidFn1>",
        };

        /// <summary>JIT/static init for <see cref="WEFormulaeEvalCore"/> string fast paths; call once from main thread.</summary>
        internal static void WarmupFormulaeEvalJit()
        {
            var initEff = false;
            var effVal = "";
            var loading = false;
            _ = WEFormulaeEvalCore.TryApplyNoFormulaFastPath(0, true, "", ref initEff, ref effVal, in s_config, out _);
            _ = WEFormulaeEvalCore.TryApplyFixedDefault(0, "", ref loading, ref initEff, ref effVal, in s_config, out _);
        }

        public string Formulae
        {
            readonly get => WEStringsBank.Instance[formulaeStrBnk];
            set
            {
                formulaeStrBnk = WEStringsBank.Instance[value ?? ""];
                loadingFnDone = false;
            }
        }

        public string DefaultValue
        {
            readonly get => WEStringsBank.Instance[defaultValueStrBnk];
            set
            {
                defaultValueStrBnk = WEStringsBank.Instance[value ?? ""];
            }
        }

        /// <summary>When no formula is set, copy <see cref="DefaultValue"/> into <see cref="EffectiveValue"/>.</summary>
        public bool ApplyFixedDefault()
        {
            if (formulaeStrBnk > 0)
                return false;

            var initEff = InitializedEffectiveText;
            var effVal = EffectiveValue.ToString();
            var defaultValue = WEStringsBank.Instance[defaultValueStrBnk] ?? "";
            if (!WEFormulaeEvalCore.TryApplyFixedDefault(
                    formulaeStrBnk, defaultValue, ref loadingFnDone, ref initEff, ref effVal, in s_config, out var changed))
                return false;
            InitializedEffectiveText = initEff;
            EffectiveValue = effVal ?? "";
            return changed;
        }

        public readonly bool IsEmpty => defaultValueStrBnk <= 0 && formulaeStrBnk <= 0;

        public byte SetFormulae(string newFormulae, out string[] errorFmtArgs)
        {
            if (newFormulae.IsNullOrWhitespace())
            {
                formulaeStrBnk = 0;
                errorFmtArgs = null;
                return 0;
            }
            var result = formulaeCompilationStatus = WEFormulaeHelper.SetFormulae<string>(newFormulae ?? "", out errorFmtArgs, out var value, out var resultFormulaeFn);
            if (result == 0)
            {
                Formulae = value;
            }
            return result;
        }

        public bool UpdateEffectiveValue(EntityManager em, Entity geometryEntity, Dictionary<string, string> vars)
        {
            var oldEff = EffectiveValue;
            if (TryApplyNoFormulaFastPath(out var changed))
                return changed || EffectiveValue != oldEff;
            return EvaluateWithReader(new EntityManagerECSReader(em), geometryEntity, oldEff, vars);
        }

        public bool UpdateEffectiveValue(EntityManager em, Entity geometryEntity, FixedString512Bytes oldEff, Dictionary<string, string> vars)
        {
            if (TryApplyNoFormulaFastPath(out var changed))
                return changed || EffectiveValue != oldEff;
            return EvaluateWithReader(new EntityManagerECSReader(em), geometryEntity, oldEff, vars);
        }

        public bool UpdateEffectiveValue(EntityManager em, Entity geometryEntity, string oldEffText, Dictionary<string, string> vars)
            => UpdateEffectiveValue(em, geometryEntity, (FixedString512Bytes)(oldEffText ?? ""), vars);

        public bool UpdateEffectiveValue(IECSReader reader, Entity geometryEntity, Dictionary<string, string> vars)
        {
            var oldEff = EffectiveValue;
            if (TryApplyNoFormulaFastPath(out var changed))
                return changed || EffectiveValue != oldEff;
            return EvaluateWithReader(reader, geometryEntity, oldEff, vars);
        }

        public bool UpdateEffectiveValue(IECSReader reader, Entity geometryEntity, FixedString512Bytes oldEff, Dictionary<string, string> vars)
        {
            if (TryApplyNoFormulaFastPath(out var changed))
                return changed || EffectiveValue != oldEff;
            return EvaluateWithReader(reader, geometryEntity, oldEff, vars);
        }

        public bool UpdateEffectiveValue(IECSReader reader, Entity geometryEntity, string oldEffText, Dictionary<string, string> vars)
            => UpdateEffectiveValue(reader, geometryEntity, (FixedString512Bytes)(oldEffText ?? ""), vars);

        private bool EvaluateWithReader(IECSReader reader, Entity geometryEntity, FixedString512Bytes oldEff, Dictionary<string, string> vars)
        {
            var initEff = InitializedEffectiveText;
            string effVal = EffectiveValue.ToString();
            var defaultValue = WEStringsBank.Instance[defaultValueStrBnk];
            var loadedOrChanged = WEFormulaeEvalCore.TryEvaluate(
                ref formulaeStrBnk, ref formulaeCompilationStatus, ref loadingFnDone,
                ref runtimeErrorLogged, ref initEff, defaultValue, ref effVal,
                reader.RawManager, geometryEntity, vars, in s_config);
            InitializedEffectiveText = initEff;
            EffectiveValue = effVal;
            return loadedOrChanged || EffectiveValue != oldEff;
        }

        private bool TryApplyNoFormulaFastPath(out bool changed)
        {
            changed = false;
            if (!loadingFnDone || formulaeStrBnk > 0)
                return false;

            if (InitializedEffectiveText)
            {
                var defFs = (FixedString512Bytes)(WEStringsBank.Instance[defaultValueStrBnk] ?? "");
                if (EffectiveValue.Equals(defFs))
                    return true;
            }

            var initEff = InitializedEffectiveText;
            string effVal = EffectiveValue.ToString();
            var defaultValue = WEStringsBank.Instance[defaultValueStrBnk];
            if (!WEFormulaeEvalCore.TryApplyNoFormulaFastPath(
                    formulaeStrBnk, loadingFnDone, defaultValue, ref initEff, ref effVal, in s_config, out changed))
                return false;
            InitializedEffectiveText = initEff;
            EffectiveValue = effVal;
            return true;
        }
    }
}