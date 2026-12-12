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

    public void SaveAssetOnAvatarFolder<T>(
        string      name,
        T           asset,
        GameObject  targetObject,
        string      NewFolderName,
        string      FileFormat 
    ) where T : UnityEngine.Object
    {
        string folderPath = GetSavePath(targetObject);

        if (folderPath == null) 
            return;

        string newFolderPath = folderPath + "/" + NewFolderName;
        if (!AssetDatabase.IsValidFolder(newFolderPath))
        {
            AssetDatabase.CreateFolder(
                folderPath,
                NewFolderName
            );
        }

        string savePath = newFolderPath + "/" + name + FileFormat;

        savePath = AssetDatabase.GenerateUniqueAssetPath(savePath);

        AssetDatabase.CreateAsset(asset, savePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public string GetPropertyName(
        ToggleItem item
    )
    {
        string shapeKeyName =
        item.targetMesh.sharedMesh.GetBlendShapeName(
            item.selectedShapeKey
        );

        string propertyName =
            "blendShape." + shapeKeyName;

        return propertyName;
    }

    public AnimationClip CreateClip(
        ToggleItem    item,
        GameObject    targetObject,
        bool          state
    )
    {
        AnimationClip   clip            = new AnimationClip();
        clip.name                       = item.name;
        clip.frameRate                  = 60f;

        string          propertyName    = GetPropertyName(item);
        AnimationCurve  curve           = new AnimationCurve();

        int     KeyVal      = 0;
        string  OnOrOff;

        if (state)
        {
            KeyVal  = item.onSlider;
            OnOrOff = "_On";
        }
        else
        {
            KeyVal  = item.offSlider;
            OnOrOff = "_Off";
        }  

        curve.AddKey(0f, KeyVal);

        string path = AnimationUtility.CalculateTransformPath(
            item.targetMesh.transform,
            item.targetMesh.transform.root
        );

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

        string fileName = item.name + OnOrOff;

        SaveAssetOnAvatarFolder(fileName, clip, targetObject, "ToggleAnimations", ".anim");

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

    public AnimatorStateTransition NewToggleTransitionMaker(
        AnimatorState from,
        AnimatorState to,
        string ParamName,
        bool IsIf
    )
    {
        AnimatorStateTransition Transition =
            from.AddTransition(to);

        Transition.hasExitTime = false;
        Transition.duration = 0f;

        if (IsIf){
            Transition.AddCondition(
                AnimatorConditionMode.If,
                0,
                ParamName
            );
        }else{
            Transition.AddCondition(
                AnimatorConditionMode.IfNot,
                0,
                ParamName
            );
        }

        return Transition;
    }

    public string connectAnim(
        AvatarData  data,
        string      LayerName,
        string      offName,
        string      onName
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
        AnimatorStateTransition onTransition = NewToggleTransitionMaker(offState, onState, ParamName, true);

        // On → Off
        AnimatorStateTransition offTransition = NewToggleTransitionMaker(onState, offState, ParamName, false);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        return ParamName;
    }

    public void AddMenuToggle(
        VRCExpressionsMenu  menu,
        string              controlName,
        string              parameterName
    )
    {
        if (menu == null)
        {
            Debug.LogError("Expression Menuが見つかりません");
            return;
        }

        // 1メニューにつき最大8個
        if (menu.controls.Count >= 8)
        {
            Debug.LogError("Expression MenuのControlが上限に達しています");
            return;
        }

        // 同名Controlがあれば追加しない
        if (menu.controls.Any(c => c.name == controlName))
        {
            Debug.LogWarning("同名のControlが既に存在します");
            return;
        }

        VRCExpressionsMenu.Control control =
            new VRCExpressionsMenu.Control();

        control.name = controlName;

        control.type = VRCExpressionsMenu.Control.ControlType.Toggle;

        control.parameter = new VRCExpressionsMenu.Control.Parameter
        {
            name = parameterName
        };

        menu.controls.Add(control);

        EditorUtility.SetDirty(menu);
        AssetDatabase.SaveAssets();
    }

    public void AddExpressionParameter(
        VRCExpressionParameters     param,
        string                      parameterName
    )
    {
        if (param == null)
        {
            Debug.LogError("Expression Parametersが見つかりません");
            return;
        }

        // 既に存在するか確認
        if (param.parameters.Any(p => p.name == parameterName))
        {
            return;
        }

        List<VRCExpressionParameters.Parameter> parameters =
            param.parameters.ToList();

        parameters.Add(new VRCExpressionParameters.Parameter
        {
            name = parameterName,
            valueType = VRCExpressionParameters.ValueType.Bool,
            defaultValue = 0,
            saved = false,
            networkSynced = true
        });

        param.parameters = parameters.ToArray();

        EditorUtility.SetDirty(param);
        AssetDatabase.SaveAssets();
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

                AddExpressionParameter(data.parameters, ParamName);
                AddMenuToggle(item.targetMenu, item.name, ParamName);
            }
        }
    }
}


