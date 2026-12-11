using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Linq;
using System.Collections.Generic;
using ToggleMakerClass;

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
    public AnimationClip CreateClip(
        ToggleItem    item,
        GameObject    targetObject,
        bool          state
    )
    {
        AnimationClip clip = new AnimationClip();
        clip.name = item.name;
        clip.frameRate = 60f;

        int KeyVal = 0;
        string OnOrOff;

        if (state)
        {
            KeyVal = item.onSlider;
            OnOrOff = "_On";
        }
        else
        {
            KeyVal = item.offSlider;
            OnOrOff = "_Off";
        }


        string shapeKeyName =
        item.targetMesh.sharedMesh.GetBlendShapeName(
            item.selectedShapeKey
        );

        AnimationCurve curve = new AnimationCurve();

        curve.AddKey(0f, item.onSlider);

        string path = AnimationUtility.CalculateTransformPath(
            item.targetMesh.transform,
            item.targetMesh.transform.root
        );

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
            return null;


        string newFolderPath = folderPath + "/ToggleAnimations";
        if (!AssetDatabase.IsValidFolder(newFolderPath))
        {
            AssetDatabase.CreateFolder(
                folderPath,
                "ToggleAnimations"
            );
        }

        string savePath = newFolderPath + "/" + item.name + OnOrOff + ".anim";

        savePath = AssetDatabase.GenerateUniqueAssetPath(savePath);

        AssetDatabase.CreateAsset(clip, savePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return clip;
    }



    public void AddAnimationToFX(
        AvatarData data,
        AnimationClip clip,
        string LayerName
    )
    {
        AnimatorController controller = data.fxLayer;

        if (controller == null || clip == null)
        {
            Debug.LogError("FX Controller または AnimationClip が見つかりません");
            return;
        }

        // 既存Layerを検索
        AnimatorControllerLayer[] controllerLayers = controller.layers;

        int layerIndex = System.Array.FindIndex(
            controllerLayers,
            layer => layer.name == LayerName
        );

        AnimatorControllerLayer targetLayer;

        if (layerIndex < 0)
        {
            // Layerが存在しない場合、新規作成
            controller.AddLayer(LayerName);

            controllerLayers = controller.layers;
            layerIndex = controllerLayers.Length - 1;
        }

        // 対象Layerを取得
        targetLayer = controllerLayers[layerIndex];

        // Weightを1に設定
        targetLayer.defaultWeight = 1f;

        // StateMachineを取得
        AnimatorStateMachine stateMachine =
            targetLayer.stateMachine;

        // 同名Stateを検索
        AnimatorState state = stateMachine.states
            .Select(s => s.state)
            .FirstOrDefault(s => s.name == clip.name);

        // Stateがなければ作成
        if (state == null)
        {
            state = stateMachine.AddState(clip.name);
        }

        // AnimationClipを割り当て
        state.motion = clip;
        state.writeDefaultValues = false;

        // デフォルトStateに設定
        stateMachine.defaultState = state;

        // Layerの変更を反映
        controllerLayers[layerIndex] = targetLayer;
        controller.layers = controllerLayers;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    public string ConvertParameterName(string input)
    {
        string[] words = input.Split(
            new char[] { ' ' },
            System.StringSplitOptions.RemoveEmptyEntries
        );

        for (int i = 1; i < words.Length; i++)
        {
            words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1);
        }

        return string.Join("", words);
    }

    public string connectAnim(
        AvatarData data,
        string LayerName,
        string offName,
        string onName
    )
    {
        AnimatorController controller = data.fxLayer;

        AnimatorControllerLayer targetLayer =
            controller.layers.FirstOrDefault(
                layer => layer.name == LayerName
            );

        if (targetLayer == null)
        {
            Debug.LogError("Layerが見つかりません");
            return null;
        }

        AnimatorStateMachine stateMachine =
            targetLayer.stateMachine;

        // OffAnimとOnAnimのStateを取得
        AnimatorState offState = stateMachine.states
            .Select(s => s.state)
            .FirstOrDefault(s => s.motion != null && s.motion.name == offName);

        AnimatorState onState = stateMachine.states
            .Select(s => s.state)
            .FirstOrDefault(s => s.motion != null && s.motion.name == onName);

        if (offState == null || onState == null)
        {
            Debug.LogError("OffAnim または OnAnim が見つかりません");
            return null;
        }

        string ParamName = ConvertParameterName(LayerName);

        // Bool Parameterが存在するか確認
        bool parameterExists = controller.parameters.Any(
            p => p.name == ParamName
        );

        // 存在しなければ追加
        if (!parameterExists)
        {
            controller.AddParameter(
                ParamName,
                AnimatorControllerParameterType.Bool
            );
        }

        // Off → On
        AnimatorStateTransition onTransition =
            offState.AddTransition(onState);

        onTransition.hasExitTime = false;
        onTransition.duration = 0f;

        onTransition.AddCondition(
            AnimatorConditionMode.If,
            0,
            ParamName
        );

        // On → Off
        AnimatorStateTransition offTransition =
            onState.AddTransition(offState);

        offTransition.hasExitTime = false;
        offTransition.duration = 0f;

        offTransition.AddCondition(
            AnimatorConditionMode.IfNot,
            0,
            ParamName
        );

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        return ParamName;
    }

    public void Process(AvatarData data)
    {
        List<ToggleItem> toggleItems = data.toggleItems;

        foreach (ToggleItem item in toggleItems)
        {
            if (item.isGroup){

            }
            else
            {
                AnimationClip OnAnim = CreateClip(item, data.targetObject,true);
                AnimationClip OffAnim = CreateClip(item, data.targetObject,false);

                AddAnimationToFX(data, OnAnim, item.name);
                AddAnimationToFX(data, OffAnim, item.name);

                string ParamName = connectAnim(data, item.name, OffAnim.name, OnAnim.name);
            }
        }
    }
}


