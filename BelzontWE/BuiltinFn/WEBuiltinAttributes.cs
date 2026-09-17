using System;

namespace BelzontWE
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class WEBuiltinFunctionAttribute : Attribute
    {
        /// <summary>
        /// Full i18n key for the Formulae picker category (e.g. <see cref="WEFormulaCategoryI18n.Vehicle"/>).
        /// Soft-dep mods pass the same shape via <c>UpdateGroupBridge.RegisterFormulaUtilityClass</c>.
        /// </summary>
        public string Category { get; }
        public WEBuiltinFunctionAttribute(string category)
        {
            Category = category;
        }
    }

    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class WEFormulaAttribute : Attribute
    {
        public Type ReturnType { get; }
        public string Description { get; }

        /// <summary>
        /// PSL update-group ids this formula depends on (UI autosuggest / union into the item buffer).
        /// </summary>
        public uint[] RequiredUpdateGroups { get; set; }

        public WEFormulaAttribute(Type returnType, string description = null)
        {
            ReturnType = returnType;
            Description = description;
        }
    }
}
