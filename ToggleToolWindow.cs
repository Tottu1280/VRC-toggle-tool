using UnityEngine;
using UnityEditor;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Linq;
using System.Collections.Generic;

public class ToggleToolWindow : EditorWindow
{
    private GameObject targetObject;

    private bool ObjSelected = false;
    private bool DescIsThere = false;
    private bool ParamIsThere = false;
    private bool MenuIsThere = false;
    private bool FxIsThere = false;

    private Vector2 scrollPosition;

    private List<VRCExpressionsMenu> availableMenus =
    new List<VRCExpressionsMenu>();

    private enum ParameterType
    {
        Bool,
        Int
    }

    private class ToggleItem
    {
        public string name;
        public int offSlider = 0;
        public int onSlider = 100;
        public bool selected;
        public bool isGroup;
        public SkinnedMeshRenderer targetMesh;
        public int selectedShapeKey = 0;
        public VRCExpressionsMenu targetMenu;
        public bool isExpanded = false;

        public List<ToggleItem> children = new List<ToggleItem>();
        public ParameterType selectedType = ParameterType.Bool;
    }

    private List<ToggleItem> toggleItems = new List<ToggleItem>();

    private const int MaxSlots = 256;

    private void GroupSelected()
    {
        List<ToggleItem> selectedItems =
            toggleItems.FindAll(item => item.selected && !item.isGroup);

        if (selectedItems.Count < 2)
            return;

        int insertIndex = toggleItems.IndexOf(selectedItems[0]);

        ToggleItem group = new ToggleItem
        {
            name = "Group",
            isGroup = true,
            selected = false,
            children = selectedItems,
            isExpanded = true
        };

        foreach (ToggleItem item in selectedItems)
        {
            toggleItems.Remove(item);
        }

        toggleItems.Insert(insertIndex, group);
    }

    private void Ungroup(ToggleItem group)
    {
        int index = toggleItems.IndexOf(group);

        if (index < 0)
            return;

        toggleItems.RemoveAt(index);

        foreach (ToggleItem item in group.children){
            item.selected = false;
        }

        toggleItems.InsertRange(index, group.children);
    }

    [MenuItem("Tools/VRChat Toggle Tool")]

    public static void ShowWindow()
    {
        GetWindow<ToggleToolWindow>("Toggle Tool");
    }

    private VRCAvatarDescriptor GetAvatarDescriptor()
    {
        if (targetObject == null)
            return null;

        return targetObject.GetComponentInParent<VRCAvatarDescriptor>();
    }

    private List<VRCExpressionsMenu> GetAllMenus(VRCExpressionsMenu root)
    {
        List<VRCExpressionsMenu> result = new List<VRCExpressionsMenu>();
        HashSet<VRCExpressionsMenu> visited = new HashSet<VRCExpressionsMenu>();

        void Visit(VRCExpressionsMenu current)
        {
            if (current == null || !visited.Add(current))
                return;

            result.Add(current);

            if (current.controls == null)
                return;

            foreach (var control in current.controls)
            {
                if (control == null)
                    continue;

                if (control.type == VRCExpressionsMenu.Control.ControlType.SubMenu)
                {
                    Visit(control.subMenu);
                }
            }
        }

        Visit(root);

        return result;
    }

    private void ExpressionSelector(ToggleItem item)
    {
        string[] menuNames = new[] { "None" }
            .Concat(availableMenus.Select(m => m.name))
            .ToArray();

        int selectedIndex = item.targetMenu == null
            ? 0
            : availableMenus.IndexOf(item.targetMenu) + 1;

        if (selectedIndex < 0)
            selectedIndex = 0;

        int newIndex = EditorGUILayout.Popup(
            "Expression Menu",
            selectedIndex,
            menuNames
        );

        item.targetMenu = newIndex == 0
            ? null
            : availableMenus[newIndex - 1];
    }

    private void Entries(ToggleItem item, bool grouping)
    {
        using (new EditorGUILayout.VerticalScope())
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                Rect foldoutRect = GUILayoutUtility.GetRect(
                    15,
                    EditorGUIUtility.singleLineHeight,
                    GUILayout.Width(15)
                );

                item.isExpanded = EditorGUI.Foldout(
                    foldoutRect,
                    item.isExpanded,
                    GUIContent.none
                );

                if (grouping == false)
                {
                    item.selected = EditorGUILayout.Toggle(
                        item.selected,
                        GUILayout.Width(20)
                    );
                }
                
                item.name = EditorGUILayout.TextField(
                    item.name,
                    GUILayout.MinWidth(100)
                );
            }

