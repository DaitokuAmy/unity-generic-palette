namespace UnityGenericPalette {
    /// <summary>
    /// PaletteProfileContext の値解決拡張
    /// </summary>
    public static class PaletteProfileContextExtensions {
        /// <summary>
        /// 指定した EntryId に対応する現在の値を取得する
        /// </summary>
        /// <typeparam name="TPaletteAsset">取得対象の PaletteAsset 型</typeparam>
        /// <typeparam name="TProfileAsset">取得対象の ProfileAsset 型</typeparam>
        /// <typeparam name="TValue">取得対象の値型</typeparam>
        /// <param name="paletteProfileContext">参照する ProfileContext</param>
        /// <param name="entryId">取得対象の EntryId</param>
        /// <param name="value">取得できた値</param>
        /// <returns>取得できた場合は true</returns>
        public static bool TryGetCurrentValue<TPaletteAsset, TProfileAsset, TValue>(
            this IPaletteProfileContext paletteProfileContext,
            string entryId,
            out TValue value)
            where TPaletteAsset : PaletteAssetBase
            where TProfileAsset : PaletteProfileAssetBase<TPaletteAsset, TValue> {
            if (paletteProfileContext == null ||
                string.IsNullOrEmpty(entryId) ||
                !paletteProfileContext.TryGetCurrentPaletteProfile<TPaletteAsset, TProfileAsset>(
                    out var paletteAsset,
                    out var profileAsset) ||
                paletteAsset == null ||
                profileAsset == null ||
                !paletteAsset.TryGetEntryIndex(entryId, out var entryIndex)) {
                value = default;
                return false;
            }

            value = profileAsset.GetValueByIndex(entryIndex);
            return true;
        }
    }
}
