using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnityGenericPalette.Editor {
    /// <summary>
    /// Palette 関連アセットを安全に作成、削除、同期する Editor API
    /// </summary>
    public static class PaletteAssetEditorUtility {
        private const string PaletteAssetsPropertyName = "_paletteAssets";
        private const string EntriesPropertyName = "_entries";
        private const string EntryIdPropertyName = "_entryId";
        private const string DisplayNamePropertyName = "_displayName";
        private const string DescriptionPropertyName = "_description";
        private const string ProfileIdPropertyName = "_profileId";
        private const string SortOrderPropertyName = "_sortOrder";
        private const string PaletteGuidPropertyName = "_paletteGuid";
        private const string PaletteLocalFileIdPropertyName = "_paletteLocalFileId";
        private const string ValuesPropertyName = "_values";
        private const string DefaultProfileIdPropertyName = "_defaultProfileId";
        private const string DefaultProfileId = "Default";
        private const string ProfileFolderName = "PaletteProfiles";
        private const string UndoCreateStorage = "Create Palette Storage";
        private const string UndoAddPalette = "Add Palette";
        private const string UndoDeletePalette = "Delete Palette";
        private const string UndoAddProfile = "Add Profile";
        private const string UndoDeleteProfile = "Delete Profile";
        private const string UndoSetDefaultProfile = "Set Default Profile";
        private const string UndoAddEntry = "Add Palette Entry";
        private const string UndoDeleteEntry = "Delete Palette Entry";
        private const string UndoDuplicateEntry = "Duplicate Palette Entry";
        private const string UndoReorderEntry = "Reorder Palette Entry";
        private const string UndoSynchronizeProfileValues = "Synchronize Profile Values";

        /// <summary>
        /// PaletteAssetStorage を作成する
        /// </summary>
        /// <param name="assetPath">作成先のアセットパス</param>
        /// <param name="setAsProjectSettings">Project Settings に既定 Storage として設定するか</param>
        /// <returns>作成した PaletteAssetStorage</returns>
        /// <exception cref="ArgumentException">assetPath が null または空文字の場合</exception>
        public static PaletteAssetStorage CreatePaletteAssetStorage(string assetPath, bool setAsProjectSettings = true) {
            if (string.IsNullOrEmpty(assetPath)) {
                throw new ArgumentException("Asset path must not be null or empty.", nameof(assetPath));
            }

            var assetFolderPath = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            if (string.IsNullOrEmpty(assetFolderPath) || !AssetDatabase.IsValidFolder(assetFolderPath)) {
                throw new ArgumentException($"Asset folder '{assetFolderPath}' does not exist.", nameof(assetPath));
            }

            var undoGroup = BeginUndoGroup(UndoCreateStorage);
            try {
                var uniqueAssetPath = AssetDatabase.GenerateUniqueAssetPath(assetPath);
                var paletteAssetStorage = ScriptableObject.CreateInstance<PaletteAssetStorage>();
                paletteAssetStorage.name = Path.GetFileNameWithoutExtension(uniqueAssetPath);

                AssetDatabase.CreateAsset(paletteAssetStorage, uniqueAssetPath);
                Undo.RegisterCreatedObjectUndo(paletteAssetStorage, UndoCreateStorage);
                EditorUtility.SetDirty(paletteAssetStorage);

                if (setAsProjectSettings) {
                    Undo.RecordObject(UnityGenericPaletteProjectSettings.instance, UndoCreateStorage);
                    UnityGenericPaletteProjectSettings.instance.SetPaletteAssetStorage(paletteAssetStorage);
                }

                AssetDatabase.SaveAssets();
                return paletteAssetStorage;
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// PaletteAssetStorage に PaletteAsset を追加する
        /// </summary>
        /// <typeparam name="TPaletteAsset">追加する PaletteAsset 型</typeparam>
        /// <param name="paletteAssetStorage">追加先 Storage</param>
        /// <param name="defaultProfileId">同時作成する既定 ProfileId</param>
        /// <param name="createDefaultProfile">既定 ProfileAsset を同時作成するか</param>
        /// <returns>作成した PaletteAsset</returns>
        public static TPaletteAsset AddPaletteAsset<TPaletteAsset>(PaletteAssetStorage paletteAssetStorage, string defaultProfileId = DefaultProfileId, bool createDefaultProfile = true)
            where TPaletteAsset : PaletteAssetBase {
            return (TPaletteAsset)AddPaletteAsset(
                paletteAssetStorage,
                typeof(TPaletteAsset),
                defaultProfileId,
                createDefaultProfile);
        }

        /// <summary>
        /// PaletteAssetStorage に PaletteAsset を追加する
        /// </summary>
        /// <param name="paletteAssetStorage">追加先 Storage</param>
        /// <param name="paletteAssetType">追加する PaletteAsset 型</param>
        /// <param name="defaultProfileId">同時作成する既定 ProfileId</param>
        /// <param name="createDefaultProfile">既定 ProfileAsset を同時作成するか</param>
        /// <returns>作成した PaletteAsset</returns>
        /// <exception cref="ArgumentNullException">paletteAssetStorage または paletteAssetType が null の場合</exception>
        /// <exception cref="ArgumentException">paletteAssetType が PaletteAssetBase ではない場合</exception>
        /// <exception cref="InvalidOperationException">Storage が未保存、または同じ型の PaletteAsset が登録済みの場合</exception>
        public static PaletteAssetBase AddPaletteAsset(PaletteAssetStorage paletteAssetStorage, Type paletteAssetType, string defaultProfileId = DefaultProfileId, bool createDefaultProfile = true) {
            if (paletteAssetStorage == null) {
                throw new ArgumentNullException(nameof(paletteAssetStorage));
            }

            if (paletteAssetType == null) {
                throw new ArgumentNullException(nameof(paletteAssetType));
            }

            if (!typeof(PaletteAssetBase).IsAssignableFrom(paletteAssetType) || paletteAssetType.IsAbstract) {
                throw new ArgumentException("Palette asset type must inherit from PaletteAssetBase.", nameof(paletteAssetType));
            }

            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(paletteAssetStorage))) {
                throw new InvalidOperationException("PaletteAssetStorage must be saved before adding a palette.");
            }

            if (ContainsPaletteAssetType(paletteAssetStorage, paletteAssetType)) {
                throw new InvalidOperationException($"{paletteAssetType.Name} is already registered in the PaletteAssetStorage.");
            }

            if (createDefaultProfile && GetProfileAssetType(paletteAssetType) == null) {
                throw new InvalidOperationException($"Profile asset type is not defined on {paletteAssetType.Name}.");
            }

            var undoGroup = BeginUndoGroup(UndoAddPalette);
            try {
                var paletteAsset = ScriptableObject.CreateInstance(paletteAssetType) as PaletteAssetBase;
                if (paletteAsset == null) {
                    throw new InvalidOperationException($"Failed to create {paletteAssetType.Name}.");
                }

                paletteAsset.name = paletteAssetType.Name;
                AssetDatabase.AddObjectToAsset(paletteAsset, paletteAssetStorage);
                Undo.RegisterCreatedObjectUndo(paletteAsset, UndoAddPalette);
                AddPaletteReference(paletteAssetStorage, paletteAsset, UndoAddPalette);
                EditorUtility.SetDirty(paletteAsset);
                EditorUtility.SetDirty(paletteAssetStorage);
                paletteAssetStorage.InvalidatePaletteAssetIdentityCache();

                AssetDatabase.SaveAssets();
                EnsurePaletteAssetGuid(paletteAsset, UndoAddPalette);

                if (createDefaultProfile) {
                    var profileId = string.IsNullOrEmpty(defaultProfileId)
                        ? GenerateUniqueProfileId(paletteAsset)
                        : defaultProfileId;
                    AddProfileAssetInternal(paletteAsset, profileId, true, UndoAddPalette, false);
                }

                AssetDatabase.SaveAssets();
                return paletteAsset;
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// PaletteAssetStorage から PaletteAsset を削除する
        /// </summary>
        /// <param name="paletteAssetStorage">削除元 Storage</param>
        /// <param name="paletteAsset">削除対象 PaletteAsset</param>
        /// <param name="deleteProfileAssets">関連 ProfileAsset も削除するか</param>
        /// <returns>削除した場合は true</returns>
        /// <exception cref="ArgumentNullException">paletteAssetStorage が null の場合</exception>
        public static bool DeletePaletteAsset(PaletteAssetStorage paletteAssetStorage, PaletteAssetBase paletteAsset, bool deleteProfileAssets = true) {
            if (paletteAssetStorage == null) {
                throw new ArgumentNullException(nameof(paletteAssetStorage));
            }

            if (paletteAsset == null) {
                return false;
            }

            var undoGroup = BeginUndoGroup(UndoDeletePalette);
            try {
                if (deleteProfileAssets) {
                    var profileAssets = GetProfileAssets(paletteAsset);
                    for (var i = 0; i < profileAssets.Count; i++) {
                        DeleteProfileAssetInternal(profileAssets[i], UndoDeletePalette, false);
                    }
                }

                RemovePaletteReference(paletteAssetStorage, paletteAsset, UndoDeletePalette);
                paletteAssetStorage.InvalidatePaletteAssetIdentityCache();
                EditorUtility.SetDirty(paletteAssetStorage);
                Undo.DestroyObjectImmediate(paletteAsset);
                AssetDatabase.SaveAssets();
                return true;
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// PaletteAsset に ProfileAsset を追加する
        /// </summary>
        /// <param name="paletteAsset">追加先 PaletteAsset</param>
        /// <param name="profileId">追加する ProfileId</param>
        /// <param name="setAsDefaultProfile">作成後に既定 Profile に設定するか</param>
        /// <returns>作成した ProfileAsset</returns>
        public static PaletteProfileAssetBase AddProfileAsset(PaletteAssetBase paletteAsset, string profileId, bool setAsDefaultProfile = false) {
            var undoGroup = BeginUndoGroup(UndoAddProfile);
            try {
                return AddProfileAssetInternal(paletteAsset, profileId, setAsDefaultProfile, UndoAddProfile, true);
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// ProfileAsset を削除する
        /// </summary>
        /// <param name="profileAsset">削除対象 ProfileAsset</param>
        /// <returns>削除した場合は true</returns>
        public static bool DeleteProfileAsset(PaletteProfileAssetBase profileAsset) {
            var undoGroup = BeginUndoGroup(UndoDeleteProfile);
            try {
                return DeleteProfileAssetInternal(profileAsset, UndoDeleteProfile, true);
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// PaletteAsset の既定 ProfileId を設定する
        /// </summary>
        /// <param name="paletteAsset">設定対象 PaletteAsset</param>
        /// <param name="defaultProfileId">設定する ProfileId</param>
        /// <exception cref="ArgumentNullException">paletteAsset が null の場合</exception>
        public static void SetDefaultProfileId(PaletteAssetBase paletteAsset, string defaultProfileId) {
            if (paletteAsset == null) {
                throw new ArgumentNullException(nameof(paletteAsset));
            }

            if (!string.IsNullOrEmpty(defaultProfileId) && !ContainsProfileId(paletteAsset, defaultProfileId)) {
                throw new InvalidOperationException($"ProfileId '{defaultProfileId}' was not found in {paletteAsset.GetType().Name}.");
            }

            SetDefaultProfileIdInternal(paletteAsset, defaultProfileId, UndoSetDefaultProfile, true);
        }

        /// <summary>
        /// PaletteAsset に Entry を追加する
        /// </summary>
        /// <param name="paletteAsset">追加先 PaletteAsset</param>
        /// <param name="entryId">追加する EntryId</param>
        /// <param name="displayName">表示名</param>
        /// <param name="description">説明文</param>
        /// <returns>作成した Entry</returns>
        public static PaletteEntry AddEntry(PaletteAssetBase paletteAsset, string entryId, string displayName = null, string description = null) {
            if (paletteAsset == null) {
                throw new ArgumentNullException(nameof(paletteAsset));
            }

            if (string.IsNullOrEmpty(entryId)) {
                throw new ArgumentException("Entry ID must not be null or empty.", nameof(entryId));
            }

            if (TryFindEntryIndex(paletteAsset, entryId, out _)) {
                throw new InvalidOperationException($"EntryId '{entryId}' already exists in {paletteAsset.GetType().Name}.");
            }

            var undoGroup = BeginUndoGroup(UndoAddEntry);
            try {
                var serializedObject = new SerializedObject(paletteAsset);
                var entriesProperty = GetRequiredArrayProperty(serializedObject, EntriesPropertyName);
                serializedObject.Update();

                var insertIndex = entriesProperty.arraySize;
                entriesProperty.InsertArrayElementAtIndex(insertIndex);
                var entryProperty = entriesProperty.GetArrayElementAtIndex(insertIndex);
                entryProperty.FindPropertyRelative(EntryIdPropertyName).stringValue = entryId;
                entryProperty.FindPropertyRelative(DisplayNamePropertyName).stringValue = displayName ?? $"Entry {insertIndex + 1}";
                entryProperty.FindPropertyRelative(DescriptionPropertyName).stringValue = description ?? string.Empty;
                serializedObject.ApplyModifiedProperties();

                paletteAsset.InvalidateEntryIndexCache();
                EditorUtility.SetDirty(paletteAsset);
                InsertProfileValues(paletteAsset, insertIndex, UndoAddEntry);
                AssetDatabase.SaveAssets();
                return paletteAsset.Entries[insertIndex];
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// PaletteAsset から EntryId に一致する Entry を削除する
        /// </summary>
        /// <param name="paletteAsset">削除元 PaletteAsset</param>
        /// <param name="entryId">削除する EntryId</param>
        /// <returns>削除した場合は true</returns>
        public static bool DeleteEntry(PaletteAssetBase paletteAsset, string entryId) {
            if (paletteAsset == null) {
                throw new ArgumentNullException(nameof(paletteAsset));
            }

            if (string.IsNullOrEmpty(entryId)) {
                return false;
            }

            return TryFindEntryIndex(paletteAsset, entryId, out var entryIndex) && DeleteEntryAt(paletteAsset, entryIndex);
        }

        /// <summary>
        /// PaletteAsset から指定 index の Entry を削除する
        /// </summary>
        /// <param name="paletteAsset">削除元 PaletteAsset</param>
        /// <param name="entryIndex">削除する Entry index</param>
        /// <returns>削除した場合は true</returns>
        public static bool DeleteEntryAt(PaletteAssetBase paletteAsset, int entryIndex) {
            if (paletteAsset == null) {
                throw new ArgumentNullException(nameof(paletteAsset));
            }

            if (entryIndex < 0 || entryIndex >= paletteAsset.Entries.Count) {
                return false;
            }

            var undoGroup = BeginUndoGroup(UndoDeleteEntry);
            try {
                var serializedObject = new SerializedObject(paletteAsset);
                var entriesProperty = GetRequiredArrayProperty(serializedObject, EntriesPropertyName);
                serializedObject.Update();
                DeleteArrayElementAtIndex(entriesProperty, entryIndex);
                serializedObject.ApplyModifiedProperties();

                paletteAsset.InvalidateEntryIndexCache();
                EditorUtility.SetDirty(paletteAsset);
                DeleteProfileValuesAt(paletteAsset, entryIndex, UndoDeleteEntry);
                AssetDatabase.SaveAssets();
                return true;
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// PaletteAsset の指定 index の Entry を複製する
        /// </summary>
        /// <param name="paletteAsset">複製元 PaletteAsset</param>
        /// <param name="entryIndex">複製する Entry index</param>
        /// <returns>複製した Entry</returns>
        public static PaletteEntry DuplicateEntryAt(PaletteAssetBase paletteAsset, int entryIndex) {
            if (paletteAsset == null) {
                throw new ArgumentNullException(nameof(paletteAsset));
            }

            if (entryIndex < 0 || entryIndex >= paletteAsset.Entries.Count) {
                throw new ArgumentOutOfRangeException(nameof(entryIndex), entryIndex, "Entry index is out of range.");
            }

            var undoGroup = BeginUndoGroup(UndoDuplicateEntry);
            try {
                var serializedObject = new SerializedObject(paletteAsset);
                var entriesProperty = GetRequiredArrayProperty(serializedObject, EntriesPropertyName);
                serializedObject.Update();

                var sourceEntryProperty = entriesProperty.GetArrayElementAtIndex(entryIndex);
                var sourceDisplayName = sourceEntryProperty.FindPropertyRelative(DisplayNamePropertyName).stringValue;
                var sourceDescription = sourceEntryProperty.FindPropertyRelative(DescriptionPropertyName).stringValue;
                var duplicatedEntryId = GenerateUniqueEntryId(paletteAsset);
                var insertIndex = entryIndex + 1;

                entriesProperty.InsertArrayElementAtIndex(insertIndex);
                var duplicatedEntryProperty = entriesProperty.GetArrayElementAtIndex(insertIndex);
                duplicatedEntryProperty.FindPropertyRelative(EntryIdPropertyName).stringValue = duplicatedEntryId;
                duplicatedEntryProperty.FindPropertyRelative(DisplayNamePropertyName).stringValue = sourceDisplayName;
                duplicatedEntryProperty.FindPropertyRelative(DescriptionPropertyName).stringValue = sourceDescription;
                serializedObject.ApplyModifiedProperties();

                paletteAsset.InvalidateEntryIndexCache();
                EditorUtility.SetDirty(paletteAsset);
                DuplicateProfileValuesAt(paletteAsset, entryIndex, insertIndex, UndoDuplicateEntry);
                AssetDatabase.SaveAssets();
                return paletteAsset.Entries[insertIndex];
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// PaletteAsset に対応する ProfileAsset の値配列を Entry 数へ同期する
        /// </summary>
        /// <param name="paletteAsset">同期対象 PaletteAsset</param>
        /// <returns>変更した場合は true</returns>
        public static bool SynchronizeProfileValues(PaletteAssetBase paletteAsset) {
            if (paletteAsset == null) {
                return false;
            }

            var profileAssets = GetProfileAssets(paletteAsset);
            var changed = false;
            for (var i = 0; i < profileAssets.Count; i++) {
                var serializedObject = new SerializedObject(profileAssets[i]);
                var valuesProperty = serializedObject.FindProperty(ValuesPropertyName);
                if (IsProfileValuesArraySynchronized(valuesProperty, paletteAsset.Entries)) {
                    continue;
                }

                serializedObject.Update();
                Undo.RecordObject(profileAssets[i], UndoSynchronizeProfileValues);
                SynchronizeProfileValuesArray(valuesProperty, paletteAsset.Entries);
                serializedObject.ApplyModifiedProperties();
                profileAssets[i].InvalidateCache();
                EditorUtility.SetDirty(profileAssets[i]);
                changed = true;
            }

            if (changed) {
                AssetDatabase.SaveAssets();
            }

            return changed;
        }

        /// <summary>
        /// PaletteAsset に対応する ProfileAsset の値配列が Entry 数と一致しているか確認し、必要に応じて同期する
        /// </summary>
        /// <param name="paletteAsset">確認対象 PaletteAsset</param>
        /// <returns>変更した場合は true</returns>
        public static bool EnsureProfileValuesSynchronized(PaletteAssetBase paletteAsset) {
            if (paletteAsset == null) {
                return false;
            }

            var profileAssets = GetProfileAssets(paletteAsset);
            for (var i = 0; i < profileAssets.Count; i++) {
                var serializedObject = new SerializedObject(profileAssets[i]);
                var valuesProperty = serializedObject.FindProperty(ValuesPropertyName);
                if (IsProfileValuesArraySynchronized(valuesProperty, paletteAsset.Entries)) {
                    continue;
                }

                return SynchronizeProfileValues(paletteAsset);
            }

            return false;
        }

        /// <summary>
        /// PaletteAssetStorage に登録された PaletteAsset 一覧を取得する
        /// </summary>
        /// <param name="paletteAssetStorage">取得対象 Storage</param>
        /// <returns>PaletteAsset 一覧</returns>
        public static List<PaletteAssetBase> GetPaletteAssets(PaletteAssetStorage paletteAssetStorage) {
            var paletteAssets = new List<PaletteAssetBase>();
            if (paletteAssetStorage == null) {
                return paletteAssets;
            }

            for (var i = 0; i < paletteAssetStorage.PaletteAssets.Count; i++) {
                var paletteAsset = paletteAssetStorage.PaletteAssets[i];
                if (paletteAsset == null) {
                    continue;
                }

                paletteAssets.Add(paletteAsset);
            }

            return paletteAssets;
        }

        /// <summary>
        /// PaletteAsset に対応する ProfileAsset 一覧を取得する
        /// </summary>
        /// <param name="paletteAsset">取得対象 PaletteAsset</param>
        /// <returns>ProfileAsset 一覧</returns>
        public static List<PaletteProfileAssetBase> GetProfileAssets(PaletteAssetBase paletteAsset) {
            var profileAssets = new List<PaletteProfileAssetBase>();
            if (paletteAsset == null) {
                return profileAssets;
            }

            PaletteAssetIdentityEditorUtility.EnsurePaletteAssetGuid(paletteAsset);

            var profileAssetType = GetProfileAssetType(paletteAsset);
            if (profileAssetType == null) {
                return profileAssets;
            }

            var guids = AssetDatabase.FindAssets($"t:{profileAssetType.Name}");
            for (var i = 0; i < guids.Length; i++) {
                var assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                var profileAsset = AssetDatabase.LoadAssetAtPath(assetPath, profileAssetType) as PaletteProfileAssetBase;
                if (profileAsset == null) {
                    continue;
                }

                PaletteAssetIdentityEditorUtility.SynchronizeProfileAssetPaletteGuid(profileAsset);
                if (!PaletteAssetIdentityEditorUtility.IsAssignedToPalette(profileAsset, paletteAsset)) {
                    continue;
                }

                profileAssets.Add(profileAsset);
            }

            profileAssets.Sort(CompareProfileAsset);
            return profileAssets;
        }

        /// <summary>
        /// PaletteAsset に対応する ProfileAsset 型を取得する
        /// </summary>
        /// <param name="paletteAsset">取得対象 PaletteAsset</param>
        /// <returns>ProfileAsset 型</returns>
        public static Type GetProfileAssetType(PaletteAssetBase paletteAsset) {
            if (paletteAsset == null) {
                return null;
            }

            return GetProfileAssetType(paletteAsset.GetType());
        }

        /// <summary>
        /// PaletteAsset 内で未使用の EntryId を生成する
        /// </summary>
        /// <param name="paletteAsset">対象 PaletteAsset</param>
        /// <returns>未使用の EntryId</returns>
        public static string GenerateUniqueEntryId(PaletteAssetBase paletteAsset) {
            if (paletteAsset == null) {
                throw new ArgumentNullException(nameof(paletteAsset));
            }

            var entryIds = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < paletteAsset.Entries.Count; i++) {
                if (paletteAsset.Entries[i] == null || string.IsNullOrEmpty(paletteAsset.Entries[i].EntryId)) {
                    continue;
                }

                entryIds.Add(paletteAsset.Entries[i].EntryId);
            }

            var index = 1;
            while (true) {
                var entryId = $"entry{index}";
                if (!entryIds.Contains(entryId)) {
                    return entryId;
                }

                index++;
            }
        }

        /// <summary>
        /// PaletteAsset 内で未使用の ProfileId を生成する
        /// </summary>
        /// <param name="paletteAsset">対象 PaletteAsset</param>
        /// <returns>未使用の ProfileId</returns>
        public static string GenerateUniqueProfileId(PaletteAssetBase paletteAsset) {
            if (paletteAsset == null) {
                throw new ArgumentNullException(nameof(paletteAsset));
            }

            var profileAssets = GetProfileAssets(paletteAsset);
            var profileIds = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < profileAssets.Count; i++) {
                if (profileAssets[i] == null || string.IsNullOrEmpty(profileAssets[i].ProfileId)) {
                    continue;
                }

                profileIds.Add(profileAssets[i].ProfileId);
            }

            var index = 1;
            while (true) {
                var profileId = $"profile{index}";
                if (!profileIds.Contains(profileId)) {
                    return profileId;
                }

                index++;
            }
        }

        /// <summary>
        /// ReorderableList で並び替えた Entry と Profile 値配列を同期する
        /// </summary>
        /// <param name="paletteAsset">並び替え対象 PaletteAsset</param>
        /// <param name="serializedObject">Entry 変更を保持する SerializedObject</param>
        /// <param name="previousEntryIds">並び替え前 EntryId 一覧</param>
        /// <param name="nextEntryIds">並び替え後 EntryId 一覧</param>
        internal static void ApplyEntryReorder(PaletteAssetBase paletteAsset, SerializedObject serializedObject, IReadOnlyList<string> previousEntryIds, IReadOnlyList<string> nextEntryIds) {
            if (paletteAsset == null || serializedObject == null) {
                return;
            }

            var undoGroup = BeginUndoGroup(UndoReorderEntry);
            try {
                serializedObject.ApplyModifiedProperties();
                paletteAsset.InvalidateEntryIndexCache();
                EditorUtility.SetDirty(paletteAsset);
                ReorderProfileValues(paletteAsset, previousEntryIds, nextEntryIds, UndoReorderEntry);
                AssetDatabase.SaveAssets();
            }
            finally {
                EndUndoGroup(undoGroup);
            }
        }

        /// <summary>
        /// ProfileAsset 名を組み立てる
        /// </summary>
        /// <param name="profileAssetType">ProfileAsset 型</param>
        /// <param name="profileId">ProfileId</param>
        /// <returns>ProfileAsset 名</returns>
        internal static string BuildProfileAssetAssetName(Type profileAssetType, string profileId) {
            if (profileAssetType == null) {
                throw new ArgumentNullException(nameof(profileAssetType));
            }

            var safeProfileId = SanitizeAssetFileName(profileId);
            return $"{profileAssetType.Name}_{safeProfileId}";
        }

        /// <summary>
        /// PaletteAsset 型に対応する ProfileAsset 型を取得する
        /// </summary>
        /// <param name="paletteAssetType">対象 PaletteAsset 型</param>
        /// <returns>対応する ProfileAsset 型。見つからない場合は null</returns>
        private static Type GetProfileAssetType(Type paletteAssetType) {
            if (paletteAssetType == null) {
                return null;
            }

            var attribute = Attribute.GetCustomAttribute(
                paletteAssetType,
                typeof(PaletteProfileAssetAttribute)) as PaletteProfileAssetAttribute;
            return attribute?.ProfileAssetType;
        }

        /// <summary>
        /// PaletteAsset に ProfileAsset を追加する内部処理
        /// </summary>
        /// <param name="paletteAsset">追加先 PaletteAsset</param>
        /// <param name="profileId">追加する ProfileId</param>
        /// <param name="setAsDefaultProfile">作成後に既定 Profile に設定するか</param>
        /// <param name="undoName">Undo 名</param>
        /// <param name="saveAssets">処理後に保存するか</param>
        /// <returns>作成した ProfileAsset</returns>
        private static PaletteProfileAssetBase AddProfileAssetInternal(PaletteAssetBase paletteAsset, string profileId, bool setAsDefaultProfile, string undoName, bool saveAssets) {
            if (paletteAsset == null) {
                throw new ArgumentNullException(nameof(paletteAsset));
            }

            if (string.IsNullOrEmpty(profileId)) {
                throw new ArgumentException("Profile ID must not be null or empty.", nameof(profileId));
            }

            var profileAssetType = GetProfileAssetType(paletteAsset);
            if (profileAssetType == null) {
                throw new InvalidOperationException($"Profile asset type is not defined on {paletteAsset.GetType().Name}.");
            }

            if (ContainsProfileId(paletteAsset, profileId)) {
                throw new InvalidOperationException($"ProfileId '{profileId}' already exists in {paletteAsset.GetType().Name}.");
            }

            var profileFolderPath = EnsureProfileAssetFolderPath(paletteAsset, undoName);
            EnsurePaletteAssetGuid(paletteAsset, undoName);

            var profileAsset = ScriptableObject.CreateInstance(profileAssetType) as PaletteProfileAssetBase;
            if (profileAsset == null) {
                throw new InvalidOperationException($"Failed to create {profileAssetType.Name}.");
            }

            profileAsset.name = BuildProfileAssetAssetName(profileAssetType, profileId);

            var serializedObject = new SerializedObject(profileAsset);
            serializedObject.FindProperty(ProfileIdPropertyName).stringValue = profileId;
            serializedObject.FindProperty(SortOrderPropertyName).intValue = GetNextProfileSortOrder(paletteAsset);
            serializedObject.FindProperty(PaletteGuidPropertyName).stringValue = paletteAsset.PaletteGuid;
            serializedObject.FindProperty(PaletteLocalFileIdPropertyName).longValue = paletteAsset.PaletteLocalFileId;
            SynchronizeProfileValuesArray(serializedObject.FindProperty(ValuesPropertyName), paletteAsset.Entries);
            serializedObject.ApplyModifiedPropertiesWithoutUndo();

            var assetPath = AssetDatabase.GenerateUniqueAssetPath($"{profileFolderPath}/{profileAsset.name}.asset");
            AssetDatabase.CreateAsset(profileAsset, assetPath);
            Undo.RegisterCreatedObjectUndo(profileAsset, undoName);
            EditorUtility.SetDirty(profileAsset);

            SynchronizePaletteAssetProfileReferences(paletteAsset, undoName, false);
            if (setAsDefaultProfile) {
                SetDefaultProfileIdInternal(paletteAsset, profileId, undoName, false);
            }

            if (saveAssets) {
                AssetDatabase.SaveAssets();
            }

            return profileAsset;
        }

        /// <summary>
        /// ProfileAsset を削除する内部処理
        /// </summary>
        /// <param name="profileAsset">削除対象 ProfileAsset</param>
        /// <param name="undoName">Undo 名</param>
        /// <param name="saveAssets">処理後に保存するか</param>
        /// <returns>削除した場合は true</returns>
        private static bool DeleteProfileAssetInternal(PaletteProfileAssetBase profileAsset, string undoName, bool saveAssets) {
            if (profileAsset == null) {
                return false;
            }

            PaletteAssetIdentityEditorUtility.TryGetPaletteAsset(profileAsset, out var paletteAsset);
            if (paletteAsset != null && paletteAsset.DefaultProfileId == profileAsset.ProfileId) {
                SetDefaultProfileIdInternal(paletteAsset, string.Empty, undoName, false);
            }

            PaletteEditorProfileContext.Instance.ClearCurrentProfileIfMatched(profileAsset);
            Undo.DestroyObjectImmediate(profileAsset);

            if (paletteAsset != null) {
                SynchronizePaletteAssetProfileReferences(paletteAsset, undoName, false);
            }

            if (saveAssets) {
                AssetDatabase.SaveAssets();
            }

            return true;
        }

        /// <summary>
        /// PaletteAsset の既定 ProfileId を設定する内部処理
        /// </summary>
        /// <param name="paletteAsset">設定対象 PaletteAsset</param>
        /// <param name="defaultProfileId">設定する ProfileId</param>
        /// <param name="undoName">Undo 名</param>
        /// <param name="saveAssets">処理後に保存するか</param>
        private static void SetDefaultProfileIdInternal(PaletteAssetBase paletteAsset, string defaultProfileId, string undoName, bool saveAssets) {
            if (paletteAsset == null) {
                return;
            }

            var serializedObject = new SerializedObject(paletteAsset);
            var defaultProfileIdProperty = serializedObject.FindProperty(DefaultProfileIdPropertyName);
            if (defaultProfileIdProperty == null) {
                return;
            }

            var nextProfileId = defaultProfileId ?? string.Empty;
            if (defaultProfileIdProperty.stringValue == nextProfileId) {
                return;
            }

            serializedObject.Update();
            Undo.RecordObject(paletteAsset, undoName);
            defaultProfileIdProperty.stringValue = nextProfileId;
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(paletteAsset);

            if (saveAssets) {
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// PaletteAssetStorage に PaletteAsset 参照を追加する
        /// </summary>
        /// <param name="paletteAssetStorage">追加先 Storage</param>
        /// <param name="paletteAsset">追加する PaletteAsset</param>
        /// <param name="undoName">Undo 名</param>
        private static void AddPaletteReference(PaletteAssetStorage paletteAssetStorage, PaletteAssetBase paletteAsset, string undoName) {
            var serializedObject = new SerializedObject(paletteAssetStorage);
            var paletteAssetsProperty = GetRequiredArrayProperty(serializedObject, PaletteAssetsPropertyName);
            if (ContainsObjectReference(paletteAssetsProperty, paletteAsset)) {
                return;
            }

            serializedObject.Update();
            Undo.RecordObject(paletteAssetStorage, undoName);
            var insertIndex = paletteAssetsProperty.arraySize;
            paletteAssetsProperty.InsertArrayElementAtIndex(insertIndex);
            paletteAssetsProperty.GetArrayElementAtIndex(insertIndex).objectReferenceValue = paletteAsset;
            serializedObject.ApplyModifiedProperties();
            paletteAssetStorage.InvalidatePaletteAssetIdentityCache();
        }

        /// <summary>
        /// PaletteAssetStorage から PaletteAsset 参照を削除する
        /// </summary>
        /// <param name="paletteAssetStorage">削除元 Storage</param>
        /// <param name="paletteAsset">削除する PaletteAsset</param>
        /// <param name="undoName">Undo 名</param>
        private static void RemovePaletteReference(PaletteAssetStorage paletteAssetStorage, PaletteAssetBase paletteAsset, string undoName) {
            var serializedObject = new SerializedObject(paletteAssetStorage);
            var paletteAssetsProperty = GetRequiredArrayProperty(serializedObject, PaletteAssetsPropertyName);
            serializedObject.Update();
            for (var i = 0; i < paletteAssetsProperty.arraySize; i++) {
                if (paletteAssetsProperty.GetArrayElementAtIndex(i).objectReferenceValue != paletteAsset) {
                    continue;
                }

                Undo.RecordObject(paletteAssetStorage, undoName);
                DeleteArrayElementAtIndex(paletteAssetsProperty, i);
                serializedObject.ApplyModifiedProperties();
                paletteAssetStorage.InvalidatePaletteAssetIdentityCache();
                return;
            }
        }

        /// <summary>
        /// SerializedProperty 配列が指定オブジェクト参照を含むか判定する
        /// </summary>
        /// <param name="arrayProperty">確認する配列 property</param>
        /// <param name="value">検索するオブジェクト参照</param>
        /// <returns>含む場合は true</returns>
        private static bool ContainsObjectReference(SerializedProperty arrayProperty, UnityEngine.Object value) {
            for (var i = 0; i < arrayProperty.arraySize; i++) {
                if (arrayProperty.GetArrayElementAtIndex(i).objectReferenceValue == value) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// PaletteAssetStorage が指定 PaletteAsset 型を含むか判定する
        /// </summary>
        /// <param name="paletteAssetStorage">確認対象 Storage</param>
        /// <param name="paletteAssetType">検索する PaletteAsset 型</param>
        /// <returns>含む場合は true</returns>
        private static bool ContainsPaletteAssetType(PaletteAssetStorage paletteAssetStorage, Type paletteAssetType) {
            for (var i = 0; i < paletteAssetStorage.PaletteAssets.Count; i++) {
                var paletteAsset = paletteAssetStorage.PaletteAssets[i];
                if (paletteAsset == null || paletteAsset.GetType() != paletteAssetType) {
                    continue;
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// PaletteAsset に指定 ProfileId の ProfileAsset が存在するか判定する
        /// </summary>
        /// <param name="paletteAsset">確認対象 PaletteAsset</param>
        /// <param name="profileId">検索する ProfileId</param>
        /// <returns>存在する場合は true</returns>
        private static bool ContainsProfileId(PaletteAssetBase paletteAsset, string profileId) {
            var profileAssets = GetProfileAssets(paletteAsset);
            for (var i = 0; i < profileAssets.Count; i++) {
                if (profileAssets[i] != null && profileAssets[i].ProfileId == profileId) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// PaletteAsset から EntryId に一致する Entry index を取得する
        /// </summary>
        /// <param name="paletteAsset">検索対象 PaletteAsset</param>
        /// <param name="entryId">検索する EntryId</param>
        /// <param name="entryIndex">取得できた Entry index</param>
        /// <returns>取得できた場合は true</returns>
        private static bool TryFindEntryIndex(PaletteAssetBase paletteAsset, string entryId, out int entryIndex) {
            for (var i = 0; i < paletteAsset.Entries.Count; i++) {
                var entry = paletteAsset.Entries[i];
                if (entry == null || entry.EntryId != entryId) {
                    continue;
                }

                entryIndex = i;
                return true;
            }

            entryIndex = -1;
            return false;
        }

        /// <summary>
        /// すべての ProfileAsset の値配列へ要素を挿入する
        /// </summary>
        /// <param name="paletteAsset">対象 PaletteAsset</param>
        /// <param name="insertIndex">挿入 index</param>
        /// <param name="undoName">Undo 名</param>
        private static void InsertProfileValues(PaletteAssetBase paletteAsset, int insertIndex, string undoName) {
            var profileAssets = GetProfileAssets(paletteAsset);
            for (var i = 0; i < profileAssets.Count; i++) {
                var serializedObject = new SerializedObject(profileAssets[i]);
                var valuesProperty = GetRequiredArrayProperty(serializedObject, ValuesPropertyName);
                serializedObject.Update();
                Undo.RecordObject(profileAssets[i], undoName);
                valuesProperty.InsertArrayElementAtIndex(insertIndex);
                ResetSerializedPropertyValue(valuesProperty.GetArrayElementAtIndex(insertIndex));
                serializedObject.ApplyModifiedProperties();
                profileAssets[i].InvalidateCache();
                EditorUtility.SetDirty(profileAssets[i]);
            }
        }

        /// <summary>
        /// すべての ProfileAsset の値配列から指定 index の要素を削除する
        /// </summary>
        /// <param name="paletteAsset">対象 PaletteAsset</param>
        /// <param name="deleteIndex">削除 index</param>
        /// <param name="undoName">Undo 名</param>
        private static void DeleteProfileValuesAt(PaletteAssetBase paletteAsset, int deleteIndex, string undoName) {
            var profileAssets = GetProfileAssets(paletteAsset);
            for (var i = 0; i < profileAssets.Count; i++) {
                var serializedObject = new SerializedObject(profileAssets[i]);
                var valuesProperty = GetRequiredArrayProperty(serializedObject, ValuesPropertyName);
                if (deleteIndex < 0 || deleteIndex >= valuesProperty.arraySize) {
                    SynchronizeProfileValues(paletteAsset);
                    return;
                }

                serializedObject.Update();
                Undo.RecordObject(profileAssets[i], undoName);
                DeleteArrayElementAtIndex(valuesProperty, deleteIndex);
                serializedObject.ApplyModifiedProperties();
                profileAssets[i].InvalidateCache();
                EditorUtility.SetDirty(profileAssets[i]);
            }
        }

        /// <summary>
        /// すべての ProfileAsset の値配列で指定要素を複製する
        /// </summary>
        /// <param name="paletteAsset">対象 PaletteAsset</param>
        /// <param name="sourceIndex">複製元 index</param>
        /// <param name="insertIndex">挿入 index</param>
        /// <param name="undoName">Undo 名</param>
        private static void DuplicateProfileValuesAt(PaletteAssetBase paletteAsset, int sourceIndex, int insertIndex, string undoName) {
            var profileAssets = GetProfileAssets(paletteAsset);
            for (var i = 0; i < profileAssets.Count; i++) {
                var serializedObject = new SerializedObject(profileAssets[i]);
                var valuesProperty = GetRequiredArrayProperty(serializedObject, ValuesPropertyName);
                if (sourceIndex < 0 || sourceIndex >= valuesProperty.arraySize) {
                    SynchronizeProfileValues(paletteAsset);
                    return;
                }

                serializedObject.Update();
                Undo.RecordObject(profileAssets[i], undoName);
                valuesProperty.InsertArrayElementAtIndex(insertIndex);
                CopySerializedPropertyValue(
                    valuesProperty.GetArrayElementAtIndex(sourceIndex),
                    valuesProperty.GetArrayElementAtIndex(insertIndex));
                serializedObject.ApplyModifiedProperties();
                profileAssets[i].InvalidateCache();
                EditorUtility.SetDirty(profileAssets[i]);
            }
        }

        /// <summary>
        /// EntryId の並び替えに合わせてすべての ProfileAsset の値配列を並び替える
        /// </summary>
        /// <param name="paletteAsset">対象 PaletteAsset</param>
        /// <param name="previousEntryIds">並び替え前 EntryId 一覧</param>
        /// <param name="nextEntryIds">並び替え後 EntryId 一覧</param>
        /// <param name="undoName">Undo 名</param>
        private static void ReorderProfileValues(PaletteAssetBase paletteAsset, IReadOnlyList<string> previousEntryIds, IReadOnlyList<string> nextEntryIds, string undoName) {
            if (paletteAsset == null ||
                previousEntryIds == null ||
                nextEntryIds == null ||
                previousEntryIds.Count != nextEntryIds.Count) {
                SynchronizeProfileValues(paletteAsset);
                return;
            }

            var previousIndexByEntryId = new Dictionary<string, int>(previousEntryIds.Count, StringComparer.Ordinal);
            for (var i = 0; i < previousEntryIds.Count; i++) {
                if (string.IsNullOrEmpty(previousEntryIds[i]) || previousIndexByEntryId.ContainsKey(previousEntryIds[i])) {
                    SynchronizeProfileValues(paletteAsset);
                    return;
                }

                previousIndexByEntryId.Add(previousEntryIds[i], i);
            }

            var reorderedIndices = new int[nextEntryIds.Count];
            for (var i = 0; i < nextEntryIds.Count; i++) {
                if (!previousIndexByEntryId.TryGetValue(nextEntryIds[i], out reorderedIndices[i])) {
                    SynchronizeProfileValues(paletteAsset);
                    return;
                }
            }

            var profileAssets = GetProfileAssets(paletteAsset);
            for (var i = 0; i < profileAssets.Count; i++) {
                var serializedObject = new SerializedObject(profileAssets[i]);
                var valuesProperty = GetRequiredArrayProperty(serializedObject, ValuesPropertyName);
                if (valuesProperty.arraySize != previousEntryIds.Count) {
                    SynchronizeProfileValues(paletteAsset);
                    return;
                }

                serializedObject.Update();
                Undo.RecordObject(profileAssets[i], undoName);
                ReorderProfileValuesArray(valuesProperty, reorderedIndices);
                serializedObject.ApplyModifiedProperties();
                profileAssets[i].InvalidateCache();
                EditorUtility.SetDirty(profileAssets[i]);
            }
        }

        /// <summary>
        /// Profile 値配列を指定された元 index 順に並び替える
        /// </summary>
        /// <param name="valuesProperty">並び替え対象の値配列 property</param>
        /// <param name="sourceIndicesByDestinationIndex">並び替え後 index ごとの元 index 一覧</param>
        private static void ReorderProfileValuesArray(SerializedProperty valuesProperty, IReadOnlyList<int> sourceIndicesByDestinationIndex) {
            var originalSize = valuesProperty.arraySize;
            for (var i = 0; i < originalSize; i++) {
                valuesProperty.InsertArrayElementAtIndex(valuesProperty.arraySize);
            }

            var backupStartIndex = originalSize;
            for (var i = 0; i < originalSize; i++) {
                var sourceProperty = valuesProperty.GetArrayElementAtIndex(i);
                var backupProperty = valuesProperty.GetArrayElementAtIndex(backupStartIndex + i);
                CopySerializedPropertyValue(sourceProperty, backupProperty);
            }

            for (var i = 0; i < sourceIndicesByDestinationIndex.Count; i++) {
                var sourceProperty = valuesProperty.GetArrayElementAtIndex(backupStartIndex + sourceIndicesByDestinationIndex[i]);
                var destinationProperty = valuesProperty.GetArrayElementAtIndex(i);
                CopySerializedPropertyValue(sourceProperty, destinationProperty);
            }

            while (valuesProperty.arraySize > originalSize) {
                DeleteArrayElementAtIndex(valuesProperty, valuesProperty.arraySize - 1);
            }
        }

        /// <summary>
        /// Profile 値配列と Entry 一覧の要素数が一致しているか判定する
        /// </summary>
        /// <param name="valuesProperty">確認する値配列 property</param>
        /// <param name="entries">基準にする Entry 一覧</param>
        /// <returns>同期済みの場合は true</returns>
        private static bool IsProfileValuesArraySynchronized(SerializedProperty valuesProperty, IReadOnlyList<PaletteEntry> entries) {
            return valuesProperty != null && entries != null && valuesProperty.arraySize == entries.Count;
        }

        /// <summary>
        /// Profile 値配列の要素数を Entry 一覧に合わせる
        /// </summary>
        /// <param name="valuesProperty">同期対象の値配列 property</param>
        /// <param name="entries">基準にする Entry 一覧</param>
        private static void SynchronizeProfileValuesArray(SerializedProperty valuesProperty, IReadOnlyList<PaletteEntry> entries) {
            while (valuesProperty.arraySize < entries.Count) {
                var insertIndex = valuesProperty.arraySize;
                valuesProperty.InsertArrayElementAtIndex(insertIndex);
                ResetSerializedPropertyValue(valuesProperty.GetArrayElementAtIndex(insertIndex));
            }

            while (valuesProperty.arraySize > entries.Count) {
                DeleteArrayElementAtIndex(valuesProperty, valuesProperty.arraySize - 1);
            }
        }

        /// <summary>
        /// SerializedProperty の値を別の SerializedProperty へコピーする
        /// </summary>
        /// <param name="sourceProperty">コピー元 property</param>
        /// <param name="destinationProperty">コピー先 property</param>
        private static void CopySerializedPropertyValue(SerializedProperty sourceProperty, SerializedProperty destinationProperty) {
            if (sourceProperty == null || destinationProperty == null) {
                return;
            }

            if (sourceProperty.isArray && sourceProperty.propertyType != SerializedPropertyType.String) {
                destinationProperty.arraySize = sourceProperty.arraySize;
                for (var i = 0; i < sourceProperty.arraySize; i++) {
                    CopySerializedPropertyValue(sourceProperty.GetArrayElementAtIndex(i), destinationProperty.GetArrayElementAtIndex(i));
                }

                return;
            }

            switch (sourceProperty.propertyType) {
                case SerializedPropertyType.Integer:
                    destinationProperty.intValue = sourceProperty.intValue;
                    return;
                case SerializedPropertyType.Boolean:
                    destinationProperty.boolValue = sourceProperty.boolValue;
                    return;
                case SerializedPropertyType.Float:
                    destinationProperty.floatValue = sourceProperty.floatValue;
                    return;
                case SerializedPropertyType.String:
                    destinationProperty.stringValue = sourceProperty.stringValue;
                    return;
                case SerializedPropertyType.Color:
                    destinationProperty.colorValue = sourceProperty.colorValue;
                    return;
                case SerializedPropertyType.ObjectReference:
                    destinationProperty.objectReferenceValue = sourceProperty.objectReferenceValue;
                    return;
                case SerializedPropertyType.LayerMask:
                    destinationProperty.intValue = sourceProperty.intValue;
                    return;
                case SerializedPropertyType.Enum:
                    destinationProperty.enumValueIndex = sourceProperty.enumValueIndex;
                    return;
                case SerializedPropertyType.Vector2:
                    destinationProperty.vector2Value = sourceProperty.vector2Value;
                    return;
                case SerializedPropertyType.Vector3:
                    destinationProperty.vector3Value = sourceProperty.vector3Value;
                    return;
                case SerializedPropertyType.Vector4:
                    destinationProperty.vector4Value = sourceProperty.vector4Value;
                    return;
                case SerializedPropertyType.Rect:
                    destinationProperty.rectValue = sourceProperty.rectValue;
                    return;
                case SerializedPropertyType.ArraySize:
                    destinationProperty.intValue = sourceProperty.intValue;
                    return;
                case SerializedPropertyType.Character:
                    destinationProperty.intValue = sourceProperty.intValue;
                    return;
                case SerializedPropertyType.AnimationCurve:
                    destinationProperty.animationCurveValue = sourceProperty.animationCurveValue;
                    return;
                case SerializedPropertyType.Bounds:
                    destinationProperty.boundsValue = sourceProperty.boundsValue;
                    return;
                case SerializedPropertyType.Gradient:
                    destinationProperty.gradientValue = sourceProperty.gradientValue;
                    return;
                case SerializedPropertyType.Quaternion:
                    destinationProperty.quaternionValue = sourceProperty.quaternionValue;
                    return;
                case SerializedPropertyType.ExposedReference:
                    destinationProperty.exposedReferenceValue = sourceProperty.exposedReferenceValue;
                    return;
                case SerializedPropertyType.FixedBufferSize:
                    destinationProperty.intValue = sourceProperty.intValue;
                    return;
                case SerializedPropertyType.Vector2Int:
                    destinationProperty.vector2IntValue = sourceProperty.vector2IntValue;
                    return;
                case SerializedPropertyType.Vector3Int:
                    destinationProperty.vector3IntValue = sourceProperty.vector3IntValue;
                    return;
                case SerializedPropertyType.RectInt:
                    destinationProperty.rectIntValue = sourceProperty.rectIntValue;
                    return;
                case SerializedPropertyType.BoundsInt:
                    destinationProperty.boundsIntValue = sourceProperty.boundsIntValue;
                    return;
                case SerializedPropertyType.ManagedReference:
                    destinationProperty.managedReferenceValue = sourceProperty.managedReferenceValue;
                    return;
                case SerializedPropertyType.Hash128:
                    destinationProperty.hash128Value = sourceProperty.hash128Value;
                    return;
                case SerializedPropertyType.Generic:
                    CopyGenericPropertyValue(sourceProperty, destinationProperty);
                    return;
                default:
                    return;
            }
        }

        /// <summary>
        /// Generic 型 SerializedProperty の子要素をコピーする
        /// </summary>
        /// <param name="sourceProperty">コピー元 property</param>
        /// <param name="destinationProperty">コピー先 property</param>
        private static void CopyGenericPropertyValue(SerializedProperty sourceProperty, SerializedProperty destinationProperty) {
            var sourceIterator = sourceProperty.Copy();
            var sourceEndProperty = sourceIterator.GetEndProperty();
            var enterChildren = true;
            while (sourceIterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(sourceIterator, sourceEndProperty)) {
                enterChildren = false;

                var relativePropertyPath = sourceIterator.propertyPath.Substring(sourceProperty.propertyPath.Length + 1);
                var destinationChildProperty = destinationProperty.FindPropertyRelative(relativePropertyPath);
                if (destinationChildProperty == null) {
                    continue;
                }

                CopySerializedPropertyValue(sourceIterator, destinationChildProperty);
            }
        }

        /// <summary>
        /// SerializedProperty の値を既定値に戻す
        /// </summary>
        /// <param name="property">リセット対象 property</param>
        private static void ResetSerializedPropertyValue(SerializedProperty property) {
            if (property == null) {
                return;
            }

            if (property.isArray && property.propertyType != SerializedPropertyType.String) {
                property.arraySize = 0;
                return;
            }

            switch (property.propertyType) {
                case SerializedPropertyType.Integer:
                    property.intValue = 0;
                    return;
                case SerializedPropertyType.Boolean:
                    property.boolValue = false;
                    return;
                case SerializedPropertyType.Float:
                    property.floatValue = 0f;
                    return;
                case SerializedPropertyType.String:
                    property.stringValue = string.Empty;
                    return;
                case SerializedPropertyType.Color:
                    property.colorValue = default;
                    return;
                case SerializedPropertyType.ObjectReference:
                    property.objectReferenceValue = null;
                    return;
                case SerializedPropertyType.LayerMask:
                    property.intValue = 0;
                    return;
                case SerializedPropertyType.Enum:
                    property.enumValueIndex = 0;
                    return;
                case SerializedPropertyType.Vector2:
                    property.vector2Value = default;
                    return;
                case SerializedPropertyType.Vector3:
                    property.vector3Value = default;
                    return;
                case SerializedPropertyType.Vector4:
                    property.vector4Value = default;
                    return;
                case SerializedPropertyType.Rect:
                    property.rectValue = default;
                    return;
                case SerializedPropertyType.ArraySize:
                    property.intValue = 0;
                    return;
                case SerializedPropertyType.Character:
                    property.intValue = 0;
                    return;
                case SerializedPropertyType.AnimationCurve:
                    property.animationCurveValue = new AnimationCurve();
                    return;
                case SerializedPropertyType.Bounds:
                    property.boundsValue = default;
                    return;
                case SerializedPropertyType.Quaternion:
                    property.quaternionValue = default;
                    return;
                case SerializedPropertyType.ExposedReference:
                    property.exposedReferenceValue = null;
                    return;
                case SerializedPropertyType.FixedBufferSize:
                    property.intValue = 0;
                    return;
                case SerializedPropertyType.Vector2Int:
                    property.vector2IntValue = default;
                    return;
                case SerializedPropertyType.Vector3Int:
                    property.vector3IntValue = default;
                    return;
                case SerializedPropertyType.RectInt:
                    property.rectIntValue = default;
                    return;
                case SerializedPropertyType.BoundsInt:
                    property.boundsIntValue = default;
                    return;
                case SerializedPropertyType.ManagedReference:
                    property.managedReferenceValue = null;
                    return;
                case SerializedPropertyType.Hash128:
                    property.hash128Value = default;
                    return;
                case SerializedPropertyType.Generic:
                    ResetGenericPropertyValue(property);
                    return;
                default:
                    return;
            }
        }

        /// <summary>
        /// Generic 型 SerializedProperty の子要素を既定値に戻す
        /// </summary>
        /// <param name="property">リセット対象 property</param>
        private static void ResetGenericPropertyValue(SerializedProperty property) {
            var iterator = property.Copy();
            var endProperty = iterator.GetEndProperty();
            var enterChildren = true;
            while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, endProperty)) {
                enterChildren = false;

                var relativePropertyPath = iterator.propertyPath.Substring(property.propertyPath.Length + 1);
                var childProperty = property.FindPropertyRelative(relativePropertyPath);
                if (childProperty == null) {
                    continue;
                }

                ResetSerializedPropertyValue(childProperty);
            }
        }

        /// <summary>
        /// SerializedProperty 配列から指定 index の要素を確実に削除する
        /// </summary>
        /// <param name="arrayProperty">削除対象の配列 property</param>
        /// <param name="index">削除 index</param>
        private static void DeleteArrayElementAtIndex(SerializedProperty arrayProperty, int index) {
            var previousSize = arrayProperty.arraySize;
            arrayProperty.DeleteArrayElementAtIndex(index);
            if (arrayProperty.arraySize == previousSize && index < arrayProperty.arraySize) {
                arrayProperty.DeleteArrayElementAtIndex(index);
            }
        }

        /// <summary>
        /// SerializedObject から必須の配列 property を取得する
        /// </summary>
        /// <param name="serializedObject">検索対象 SerializedObject</param>
        /// <param name="propertyName">取得する property 名</param>
        /// <returns>取得した配列 property</returns>
        private static SerializedProperty GetRequiredArrayProperty(SerializedObject serializedObject, string propertyName) {
            var property = serializedObject.FindProperty(propertyName);
            if (property == null || !property.isArray) {
                throw new InvalidOperationException($"Serialized property '{propertyName}' was not found or was not an array.");
            }

            return property;
        }

        /// <summary>
        /// PaletteAsset の識別子を保証する
        /// </summary>
        /// <param name="paletteAsset">対象 PaletteAsset</param>
        /// <param name="undoName">Undo 名</param>
        private static void EnsurePaletteAssetGuid(PaletteAssetBase paletteAsset, string undoName) {
            Undo.RecordObject(paletteAsset, undoName);
            PaletteAssetIdentityEditorUtility.EnsurePaletteAssetGuid(paletteAsset);
        }

        /// <summary>
        /// PaletteAsset の Profile 参照情報を同期する
        /// </summary>
        /// <param name="paletteAsset">同期対象 PaletteAsset</param>
        /// <param name="undoName">Undo 名</param>
        /// <param name="saveAssets">処理後に保存するか</param>
        private static void SynchronizePaletteAssetProfileReferences(PaletteAssetBase paletteAsset, string undoName, bool saveAssets) {
            Undo.RecordObject(paletteAsset, undoName);
            PaletteProfileReferenceEditorUtility.SynchronizePaletteAssetProfileReferences(paletteAsset, saveAssets, false);
        }

        /// <summary>
        /// ProfileAsset 保存先フォルダのパスを保証する
        /// </summary>
        /// <param name="paletteAsset">基準にする PaletteAsset</param>
        /// <param name="undoName">Undo 名</param>
        /// <returns>ProfileAsset 保存先フォルダパス</returns>
        private static string EnsureProfileAssetFolderPath(PaletteAssetBase paletteAsset, string undoName) {
            var paletteAssetPath = AssetDatabase.GetAssetPath(paletteAsset);
            if (string.IsNullOrEmpty(paletteAssetPath)) {
                throw new InvalidOperationException("PaletteAsset must be saved before adding a profile.");
            }

            var paletteFolderPath = Path.GetDirectoryName(paletteAssetPath)?.Replace("\\", "/");
            if (string.IsNullOrEmpty(paletteFolderPath)) {
                throw new InvalidOperationException($"Could not resolve folder for '{paletteAssetPath}'.");
            }

            var profileFolderPath = $"{paletteFolderPath}/{ProfileFolderName}";
            if (AssetDatabase.IsValidFolder(profileFolderPath)) {
                return profileFolderPath;
            }

            var folderGuid = AssetDatabase.CreateFolder(paletteFolderPath, ProfileFolderName);
            var createdFolderPath = AssetDatabase.GUIDToAssetPath(folderGuid);
            var createdFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(createdFolderPath);
            if (createdFolder != null) {
                Undo.RegisterCreatedObjectUndo(createdFolder, undoName);
            }

            return profileFolderPath;
        }

        /// <summary>
        /// 次に追加する ProfileAsset の SortOrder を取得する
        /// </summary>
        /// <param name="paletteAsset">対象 PaletteAsset</param>
        /// <returns>次の SortOrder</returns>
        private static int GetNextProfileSortOrder(PaletteAssetBase paletteAsset) {
            var profileAssets = GetProfileAssets(paletteAsset);
            if (profileAssets.Count == 0) {
                return 0;
            }

            var maxSortOrder = -1;
            for (var i = 0; i < profileAssets.Count; i++) {
                maxSortOrder = Mathf.Max(maxSortOrder, profileAssets[i] != null ? profileAssets[i].SortOrder : int.MaxValue);
            }

            return maxSortOrder + 1;
        }

        /// <summary>
        /// ProfileAsset を SortOrder と ProfileId で比較する
        /// </summary>
        /// <param name="left">左側の ProfileAsset</param>
        /// <param name="right">右側の ProfileAsset</param>
        /// <returns>比較結果</returns>
        private static int CompareProfileAsset(PaletteProfileAssetBase left, PaletteProfileAssetBase right) {
            var leftSortOrder = left != null ? left.SortOrder : int.MaxValue;
            var rightSortOrder = right != null ? right.SortOrder : int.MaxValue;
            var compareSortOrder = leftSortOrder.CompareTo(rightSortOrder);
            if (compareSortOrder != 0) {
                return compareSortOrder;
            }

            var leftProfileId = left != null ? left.ProfileId : string.Empty;
            var rightProfileId = right != null ? right.ProfileId : string.Empty;
            return string.Compare(leftProfileId, rightProfileId, StringComparison.Ordinal);
        }

        /// <summary>
        /// アセットファイル名として使えない文字を置換する
        /// </summary>
        /// <param name="fileName">変換対象のファイル名</param>
        /// <returns>安全なファイル名</returns>
        private static string SanitizeAssetFileName(string fileName) {
            if (string.IsNullOrEmpty(fileName)) {
                return string.Empty;
            }

            var sanitizedFileName = fileName;
            var invalidFileNameChars = Path.GetInvalidFileNameChars();
            for (var i = 0; i < invalidFileNameChars.Length; i++) {
                sanitizedFileName = sanitizedFileName.Replace(invalidFileNameChars[i], '_');
            }

            return sanitizedFileName;
        }

        /// <summary>
        /// Undo グループを開始する
        /// </summary>
        /// <param name="undoName">Undo 名</param>
        /// <returns>開始前の Undo グループ ID</returns>
        private static int BeginUndoGroup(string undoName) {
            var undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(undoName);
            return undoGroup;
        }

        /// <summary>
        /// Undo グループを終了する
        /// </summary>
        /// <param name="undoGroup">終了する Undo グループ ID</param>
        private static void EndUndoGroup(int undoGroup) {
            Undo.CollapseUndoOperations(undoGroup);
        }
    }
}
