using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using ToggleMakerClass;

public class ToggleLoader
{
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

    private static Object FindAssetByGlobalID(string globalID)
    {
        if (!GlobalObjectId.TryParse(globalID, out var id))
            return null;

        return GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);
    }

    
    public List<ToggleItem> Load(string SaveJsonPath)
    {
        string saveJsonfile = File.ReadAllText(SaveJsonPath);
        AvatarDataSave LoadedAviSave =
            JsonUtility.FromJson<AvatarDataSave>(saveJsonfile);

        List<ToggleItem> convert = new List<ToggleItem>();

        foreach (ToggleItemSave togglesave in LoadedAviSave.toggleItemsSave)
        {
            ToggleItem item = new ToggleItem
            {
                name = togglesave.name,
                offSlider = togglesave.offSlider,
                onSlider = togglesave.onSlider,
                selected = false,
                targetMesh = FindAssetByGlobalID(togglesave.targetMeshID) as SkinnedMeshRenderer,
                selectedShapeKey = togglesave.selectedShapeKey,
                targetMenu = LoadFromGUID(togglesave.targetMenuGUID) as VRCExpressionsMenu,
                isGroup = togglesave.isGroup,
                children = new List<ToggleItem>()
            };

            if (togglesave.isGroup)
            {
                foreach (ToggleItemSave child in togglesave.children)
                {
                    item.children.Add(new ToggleItem
                    {
                        name = child.name,
                        offSlider = child.offSlider,
                        onSlider = child.onSlider,
                        selected = false,
                        targetMesh = FindAssetByGlobalID(child.targetMeshID) as SkinnedMeshRenderer,
                        selectedShapeKey = child.selectedShapeKey,
                        targetMenu = LoadFromGUID(child.targetMenuGUID) as VRCExpressionsMenu,
                        isGroup = false
                    });
                }
            }

            convert.Add(item);
        }

        return convert;
    }

}