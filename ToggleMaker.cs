using UnityEngine;
using UnityEditor;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Linq;
using System.Collections.Generic;
using static ToggleMakerClass;

public class ToggleMaker
{
    private string GetSavePath(GameObject targetObject)
    {
        // Prefabの元ファイルのパスを取得
        string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
            targetObject
        );

        // PrefabでなければAsset自体のパスを取得
        if (string.IsNullOrEmpty(path))
        {
            path = AssetDatabase.GetAssetPath(targetObject);
        }

        // パスが取得できなかった場合
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError("保存先のファイルが見つかりません");
            return null;
        }

        // ファイル名を除いてフォルダパスだけ取得
        return System.IO.Path.GetDirectoryName(path);
    }
    public void CreateClip(
        ToggleItem    item,
        GameObject    targetObject,
        bool          state
    )
    {
        AnimationClip clip = new AnimationClip();
        clip.name = item.name;
        clip.frameRate = 60f;

        int KeyVal = 0;

        if (state)
        {
            KeyVal = item.onSlider;
        }
        else
        {
            KeyVal = item.offSlider;
        }

        // シェイプキー名を取得
        string shapeKeyName =
        item.targetMesh.sharedMesh.GetBlendShapeName(
            item.selectedShapeKey
        );

        // アニメーションカーブを作成
        AnimationCurve curve = new AnimationCurve();

        // 1フレーム目に値を記録
        curve.AddKey(0f, item.onSlider);

        // 対象のSkinnedMeshRendererへのパス
        string path = AnimationUtility.CalculateTransformPath(
            item.targetMesh.transform,
            item.targetMesh.transform.root
        );

        // BlendShapeのプロパティ名
        string propertyName =
            "blendShape." + shapeKeyName;

        EditorCurveBinding binding =
            EditorCurveBinding.FloatCurve(
                path,
                typeof(SkinnedMeshRenderer),
                propertyName
            );

        AnimationUtility.SetEditorCurve(
            clip,
            binding,
            curve
        );

        string folderPath = GetSavePath(targetObject);

        if (folderPath == null)
            return;

        // 新しく作るフォルダ名
        string newFolderPath = folderPath + "/ToggleAnimations";

        // フォルダが存在しなければ作成
        if (!AssetDatabase.IsValidFolder(newFolderPath))
        {
            AssetDatabase.CreateFolder(
                folderPath,
                "ToggleAnimations"
            );
        }

        // 保存先
        string savePath = newFolderPath + "/" + item.name + ".anim";

        // 同名ファイル対策
        savePath = AssetDatabase.GenerateUniqueAssetPath(savePath);

        AssetDatabase.CreateAsset(clip, savePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
    // GUIから渡された値を処理する関数
    public void Process(AvatarData data)
    {
        List<ToggleItem> toggleItems = data.toggleItems;

        foreach (ToggleItem item in toggleItems)
        {
            if (item.isGroup){

            }
            else
            {
                CreateClip(item, data.targetObject,true);
            }
        }
    }
}
