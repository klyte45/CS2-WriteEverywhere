import engine from "cohtml/cohtml";

export const translate = function (key: string, fallback?: string) {
    const fullKey = `K45::WE.vuio[${key}]`;
    const tr = engine.translate(fullKey);
    if (tr === fullKey) {
        if (fallback !== undefined) {
            return fallback;
        }
        (window as any).K45_MISSING_I18N ??= new Set<string>();
        ((window as any).K45_MISSING_I18N as Set<string>).add(fullKey);
    }
    return tr;
}

/** Translate a full locale key (e.g. formula category i18n key from the backend). */
export const translate_fullKey = function (fullKey: string, fallback?: string) {
    const tr = engine.translate(fullKey);
    if (tr === fullKey) {
        (window as any).WE_MISSING_I18N ??= new Set<string>();
        ((window as any).WE_MISSING_I18N as Set<string>).add(fullKey);
        if (fallback !== undefined) {
            return fallback;
        }
    }
    return tr;
}

export const translate_formulaCategory = function (dll: string, category?: string, fallback?: string) {
    // Backend may already send a full i18n key as the category grouping id.
    if (category && category.includes("::")) {
        return translate_fullKey(category, fallback);
    }
    if (!category && dll.includes("::")) {
        return translate_fullKey(dll, fallback);
    }
    const fullKey = `K45::WE.formulaCategory[${dll.replace(".", "_")}${category ? "." + category : ""}]`;
    return translate_fullKey(fullKey, fallback);
}


