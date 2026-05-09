using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityGenericPalette;

/// <summary>
/// サンプルクラス
/// </summary>
public class Sample : MonoBehaviour {
    [Serializable]
    private sealed class ThemaInfo {
        public string ProfileId;
        public Button Button;
    }

    [Serializable]
    private sealed class TextStyleInfo {
        public string ProfileId;
        public Button Button;
    }

    [SerializeField, Tooltip("テーマ情報リスト")]
    private ThemaInfo[] _themeInfos;
    
    [SerializeField, Tooltip("テキストスタイル情報リスト")]
    private TextStyleInfo[] _textStyleInfos;

    /// <summary>
    /// 開始処理
    /// </summary>
    private IEnumerator Start() {
        yield return PaletteEngine.InitializeAsync(new GuidBaseAddressablesLoader()).ToCoroutine();
        LogCurrentPaletteValues("Initialized");
    }

    /// <summary>
    /// アクティブ時処理
    /// </summary>
    private void OnEnable() {
        for (var i = 0; i < _themeInfos.Length; i++) {
            var info = _themeInfos[i];
            if (info.Button == null) {
                continue;
            }

            var id = info.ProfileId;
            info.Button.onClick.AddListener(() => {
                ChangeColorProfileAsync(id).Forget();
            });
        }

        for (var i = 0; i < _textStyleInfos.Length; i++) {
            var info = _textStyleInfos[i];
            if (info.Button == null) {
                continue;
            }
            
            var id = info.ProfileId;
            info.Button.onClick.AddListener(() => {
                ChangeTextStyleProfileAsync(id).Forget();
            });
        }
    }

    /// <summary>
    /// 非アクティブ時処理
    /// </summary>
    private void OnDisable() {
        for (var i = 0; i < _themeInfos.Length; i++) {
            var info = _themeInfos[i];
            if (info.Button == null) {
                continue;
            }

            info.Button.onClick.RemoveAllListeners();
        }

        for (var i = 0; i < _textStyleInfos.Length; i++) {
            var info = _textStyleInfos[i];
            if (info.Button == null) {
                continue;
            }
            
            info.Button.onClick.RemoveAllListeners();
        }
    }

    /// <summary>
    /// Color Profile を切り替えて現在値をログ出力する
    /// </summary>
    /// <param name="profileId">切り替え先の ProfileId</param>
    private async UniTask ChangeColorProfileAsync(string profileId) {
        await PaletteEngine.ChangeProfileAsync<ColorPaletteProfileAsset>(profileId);
        LogCurrentPaletteValues($"Color Profile Changed: {profileId}");
    }

    /// <summary>
    /// TextStyle Profile を切り替えて現在値をログ出力する
    /// </summary>
    /// <param name="profileId">切り替え先の ProfileId</param>
    private async UniTask ChangeTextStyleProfileAsync(string profileId) {
        await PaletteEngine.ChangeProfileAsync<TextStylePaletteProfileAsset>(profileId);
        LogCurrentPaletteValues($"TextStyle Profile Changed: {profileId}");
    }

    /// <summary>
    /// 現在の Palette 値取得結果をログ出力する
    /// </summary>
    /// <param name="label">ログ識別用ラベル</param>
    private static void LogCurrentPaletteValues(string label) {
        if (PaletteEngine.TryGetCurrentProfileId<ColorPaletteProfileAsset>(out var colorProfileId) &&
            PaletteEngine.TryGetCurrentValue<ColorPaletteAsset, ColorPaletteProfileAsset, Color>("Main01", out var mainColor)) {
            Debug.Log($"[Palette Sample] {label} / Color Profile: {colorProfileId}, Main01: {mainColor}");
        }
        else {
            Debug.LogWarning($"[Palette Sample] {label} / Failed to get Color value for Main01.");
        }

        if (PaletteEngine.TryGetCurrentProfileId<TextStylePaletteProfileAsset>(out var textStyleProfileId) &&
            PaletteEngine.TryGetCurrentValue<TextStylePaletteAsset, TextStylePaletteProfileAsset, TextStylePaletteValue>("Content01", out var textStyle)) {
            Debug.Log($"[Palette Sample] {label} / TextStyle Profile: {textStyleProfileId}, Content01 FontSize: {textStyle.FontSize}");
        }
        else {
            Debug.LogWarning($"[Palette Sample] {label} / Failed to get TextStyle value for Content01.");
        }
    }
}
