using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using ToggleMakerClass;

public class ToggleMaker
{
    private string BaseFolderPath;
    private AvatarDataSave avatarDataSave;
    private ToggleRemover toggleremover = new ToggleRemover(); 

    private void SaveJson(
        AvatarDataSave  data, 
        string          path)
    {
        string json = JsonUtility.ToJson(data, true);

        System.IO.File.WriteAllText(path, json);
    }

    private string GetGUID<T>(
        T target
        ) where T : UnityEngine.Object
    {
        string path = AssetDatabase.GetAssetPath(target);

        return AssetDatabase.AssetPathToGUID(path);
    }

    private string GetID<T>(
        T target
        )where T : UnityEngine.Object
    {
        GlobalObjectId id = GlobalObjectId.GetGlobalObjectIdSlow(target);
        return id.ToString();
    }

    private string GetSavePath(GameObject targetObject)
    {
        string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
            targetObject
        );

        if (string.IsNullOrEmpty(path))
        {
            path = AssetDatabase.GetAssetPath(targetObject);
        }

        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError("Cannot find the path to save");
            return null;
        }

        return System.IO.Path.GetDirectoryName(path);
    }

    private void SaveAssetOnAvatarFolder<T>(
        string      name,
        T           asset,
        GameObject  targetObject,
        string      NewFolderName,
        string      FileFormat
    ) where T : UnityEngine.Object
    {
        if (BaseFolderPath == null) 
            return;

        string newFolderPath = BaseFolderPath + "/" + NewFolderName;
        if (!AssetDatabase.IsValidFolder(newFolderPath))
        {
            AssetDatabase.CreateFolder(
                BaseFolderPath,
                NewFolderName
            );
        }

        string savePath = newFolderPath + "/" + name + FileFormat;

        savePath = AssetDatabase.GenerateUniqueAssetPath(savePath);

        AssetDatabase.CreateAsset(asset, savePath);
    }

    private string GetShapekeyPropertyName(
        ToggleItem item
    )
    {
        string shapeKeyName = item.selectedShapeKey;

        string propertyName =
            "blendShape." + shapeKeyName;

        return propertyName;
    }

    private AnimationClip CreateClip(
        ToggleItem    item,
        GameObject    targetObject,
        bool          state
    )
    {
        AnimationClip   clip            = new AnimationClip();
        clip.name                       = item.name;
        clip.frameRate                  = 60f;

        string          propertyName    = GetShapekeyPropertyName(item);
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

    private AnimationClip CreateClipInt(
        ToggleItem    item,
        ToggleItem    TargetItem,
        GameObject    targetObject
    )
    {
        AnimationClip   clip            = new AnimationClip();
        clip.name                       = item.name;
        clip.frameRate                  = 60f;

        foreach (ToggleItem child in item.children)
        {
            string propertyName = GetShapekeyPropertyName(child);
            AnimationCurve curve = new AnimationCurve();

            if (child == TargetItem){
                curve.AddKey(0f, 100);
            }else{
                curve.AddKey(0f, 0);
            }

            string path = AnimationUtility.CalculateTransformPath(
                child.targetMesh.transform,
                child.targetMesh.transform.root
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
        }

        string fileName;

        if (TargetItem == null){
            fileName = item.name + "_Neutral";
        }else{
            fileName = item.name + "_" + TargetItem.name;
        }

        SaveAssetOnAvatarFolder(fileName, clip, targetObject, "ToggleAnimations", ".anim");

        return clip;
    }

    private void AddAnimationToFX(
        AvatarData data,
        AnimationClip clip,
        string LayerName,
        bool IsDefaultState
    )
    {
        AnimatorController controller = data.fxLayer;

        if (controller == null || clip == null)
        {
            Debug.LogError("FX Controller or AnimationClip does not found");
            return;
        }


        AnimatorControllerLayer[] controllerLayers = controller.layers;

        int layerIndex = System.Array.FindIndex(
            controllerLayers,
            layer => layer.name == LayerName
        );

        AnimatorControllerLayer targetLayer;

        if (layerIndex < 0)
        {
            controller.AddLayer(LayerName);

            controllerLayers = controller.layers;
            layerIndex = controllerLayers.Length - 1;
        }

        targetLayer = controllerLayers[layerIndex];

        targetLayer.defaultWeight = 1f;

        AnimatorStateMachine stateMachine =
            targetLayer.stateMachine;

        AnimatorState state = stateMachine.states
            .Select(s => s.state)
            .FirstOrDefault(s => s.name == clip.name);

        if (state == null)
        {
            state = stateMachine.AddState(clip.name);
        }

        state.motion = clip;
        state.writeDefaultValues = false;

        if (IsDefaultState){
            stateMachine.defaultState = state;
        }

        controllerLayers[layerIndex] = targetLayer;
        controller.layers = controllerLayers;

        EditorUtility.SetDirty(controller);
    }

    private string ConvertParameterName(string input)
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

    private AnimatorStateTransition NewToggleTransitionMaker(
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

    private AnimatorStateTransition NewToggleTransitionMakerInt(
        AnimatorStateMachine stateMachine,
        AnimatorState TargetState,
        string ParamName,
        int TransitionNum
    )
    {
        AnimatorStateTransition Transition =
            stateMachine.AddAnyStateTransition(TargetState);

        Transition.hasExitTime = false;
        Transition.duration = 0f;

        Transition.AddCondition(
            AnimatorConditionMode.Equals,
            TransitionNum,
            ParamName
        );

        return Transition;
    }

    private void connectAnim(
        AvatarData  data,
        string      LayerName,
        string      offName,
        string      onName,
        string      ParamName
    )
    {
        AnimatorController controller = data.fxLayer;

        AnimatorControllerLayer targetLayer =
            controller.layers.FirstOrDefault(
                layer => layer.name == LayerName
            );

        if (targetLayer == null)
        {
            Debug.LogError("Layer not found");
            return;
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
            Debug.LogError("OffAnim or OnAnim does not found");
            return;
        }

        bool parameterExists = controller.parameters.Any(
            p => p.name == ParamName
        );

        if (!parameterExists)
        {
            controller.AddParameter(
                ParamName,
                AnimatorControllerParameterType.Bool
            );
        }

        AnimatorStateTransition onTransition = NewToggleTransitionMaker(offState, onState, ParamName, true);

        AnimatorStateTransition offTransition = NewToggleTransitionMaker(onState, offState, ParamName, false);

        EditorUtility.SetDirty(controller);
    }

    private void connectAnimInt(
        AvatarData  data,
        string      LayerName,
        string      NeutralName,
        List<AnimationClip> OnClips,
        string      ParamName
    )
    {
        AnimatorController controller = data.fxLayer;

        AnimatorControllerLayer targetLayer =
            controller.layers.FirstOrDefault(
                layer => layer.name == LayerName
            );

        if (targetLayer == null)
        {
            Debug.LogError("Layer does not found");
            return;
        }

        AnimatorStateMachine stateMachine =
            targetLayer.stateMachine;

        AnimatorState NeutralState = stateMachine.states
            .Select(s => s.state)
            .FirstOrDefault(s => s.motion != null && s.motion.name == NeutralName);

        List<AnimatorState> OnStates = new List<AnimatorState>();

        foreach (AnimationClip clip in OnClips){
            AnimatorState OnState = stateMachine.states
            .Select(s => s.state)
            .FirstOrDefault(s => s.motion != null && s.motion.name == clip.name);

            OnStates.Add(OnState);
        }

        if (NeutralState == null) return;

        

        bool parameterExists = controller.parameters.Any(
            p => p.name == ParamName
        );

        if (!parameterExists)
        {
            controller.AddParameter(
                ParamName,
                AnimatorControllerParameterType.Int
            );
        }

        AnimatorStateTransition NeutralTransition = NewToggleTransitionMakerInt(stateMachine, NeutralState,ParamName, 0);

        int ChangeStateNum = 1;

        foreach (AnimatorState state in OnStates){
            AnimatorStateTransition Transition = NewToggleTransitionMakerInt(stateMachine, state,ParamName, ChangeStateNum);
            ChangeStateNum += 1;
        }

        EditorUtility.SetDirty(controller);
    }

    private VRCExpressionsMenu AddNextMenu(
        GameObject    targetObject,
        VRCExpressionsMenu  menu,
        int repeated
    )
    {
        if (menu == null)
        {
            Debug.LogError("Expression Menu was not found");
            return null;
        }

        if (menu.controls.Count >= 8)
        {
            Debug.LogError("The maximum number of controls in Expression Menu has been reached");
            return null;
        }

        VRCExpressionsMenu.Control control =
            new VRCExpressionsMenu.Control();

        VRCExpressionsMenu newMenu = new VRCExpressionsMenu();
        newMenu.name = menu.name + "_" + repeated;

        control.name = "Next";

        control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;

        control.subMenu = newMenu;

        menu.controls.Add(control);

        EditorUtility.SetDirty(menu);

        SaveAssetOnAvatarFolder(newMenu.name, newMenu, targetObject, "ToggleMenus", ".asset");

        return newMenu;
    }

    private void AddMenuToggle(
        VRCExpressionsMenu  menu,
        string              controlName,
        string              parameterName,
        int                 controlNum
    )
    {
        if (menu == null)
        {
            Debug.LogError("Expression Menu does not found");
            return;
        }

        if (menu.controls.Any(c => c.name == controlName))
        {
            Debug.LogWarning("A control with same name already exists");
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

        control.value = controlNum;

        menu.controls.Add(control);

        EditorUtility.SetDirty(menu);
    }

    private void AddExpressionParameter(
        VRCExpressionParameters     param,
        string                      parameterName,
        bool                        IsBool
    )
    {
        if (param == null)
        {
            Debug.LogError("Expression Parameters does not found");
            return;
        }

        if (param.parameters.Any(p => p.name == parameterName))
        {
            return;
        }

        List<VRCExpressionParameters.Parameter> parameters =
            param.parameters.ToList();

        if (IsBool){
            parameters.Add(new VRCExpressionParameters.Parameter
                {
                    name = parameterName,
                    valueType = VRCExpressionParameters.ValueType.Bool,
                    defaultValue = 0,
                    saved = false,
                    networkSynced = true
                });
        }else{
            parameters.Add(new VRCExpressionParameters.Parameter
                {
                    name = parameterName,
                    valueType = VRCExpressionParameters.ValueType.Int,
                    defaultValue = 0,
                    saved = false,
                    networkSynced = true
                });
        }

        param.parameters = parameters.ToArray();

        EditorUtility.SetDirty(param);
    }

    public void Process(AvatarData data)
    {
        List<ToggleItem> toggleItems = data.toggleItems;
        avatarDataSave = new AvatarDataSave();

        avatarDataSave.targetObjectID = GetID(data.targetObject);
        avatarDataSave.targetparametersGUID = GetGUID(data.parameters);
        avatarDataSave.targetfxLayerGUID    = GetGUID(data.fxLayer);

        //Make Base Folder
        string folderPathToObject = GetSavePath(data.targetObject);
        BaseFolderPath = folderPathToObject + "/VRCToggleTool_Result";

        if (!AssetDatabase.IsValidFolder(BaseFolderPath))
        {
            AssetDatabase.CreateFolder(
                folderPathToObject,
                "VRCToggleTool_Result"
            );
        }

        //Delete previous result
        string SaveJsonPath = BaseFolderPath + "/ToggleMakerSave.json";

        if (File.Exists(SaveJsonPath))
        {
            toggleremover.RemoveProcess(SaveJsonPath, BaseFolderPath);
        }

        foreach (ToggleItem item in toggleItems)
        {
            if (item.isGroup){

                ToggleItemSave NewSave = new ToggleItemSave
                {
                    name                = item.name,
                    targetMenuGUID       = GetGUID(item.targetMenu),

                    isGroup             = true
                };

                AnimationClip Neutral = CreateClipInt(item, null, data.targetObject);
                AddAnimationToFX(data, Neutral, item.name, true);

                List<AnimationClip> OnToggles = new List<AnimationClip>();

                string ParamName = ConvertParameterName(item.name);
                NewSave.paramname = ParamName;

                int controlNum = 1;

                VRCExpressionsMenu targetMenu = item.targetMenu;
                
                foreach(ToggleItem child in item.children){
                    AnimationClip NewClip = CreateClipInt(item, child, data.targetObject);
                    AddAnimationToFX(data, NewClip, item.name, false);
                    OnToggles.Add(NewClip);

                    AddMenuToggle(targetMenu, child.name, ParamName, controlNum);

                    if (targetMenu.controls.Count % 7 == 0 && item.children.Count - controlNum > 1 ){
                        targetMenu = AddNextMenu(data.targetObject, item.targetMenu, controlNum / 7);
                    }

                    ToggleItemSave NewChildSave = new ToggleItemSave
                    {
                        name                = child.name,
                        offSlider           = child.offSlider,
                        onSlider            = child.onSlider,
                        targetMeshID        = GetID(child.targetMesh),
                        selectedShapeKey    = child.selectedShapeKey,

                        isGroup             = false
                    };

                    NewSave.children.Add(NewChildSave);
                    controlNum ++;
                }

                connectAnimInt(data, item.name, Neutral.name, OnToggles, ParamName);

                AddExpressionParameter(data.parameters, ParamName, false);
                
                avatarDataSave.toggleItemsSave.Add(NewSave);
            }
            else
            {
                AnimationClip OnAnim = CreateClip(item, data.targetObject,true);
                AnimationClip OffAnim = CreateClip(item, data.targetObject,false);

                AddAnimationToFX(data, OnAnim, item.name, false);
                AddAnimationToFX(data, OffAnim, item.name, true);

                string ParamName = ConvertParameterName(item.name);

                connectAnim(data, item.name, OffAnim.name, OnAnim.name, ParamName);

                AddExpressionParameter(data.parameters, ParamName, true);
                AddMenuToggle(item.targetMenu, item.name, ParamName, 1);

                //Save stuff

                ToggleItemSave NewSave = new ToggleItemSave
                {
                    name                = item.name,
                    paramname           = ParamName,
                    offSlider           = item.offSlider,
                    onSlider            = item.onSlider,
                    targetMeshID        = GetID(item.targetMesh),
                    selectedShapeKey    = item.selectedShapeKey,
                    targetMenuGUID      = GetGUID(item.targetMenu),

                    isGroup             = false
                };

                avatarDataSave.toggleItemsSave.Add(NewSave);
            }
        }
        SaveJson(avatarDataSave, SaveJsonPath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}


