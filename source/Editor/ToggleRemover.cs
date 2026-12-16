using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using ToggleMakerClass;

public class ToggleRemover
{
    private void DeleteFolders(string folderPath)
    {
        string[] folders = AssetDatabase.GetSubFolders(folderPath);
        foreach (string folder in folders)
        {
            AssetDatabase.DeleteAsset(folder);
        }
    }

    private UnityEngine.Object LoadFromGUID(string guid)
    {
        if (string.IsNullOrEmpty(guid))
            return null;

        string path = AssetDatabase.GUIDToAssetPath(guid);

        if (string.IsNullOrEmpty(path))
            return null;

        UnityEngine.Object asset =
            AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);

        return asset;
    }

    private void RemoveToggle(
        VRCExpressionsMenu  targetMenu,
        string              toggleName
    )
    {
        if (targetMenu == null)
            return;

        targetMenu.controls.RemoveAll(
            control => control.name == toggleName
        );

        EditorUtility.SetDirty(targetMenu);
        AssetDatabase.SaveAssets();
    }

    private void RemoveParameter(
        AnimatorController  controller,
        string              parameterName
    ){
        var parameter = controller.parameters
            .FirstOrDefault(p => p.name == parameterName);

        if (parameter != null)
        {
            controller.RemoveParameter(parameter);
        }
    }

    private void RemoveLayer(
        AnimatorController  controller,
        string              layerName
    ){
        int index = System.Array.FindIndex(
            controller.layers,
            layer => layer.name == layerName
        );

        if (index >= 0)
        {
            controller.RemoveLayer(index);
        }
    }

    private void RemoveParameter(
        VRCExpressionParameters expressionParameters,
        string parameterName
    ){
        expressionParameters.parameters =
            expressionParameters.parameters
            .Where(p => p.name != parameterName)
            .ToArray();

        EditorUtility.SetDirty(expressionParameters);
    }

    public void RemoveProcess(
        string SaveJsonPath,
        string BaseFolderPath
        )
    {
        DeleteFolders(BaseFolderPath);

        string saveJsonfile = File.ReadAllText(SaveJsonPath);
        AvatarDataSave LoadedAviSave = JsonUtility.FromJson<AvatarDataSave>(saveJsonfile);

        AnimatorController fxLayer = LoadFromGUID(LoadedAviSave.targetfxLayerGUID) as AnimatorController;
        VRCExpressionParameters param = LoadFromGUID(LoadedAviSave.targetparametersGUID) as VRCExpressionParameters;

        foreach (ToggleItemSave toggle in LoadedAviSave.toggleItemsSave)
        {
            VRCExpressionsMenu menu = LoadFromGUID(toggle.targetMenuGUID) as VRCExpressionsMenu;

            if (toggle.isGroup){
                if (menu != null)
                {
                    int i = 0;
                    foreach (ToggleItemSave child in toggle.children){
                        if (i > 8) break;
                        RemoveToggle(menu, child.name);
                        i++;
                    }
                    if (toggle.children.Count + menu.controls.Count > 8){
                        RemoveToggle(menu, "Next");
                    }
                }

                if (fxLayer != null)
                {
                    RemoveParameter(fxLayer, toggle.paramname);
                    RemoveLayer(fxLayer, toggle.name);
                }

                if (param != null)
                {
                    RemoveParameter(param, toggle.paramname);
                }

            }else{
                if (menu != null)
                {
                    RemoveToggle(menu, toggle.name);
                }

                if (fxLayer != null)
                {
                    RemoveParameter(fxLayer, toggle.paramname);
                    RemoveLayer(fxLayer, toggle.name);
                }

                if (param != null)
                {
                    RemoveParameter(param, toggle.paramname);
                }
            }
        }
    }
}