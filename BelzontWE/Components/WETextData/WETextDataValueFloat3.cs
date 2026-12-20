using BelzontWE.Utils;
using Colossal.OdinSerializer.Utilities;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE
{
    public struct WETextDataValueFloat3
    {
        public float3 defaultValue;
        private int formulaeStrBnk;
        public byte formulaeCompilationStatus;
        public bool InitializedEffectiveText { get; private set; }
        public float3 EffectiveValue { get; private set; }

        /// <summary>Burst-safe: evaluated value when initialized, otherwise <see cref="defaultValue"/>.</summary>
        public readonly float3 EffectiveOrDefault()
            => InitializedEffectiveText ? EffectiveValue : defaultValue;

        private bool loadingFnDone;
        private bool runtimeErrorLogged;

        private static readonly WEFormulaeEvalCore.EvalConfig<float3> s_config = new()
        {
            nullFnFallback = new float3(float.NaN, float.NaN, float.NaN),
            errorFallback = new float3(float.NaN, float.NaN, float.NaN),
            equalityCheck = (a, b) => (Vector3)a == (Vector3)b,
        };

        public string Formulae
        {
            get => WEStringsBank.Instance[formulaeStrBnk];
            set
            {
                formulaeStrBnk = WEStringsBank.Instance[value ?? ""];
                loadingFnDone = false;
            }
        }

        /// <summary>When no formula is set, copy <see cref="defaultValue"/> into <see cref="EffectiveValue"/>.</summary>
        public bool ApplyFixedDefault()
        {
            var initEff = InitializedEffectiveText;
            var effVal = EffectiveValue;
            if (!WEFormulaeEvalCore.TryApplyFixedDefault(
                    formulaeStrBnk, defaultValue, ref loadingFnDone, ref initEff, ref effVal, in s_config, out var changed))
                return false;
            InitializedEffectiveText = initEff;
            EffectiveValue = effVal;
            return changed;
        }
        public byte SetFormulae(string newFormulae, out string[] errorFmtArgs)
        {
            if (newFormulae.IsNullOrWhitespace())
            {
                formulaeStrBnk = 0;
                errorFmtArgs = null;
                return 0;
            }
            var result = formulaeCompilationStatus = WEFormulaeHelper.SetFormulae<float3>(newFormulae ?? "", out errorFmtArgs, out var value, out var resultFormulaeFn);
            if (result == 0)
            {
                Formulae = value;
            }
            return result;
        }

        public bool UpdateEffectiveValue(EntityManager em, Entity geometryEntity, Dictionary<string, string> vars)
        {
            if (TryApplyNoFormulaFastPath(out var changed)) return changed;
            return EvaluateWithReader(new EntityManagerECSReader(em), geometryEntity, vars);
        }

        public bool UpdateEffectiveValue(IECSReader reader, Entity geometryEntity, Dictionary<string, string> vars)
        {
            if (TryApplyNoFormulaFastPath(out var changed)) return changed;
            return EvaluateWithReader(reader, geometryEntity, vars);
        }

        private bool EvaluateWithReader(IECSReader reader, Entity geometryEntity, Dictionary<string, string> vars)
        {
            var initEff = InitializedEffectiveText;
            var effVal = EffectiveValue;
            var result = WEFormulaeEvalCore.TryEvaluate(
                ref formulaeStrBnk, ref formulaeCompilationStatus, ref loadingFnDone,
                ref runtimeErrorLogged, ref initEff, defaultValue, ref effVal,
                reader.RawManager, geometryEntity, vars, in s_config);
            InitializedEffectiveText = initEff;
            EffectiveValue = effVal;
            return result;
        }

        private bool TryApplyNoFormulaFastPath(out bool changed)
        {
            var initEff = InitializedEffectiveText;
            var effVal = EffectiveValue;
            if (!WEFormulaeEvalCore.TryApplyNoFormulaFastPath(
                    formulaeStrBnk, loadingFnDone, defaultValue, ref initEff, ref effVal, in s_config, out changed))
                return false;
            InitializedEffectiveText = initEff;
            EffectiveValue = effVal;
            return true;
        }
    }
}