            if (item.isExpanded)
            {

                EditorGUILayout.Space(10);

                // Expression Menu Selection
                if (grouping == false)
                {
                    ExpressionSelector(item);
                }

                //Mesh Selection

                using (new EditorGUILayout.HorizontalScope())
                {
                    float halfWidth = EditorGUIUtility.currentViewWidth / 2f;

                    item.targetMesh = (SkinnedMeshRenderer)EditorGUILayout.ObjectField(
                        "Target Mesh",
                        item.targetMesh,
                        typeof(SkinnedMeshRenderer),
                        true,
                        GUILayout.Width(halfWidth)
                    );

                    if (item.targetMesh != null && item.targetMesh.sharedMesh != null)
                    {
                        var blendShapes = Enumerable.Range(
                            0,
                            item.targetMesh.sharedMesh.blendShapeCount
                        )
                        .Select(i => item.targetMesh.sharedMesh.GetBlendShapeName(i))
                        .ToArray();

                        if (blendShapes.Length > 0)
                        {
                            item.selectedShapeKey = Mathf.Clamp(
                                item.selectedShapeKey,
                                0,
                                blendShapes.Length - 1
                            );

                            item.selectedShapeKey = EditorGUILayout.Popup(
                                "Shape Key",
                                item.selectedShapeKey,
                                blendShapes
                            );
                        }
                    }
                };

                EditorGUILayout.Space(5);

                item.offSlider = EditorGUILayout.IntSlider(
                    "Off",
                    item.offSlider,
                    0,
                    100
                );

                item.onSlider = EditorGUILayout.IntSlider(
                    "On",
                    item.onSlider,
                    0,
                    100
                );

                EditorGUILayout.Space(10);
            }
        }
    }

    private bool CheckAndDisplay(string label, Object target)
    {
        if (target != null)
        {
            EditorGUILayout.LabelField(label, target.name);
            return true;
        }

        return false;
    }

    private void OnGUI()
    {
        GUILayout.Label("VRChat Toggle Tool", EditorStyles.boldLabel);

        EditorGUILayout.Space(10);

        targetObject = (GameObject)EditorGUILayout.ObjectField(
            "Target Avatar",
            targetObject,
            typeof(GameObject),
            true
        );

        EditorGUILayout.Space(10);

        if (targetObject != null)
        {
            ObjSelected = true;

            EditorGUILayout.LabelField(
                "Selected GameObject",
                targetObject.name
            );

            VRCAvatarDescriptor avatar = GetAvatarDescriptor();
            VRCExpressionParameters parameters;
            VRCExpressionsMenu menu;
            VRCAvatarDescriptor.CustomAnimLayer fxLayer;

            if (avatar != null)
            {
                DescIsThere = true;

                // Expression Parameters
                parameters = avatar.expressionParameters;
                ParamIsThere = CheckAndDisplay("Expression Parameters", parameters);

                // Expression Menu
                menu = avatar.expressionsMenu;

                availableMenus = GetAllMenus(menu);


                availableMenus = GetAllMenus(menu);

                MenuIsThere = CheckAndDisplay("Expression Menu", menu);

                // FX Menu

                fxLayer = avatar.baseAnimationLayers.FirstOrDefault(
                    layer => layer.type == VRCAvatarDescriptor.AnimLayerType.FX
                );
                FxIsThere = CheckAndDisplay("FX Controller", fxLayer.animatorController);

                if (parameters != null && menu != null && fxLayer.animatorController != null){
                    EditorGUILayout.Space(15);

                    EditorGUILayout.LabelField("Toggle Settings", EditorStyles.boldLabel);

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Select All", GUILayout.Height(25)))
                        {
                            foreach (ToggleItem item in toggleItems)
                            {
                                if (item.isGroup == true ) continue;
                                item.selected = true;
                            }
                        }
                        if (GUILayout.Button("Deselect All", GUILayout.Height(25)))
                        {
                            foreach (ToggleItem item in toggleItems)
                            {
                                if (item.isGroup == true ) continue;
                                item.selected = false;
                            }
                        }

                        GUILayout.FlexibleSpace();

                        // Group Selected
                        GUI.enabled = toggleItems.FindAll(
                            item => item.selected && !item.isGroup
                        ).Count >= 2;

                        if (GUILayout.Button("Group Selected", GUILayout.Height(25)))
                        {
                            GroupSelected();
                        }

                        // Add
                        GUI.enabled = toggleItems.Count < MaxSlots;

                        if (GUILayout.Button("+", GUILayout.Width(40), GUILayout.Height(25)))
                        {
                            ToggleItem newItem;

                            if (toggleItems.Count > 0)
                            {
                                ToggleItem lastItem = toggleItems[toggleItems.Count - 1];

                                newItem = new ToggleItem
                                {
                                    name = $"Toggle {toggleItems.Count + 1}",
                                    selected = false,
                                    isGroup = false,

                                    targetMenu = lastItem.targetMenu,
                                    targetMesh = lastItem.targetMesh,
                                    selectedShapeKey = lastItem.selectedShapeKey,
                                    offSlider = lastItem.offSlider,
                                    onSlider = lastItem.onSlider,
                                    selectedType = lastItem.selectedType,
                                    isExpanded = false
                                };
                            }
                            else
                            {
                                newItem = new ToggleItem
                                {
                                    name = "Toggle 1",
                                    selected = false,
                                    isGroup = false,
                                    isExpanded = true
                                };
                            }

                            toggleItems.Add(newItem);
                        }

                        // Remove
                        GUI.enabled = toggleItems.Count > 0;

                        if (GUILayout.Button("-", GUILayout.Width(40), GUILayout.Height(25)))
                        {
                            toggleItems.RemoveAt(toggleItems.Count - 1);
                        }

                        GUI.enabled = true;
                    }
                    
                    scrollPosition = EditorGUILayout.BeginScrollView(
                        scrollPosition
                    );
                    
                    foreach (ToggleItem item in toggleItems)
                    {
                        using (new EditorGUILayout.VerticalScope("box"))
                        {
                            if (item.isGroup)
                            {
                                // Group Header
                                using (new EditorGUILayout.HorizontalScope())
                                {
                                    Rect foldoutRect = GUILayoutUtility.GetRect(
                                        15,
                                        EditorGUIUtility.singleLineHeight,
                                        GUILayout.Width(15)
                                    );

                                    item.isExpanded = EditorGUI.Foldout(
                                        foldoutRect,
                                        item.isExpanded,
                                        GUIContent.none
                                    );

                                    item.name = EditorGUILayout.TextField(
                                        item.name,
                                        GUILayout.MinWidth(100)
                                    );

                                    EditorGUILayout.Space(10);

                                    item.selectedType = (ParameterType)EditorGUILayout.EnumPopup(
                                        "Parameter Type",
                                        item.selectedType
                                    );

                                    GUILayout.FlexibleSpace();

                                    // Ungroup
                                    if (GUILayout.Button("Ungroup", GUILayout.Width(80)))
                                    {
                                        Ungroup(item);
                                        break;
                                    }
                                }

                                if (item.isExpanded)
                                {
                                    EditorGUILayout.Space(10);
                                    
                                    ExpressionSelector(item);

                                    EditorGUILayout.Space(10);

                                    // Group Contents
                                    EditorGUI.indentLevel++;

                                    foreach (ToggleItem child in item.children)
                                    {
                                        using (new EditorGUILayout.HorizontalScope())
                                        {
                                            Entries(child, true);
                                        }
                                        EditorGUILayout.Space(5);
                                    }

                                    EditorGUI.indentLevel--;
                                }
                            }
                            else
                            {   
                                Entries(item, false, availableMenus);
                            }
                        }
                        EditorGUILayout.Space(5);
                    }
                    EditorGUILayout.EndScrollView();
                }

            }
            else
            {
                DescIsThere = false;
            }
        }
        else
        {
            ObjSelected = false;
        }
        
        // Error Messages
        if (ObjSelected == false){
            EditorGUILayout.HelpBox(
                "Select an Avatar.",
                MessageType.Info
            );
        }else{
            if(DescIsThere == false){
                EditorGUILayout.HelpBox(
                    "VRCAvatarDescriptor not found!",
                    MessageType.Error
                );
            }else{
                if (ParamIsThere == false){
                    EditorGUILayout.HelpBox(
                        "Expression Parameters not assigned.",
                        MessageType.Error
                    );
                }
                if (MenuIsThere == false){
                    EditorGUILayout.HelpBox(
                        "Expression Menu not assigned.",
                        MessageType.Error
                    );
                }
                if (FxIsThere == false){
                    EditorGUILayout.HelpBox(
                        "Fx Controller not assigned.",
                        MessageType.Error
                    );
                }
            } 
        }

        EditorGUILayout.Space(15);
        if (ObjSelected == false){
            if (GUILayout.Button("Generate", GUILayout.Height(35)))
            {
                Debug.Log("Generate Button Clicked!");
            }
        }
        
        if (ObjSelected == false){
            if (GUILayout.Button("Generate", GUILayout.Height(35)))
            {
                Debug.Log("Generate Button Clicked!");
            }
        }
        
    }   
}