using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using ToggleMakerClass;


public class VRCToggleToolGUI : EditorWindow
{
    private VisualTreeAsset ListMainUXML;
    private VisualTreeAsset ListHeaderUXML;
    private VisualTreeAsset ListContentsUXML;
    private VisualTreeAsset ListEntryUXML;
    private VisualTreeAsset ToggleGUIBaseUXML;
    private VisualTreeAsset GroupEntryUXML;

    private ToggleMaker processor = new ToggleMaker();
    private ToggleLoader loader = new ToggleLoader();

    private bool                        ObjSelected     = false;
    private bool                        DescIsThere     = false;
    private bool                        ParamIsThere    = false;
    private bool                        MenuIsThere     = false;
    private bool                        FxIsThere       = false;

    private Vector2                     scrollPosition;

    private List<VRCExpressionsMenu>    availableMenus  = new List<VRCExpressionsMenu>();

    public AvatarData avatardata = new AvatarData();

    private const int MaxSlots = 256;

    private ListView MainlistView;
    private ListView GrouplistView;

    private VisualElement Base;
    private VisualElement mainContainer;
    private VisualElement MainListContainer;
    private VisualElement GroupHeaderContainer;
    private VisualElement groupListContainer;
    private VisualElement detailContainer;

    private Button          GroupingButton;

    private Component[] lastComponents;

    private VRCAvatarDescriptor lastAvatar;

    private VRCExpressionParameters lastParameters;
    private VRCExpressionsMenu lastMenu;
    private AnimatorController lastFX;

    private bool hasAvatarSnapshot = false;

    private ToggleItem selectedToggleItem;
    
    [MenuItem("Tools/VRC Toggle Tool")]
    public static void Open()
    {
        GetWindow<VRCToggleToolGUI>("VRC Toggle Tool");
    }

    private void Update()
    {
        if (avatardata.targetObject == null)
            return;

        VRCAvatarDescriptor         currentAvatar = GetAvatarDescriptor();

        VRCExpressionParameters     currentParameters =
            currentAvatar != null ? currentAvatar.expressionParameters : null;

        VRCExpressionsMenu          currentMenu =
            currentAvatar != null ? currentAvatar.expressionsMenu : null;

        AnimatorController          currentFX = GetFXController(currentAvatar);

        availableMenus = GetAllMenus(currentMenu);

        bool descriptorChanged =
            currentAvatar != lastAvatar ||
            currentParameters != lastParameters ||
            currentFX != lastFX;

        if (descriptorChanged)
        {
            CaptureAvatarState();
            RefreshMainUI();
        }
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

    private AnimatorController GetFXController(
        VRCAvatarDescriptor avatar
    )
    {
        if (avatar == null || avatar.baseAnimationLayers == null)
            return null;

        var FX = avatar.baseAnimationLayers.FirstOrDefault(
            layer => layer.type == VRCAvatarDescriptor.AnimLayerType.FX
        );

        return FX.animatorController as AnimatorController;
    }

    private void CaptureAvatarState()
    {
        lastAvatar = GetAvatarDescriptor();

        lastParameters = lastAvatar != null
            ? lastAvatar.expressionParameters
            : null;

        lastMenu = lastAvatar != null
            ? lastAvatar.expressionsMenu
            : null;

        lastFX = GetFXController(lastAvatar);

        hasAvatarSnapshot = true;
    }

    private List<VRCExpressionsMenu> GetAllMenus(
        VRCExpressionsMenu  root
    ){
        List<VRCExpressionsMenu>    result  = new List<VRCExpressionsMenu>();
        HashSet<VRCExpressionsMenu> visited = new HashSet<VRCExpressionsMenu>();

        void Visit(
            VRCExpressionsMenu current
            )
        {
            if (current == null || !visited.Add(current)) return;

            result.Add(current);

            if (current.controls == null) return;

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

    private VRCAvatarDescriptor GetAvatarDescriptor()
    {
        if (avatardata.targetObject == null)
            return null;

        return avatardata.targetObject.GetComponentInParent<VRCAvatarDescriptor>();
    }

    private void Grouping()
    {
        List<ToggleItem> selectedItems =
            avatardata.toggleItems.FindAll(
                item => item.selected && !item.isGroup
            );

        if (selectedItems.Count < 2)
            return;

        int insertIndex = avatardata.toggleItems.IndexOf(selectedItems[0]);

        ToggleItem newGroup = new ToggleItem
        {
            name = "Group",
            selected = false,
            isGroup = true,
            children = selectedItems,
            targetMenu = selectedItems[0].targetMenu
        };

        avatardata.toggleItems.Insert(insertIndex, newGroup);

        foreach (ToggleItem item in selectedItems)
        {
            item.selected = false;
            avatardata.toggleItems.Remove(item);
        }

        MainlistView.RefreshItems();
        CheckGroupOrNot(MainlistView, avatardata.toggleItems);
        MainlistView.selectedIndex = insertIndex;
        RefreshGroupingButton();
    }

    private void Ungroup(
        ToggleItem  group
        )
    {
        int index = avatardata.toggleItems.IndexOf(group);

        if (index < 0) return;

        avatardata.toggleItems.RemoveAt(index);

        foreach (ToggleItem item in group.children){
            item.selected = false;
        }

        avatardata.toggleItems.InsertRange(index, group.children);

        GroupHeaderContainer.Clear();
        groupListContainer.Clear();
        MainlistView.RefreshItems();
    }

    private void UpdateListHeight(
        ListView Target
    )
    {
        if (Target == null)
            return;

        Target.style.height = StyleKeyword.Auto;
    }

    private void CheckGroupOrNot(
        ListView TargetListView,
        List<ToggleItem> TargetToggleItem
    )
    {
        if (detailContainer != null)
            detailContainer.Clear();

        if (TargetListView == MainlistView)
        {
            GroupHeaderContainer?.Clear();
            groupListContainer?.Clear();
        }

        int index = TargetListView.selectedIndex;

        if (index < 0 || index >= TargetToggleItem.Count)
        {
            selectedToggleItem = null;
            return;
        }

        ToggleItem selectedItem = TargetToggleItem[index];

        if (selectedItem.isGroup)
        {
            ShowGroupHeaderAndList(selectedItem);
        }
        else
        {
            UpdateDetails(
                TargetListView,
                TargetToggleItem,
                selectedItem
            );
        }
    }

    private void ShowGroupHeaderAndList(
        ToggleItem    ToggleGroup
    ){ 
        //Group Header --------------------------------------------------------
        VisualElement GroupHeader = GroupEntryUXML.Instantiate();
        TextField GroupNameEntry = GroupHeader.Q<TextField>("ToggleNameEntry");
        GroupNameEntry.value = ToggleGroup.name;

        GroupNameEntry.RegisterValueChangedCallback(evt =>
        {
            ToggleGroup.name = evt.newValue;
            MainlistView.RefreshItems();
        });

        Button UngroupButton = GroupHeader.Q<Button>("UngroupButton");

        UngroupButton.clicked += () =>
        {
            Ungroup(ToggleGroup);
        };

        DropdownField GroupTargetMenuSelector = GroupHeader.Q<DropdownField>("TargetMenuSelector");

        GroupTargetMenuSelector.choices = availableMenus
        .Select(menu => menu.name)
        .ToList();

        GroupTargetMenuSelector.SetValueWithoutNotify(
            ToggleGroup.targetMenu != null
                ? ToggleGroup.targetMenu.name
                : ""
        );
        
        GroupTargetMenuSelector.RegisterValueChangedCallback(evt =>
        {
            ToggleGroup.targetMenu = availableMenus
                .FirstOrDefault(menu => menu.name == evt.newValue);

            MainlistView.RefreshItems();
        });

        GroupHeaderContainer.Add(GroupHeader);

        //Group List ----------------------------------------------------------

        VisualElement listRoot = ListMainUXML.Instantiate();
        GrouplistView = listRoot.Q<ListView>("ToggleList");

        GrouplistView.itemsSource = ToggleGroup.children;

        GrouplistView.selectionType = SelectionType.Single;

        GrouplistView.makeItem = () =>
        {
            VisualElement Content = ListContentsUXML.Instantiate();

            return Content;
        };

        GrouplistView.bindItem = (element, index) =>
        {
            ToggleItem item = ToggleGroup.children[index];

            Label label = element.Q<Label>("NameLabel");

            label.text = item.name;
        };


        GrouplistView.selectionChanged += selected =>
        {
            selectedToggleItem = selected
                .OfType<ToggleItem>()
                .FirstOrDefault();

            CheckGroupOrNot(
                GrouplistView,
                ToggleGroup.children
            );
        };

        GrouplistView.itemIndexChanged += (oldIndex, newIndex) =>
        {
            if (selectedToggleItem == null)
                return;

            GrouplistView.schedule.Execute(() =>
            {
                int index = ToggleGroup.children.IndexOf(selectedToggleItem);

                if (index >= 0)
                {
                    GrouplistView.SetSelection(index);
                }

                CheckGroupOrNot(
                    GrouplistView,
                    ToggleGroup.children
                );
            });
        };

        GrouplistView.itemsAdded += indices =>
        {
            ToggleItem lastItem = ToggleGroup.children
                .Where((item, index) => !indices.Contains(index))
                .LastOrDefault(item => item != null);

            foreach (int index in indices)
            {
                ToggleGroup.children[index] = new ToggleItem
                {
                    name = $"Toggle {index + 1}",
                    selected = false,
                    isGroup = false,

                    targetMenu = lastItem?.targetMenu,
                    targetMesh = lastItem?.targetMesh,
                    selectedShapeKey = lastItem?.selectedShapeKey,
                    offSlider = lastItem?.offSlider ?? 0,
                    onSlider = lastItem?.onSlider ?? 100,
                };
            }

            GrouplistView.RefreshItems();

            if (indices.Any())
                GrouplistView.selectedIndex = indices.Last();

            GrouplistView.schedule.Execute(() =>
            {
                UpdateListHeight(GrouplistView);
            });
        };
        
        GrouplistView.itemsRemoved += indices =>
        {
            MainlistView.schedule.Execute(() =>
            {
                if (ToggleGroup.children.Count == 0)
                {
                    Ungroup(ToggleGroup);
                    return;
                }

                CheckGroupOrNot(
                    GrouplistView,
                    ToggleGroup.children
                );

                UpdateListHeight(GrouplistView);
            });
        };
        groupListContainer.Add(GrouplistView);

        UpdateListHeight(GrouplistView);
        CheckGroupOrNot(GrouplistView, ToggleGroup.children);
    }

    private void UpdateDetails(
        ListView            TargetListView,
        List<ToggleItem>    TargetToggleItem,
        ToggleItem          selectedItem
        )
    {
        VisualElement ListEntry = ListEntryUXML.Instantiate();

        TextField ToggleNameEntry = ListEntry.Q<TextField>("ToggleNameEntry");
        ToggleNameEntry.value = selectedItem.name;

        ToggleNameEntry.RegisterValueChangedCallback(evt =>
        {
            selectedItem.name = evt.newValue;
            TargetListView.RefreshItems();
        });

        VisualElement TargetMenuSelectorCanvas = ListEntry.Q<VisualElement>("TargetMenuSelectorCanvas");

        if (TargetListView == MainlistView){

            DropdownField targetMenuSelector = new DropdownField();
            targetMenuSelector.label = "Menu";

            targetMenuSelector.choices = availableMenus
            .Select(menu => menu.name)
            .ToList();

            targetMenuSelector.SetValueWithoutNotify(
                selectedItem.targetMenu != null
                    ? selectedItem.targetMenu.name
                    : ""
            );
            
            targetMenuSelector.RegisterValueChangedCallback(evt =>
            {
                selectedItem.targetMenu = availableMenus
                    .FirstOrDefault(menu => menu.name == evt.newValue);

                TargetListView.RefreshItems();
            });

            TargetMenuSelectorCanvas.Add(targetMenuSelector);
        }else{
            TargetMenuSelectorCanvas.style.marginTop = 0;
            TargetMenuSelectorCanvas.style.marginBottom = 0;
        }

        ObjectField meshSelect = ListEntry.Q<ObjectField>("ObjectField");
        meshSelect.value = selectedItem.targetMesh;

        meshSelect.RegisterValueChangedCallback(evt =>
        {
            selectedItem.targetMesh = evt.newValue as SkinnedMeshRenderer;
            CheckGroupOrNot(TargetListView, TargetToggleItem);
        });

        VisualElement MeshSelectBox = ListEntry.Q<VisualElement>("MeshSelectBox");
        if (meshSelect.value != null){
            MeshSelectBox.Clear();
            DropdownField ShapekeySelector = new DropdownField();
            ShapekeySelector.label = "Shape key";

            var blendShapes = Enumerable.Range(
                0,
                selectedItem.targetMesh.sharedMesh.blendShapeCount
            )
            .Select(i => selectedItem.targetMesh.sharedMesh.GetBlendShapeName(i))
            .ToList();

            ShapekeySelector.choices = blendShapes;

            if (selectedItem.selectedShapeKey != null)
            {
                ShapekeySelector.SetValueWithoutNotify(
                    selectedItem.selectedShapeKey
                );
            }

            ShapekeySelector.RegisterValueChangedCallback(evt =>
            {
                selectedItem.selectedShapeKey = evt.newValue;
            });

            MeshSelectBox.Add(ShapekeySelector);
        }else{
            MeshSelectBox.Clear();
        }

        SliderInt OffSlider = ListEntry.Q<SliderInt>("OffSlider");
        OffSlider.value = selectedItem.offSlider;

        OffSlider.RegisterValueChangedCallback(evt =>
        {
            selectedItem.offSlider = evt.newValue;
        });

        SliderInt OnSlider = ListEntry.Q<SliderInt>("OnSlider");
        OnSlider.value = selectedItem.onSlider;

        OnSlider.RegisterValueChangedCallback(evt =>
        {
            selectedItem.onSlider = evt.newValue;
        });

        detailContainer.Add(ListEntry);
    }

    private void RefreshGroupingButton(){
        bool CheckCountMoreThanTwo = 
            avatardata.toggleItems.FindAll(
                item => item.selected && !item.isGroup
            ).Count >= 2;
        GroupingButton.SetEnabled(CheckCountMoreThanTwo);
    }

    private void RefreshMainUI()
    {

        MainListContainer = Base.Q<VisualElement>("MainListContainer");
        GroupHeaderContainer = Base.Q<VisualElement>("GroupHeaderContainer");
        groupListContainer = Base.Q<VisualElement>("groupListContainer");
        detailContainer = Base.Q<VisualElement>("DetailContainer");

        MainListContainer.Clear();
        GroupHeaderContainer.Clear();
        groupListContainer.Clear();
        detailContainer.Clear();

        if (!ObjSelected)
        {
            MainListContainer.Add(new HelpBox(
                "Choose your Avatar",
                HelpBoxMessageType.Info
            ));
            return;
        }

        avatardata.avatar = GetAvatarDescriptor();
        DescIsThere = avatardata.avatar != null;

        if (!DescIsThere)
        {
            MainListContainer.Add(new HelpBox(
                "Avatar Descriptor does not found",
                HelpBoxMessageType.Error
            ));
            return;
        }

        // ---------------------------------------------------------

        avatardata.parameters       = avatardata.avatar.expressionParameters;
        ParamIsThere                = avatardata.parameters != null;

        if (!ParamIsThere)
        {
            MainListContainer.Add(new HelpBox(
                "Parameters does not found",
                HelpBoxMessageType.Error
            ));
        }

        avatardata.menu             = avatardata.avatar.expressionsMenu;
        MenuIsThere                 = avatardata.menu != null;

        if (!MenuIsThere)
        {
            MainListContainer.Add(new HelpBox(
                "Menu does not found",
                HelpBoxMessageType.Error
            ));
        }

        var FX  = avatardata.avatar.baseAnimationLayers.FirstOrDefault(
            layer => layer.type == VRCAvatarDescriptor.AnimLayerType.FX
        );
        avatardata.fxLayer = FX.animatorController as AnimatorController;
        FxIsThere                   = avatardata.fxLayer != null;

        if (!FxIsThere)
        {
            MainListContainer.Add(new HelpBox(
                "FX Controller does not found",
                HelpBoxMessageType.Error
            ));
        }

        if (!ParamIsThere || !MenuIsThere || !FxIsThere)
            return;
        
        // List Header ---------------------------------------------------------

        VisualElement listHeader = ListHeaderUXML.Instantiate();

        Button SelectAllButton = listHeader.Q<Button>("SelectAllButton");

        SelectAllButton.clicked += () =>
        {
            foreach (var item in avatardata.toggleItems)
            {
                if (item.selected || item.isGroup) continue;
                item.selected = true;
            }

            MainlistView.RefreshItems();
            RefreshGroupingButton();
        };

        Button DeSelectAllButton = listHeader.Q<Button>("DeselectAllButton");

        DeSelectAllButton.clicked += () =>
        {
            foreach (var item in avatardata.toggleItems)
            {
                if (!item.selected || item.isGroup) continue;
                item.selected = false;
            }

            MainlistView.RefreshItems();
            RefreshGroupingButton();
        };

        MainListContainer.Add(listHeader);

        GroupingButton = listHeader.Q<Button>("GroupButton");

        RefreshGroupingButton();

        GroupingButton.clicked += () =>
        {
            Grouping();
        };

        // ---------------------------------------------------------

        VisualElement listRoot = ListMainUXML.Instantiate();

        MainlistView = listRoot.Q<ListView>("ToggleList");

        //Load

        string SaveJsonPath = GetSavePath(avatardata.targetObject) + "/VRCToggleTool_Result/ToggleMakerSave.json";

        if (File.Exists(SaveJsonPath))
        {
            avatardata.toggleItems = loader.Load(SaveJsonPath);
        }

        MainlistView.itemsSource = avatardata.toggleItems;

        MainlistView.selectionType = SelectionType.Single;

        MainlistView.makeItem = () =>
        {
            VisualElement Content = ListContentsUXML.Instantiate();

            VisualElement MenuSelectorCanvas = Content.Q<VisualElement>("MenuSelectorCanvas");
            DropdownField MenuSelector = new DropdownField();
            MenuSelector.name = "MenuSelector";
            MenuSelectorCanvas.Add(MenuSelector);

            VisualElement SelectBoxCanvas = Content.Q<VisualElement>("SelectBoxCanvas");

            Toggle SelectBox = new Toggle();
            SelectBox.name = "SelectBox";
            SelectBoxCanvas.Add(SelectBox);

            SelectBox.RegisterValueChangedCallback(evt =>
            {
                if (SelectBox.userData is ToggleItem item)
                {
                    item.selected = evt.newValue;
                    RefreshGroupingButton();
                }
            });

            return Content;
        };

        MainlistView.bindItem = (element, index) =>
        {
            ToggleItem item = avatardata.toggleItems[index];

            Label label = element.Q<Label>("NameLabel");
            label.text = item.name;
            
            DropdownField menuSelector = element.Q<DropdownField>("MenuSelector");
            Label GroupLabel = element.Q<Label>("GroupLabel");
            Toggle SelectBox = element.Q<Toggle>("SelectBox");


            if(item.isGroup){
                GroupLabel.text = "Group";
                SelectBox.style.display = DisplayStyle.None;
            }else{
                GroupLabel.text = "";

                SelectBox.userData = item;
                SelectBox.SetValueWithoutNotify(item.selected);

                SelectBox.style.display = DisplayStyle.Flex;
            }

            menuSelector.choices = availableMenus
                .Select(menu => menu.name)
                .ToList();

            menuSelector.SetValueWithoutNotify(
                item.targetMenu != null
                    ? item.targetMenu.name
                    : ""
            );

            menuSelector.userData = item;

            menuSelector.RegisterValueChangedCallback(evt =>
            {
                if (menuSelector.userData is ToggleItem targetItem)
                {
                    targetItem.targetMenu = availableMenus
                        .FirstOrDefault(menu => menu.name == evt.newValue);
                    CheckGroupOrNot(MainlistView, avatardata.toggleItems);
                }
            });
        };


        MainlistView.selectionChanged += selected =>
        {
            selectedToggleItem = selected
                .OfType<ToggleItem>()
                .FirstOrDefault();

            CheckGroupOrNot(
                MainlistView,
                avatardata.toggleItems
            );
        };

        MainlistView.itemIndexChanged += (oldIndex, newIndex) =>
        {
            if (selectedToggleItem == null)
                return;

            MainlistView.schedule.Execute(() =>
            {
                int index = avatardata.toggleItems.IndexOf(selectedToggleItem);

                if (index >= 0)
                {
                    MainlistView.SetSelection(index);
                }

                CheckGroupOrNot(
                    MainlistView,
                    avatardata.toggleItems
                );
            });
        };

        MainlistView.itemsAdded += indices =>
        {
            ToggleItem lastItem = avatardata.toggleItems
                .Where((item, index) => !indices.Contains(index))
                .LastOrDefault(item => item != null);

            foreach (int index in indices)
            {
                avatardata.toggleItems[index] = new ToggleItem
                {
                    name = $"Toggle {index + 1}",
                    selected = false,
                    isGroup = false,

                    targetMenu = lastItem?.targetMenu,
                    targetMesh = lastItem?.targetMesh,
                    selectedShapeKey = lastItem?.selectedShapeKey,
                    offSlider = lastItem?.offSlider ?? 0,
                    onSlider = lastItem?.onSlider ?? 100,
                };
            }

            MainlistView.RefreshItems();

            if (indices.Any())
                MainlistView.selectedIndex = indices.Last();

            MainlistView.schedule.Execute(() =>
            {
                UpdateListHeight(MainlistView);
            });
        };
        
        MainlistView.itemsRemoved += indices =>
        {
            CheckGroupOrNot(MainlistView, avatardata.toggleItems);
            MainlistView.schedule.Execute(() =>
            {
                UpdateListHeight(MainlistView);
            });
        };

        MainListContainer.Add(listRoot);

        UpdateListHeight(MainlistView);
        CheckGroupOrNot(MainlistView, avatardata.toggleItems);
    }

    public void CreateGUI()
    {
        VisualElement root = rootVisualElement;
        root.Clear();

        if (ListHeaderUXML == null)
        {
            ListHeaderUXML =
                Resources.Load<VisualTreeAsset>("ToggleMakerListHeader");
        }

        if (ListMainUXML == null)
        {
            ListMainUXML =
                Resources.Load<VisualTreeAsset>("ToggleMakerListMain");
        }

        if (ListContentsUXML == null)
        {
            ListContentsUXML =
                Resources.Load<VisualTreeAsset>("ToggleMakerListContents");
        }

        if (ListEntryUXML == null)
        {
            ListEntryUXML=
                Resources.Load<VisualTreeAsset>("ToggleMakerEntry");
        }

        if (ToggleGUIBaseUXML == null)
        {
            ToggleGUIBaseUXML=
                Resources.Load<VisualTreeAsset>("ToggleMakerGUIMain");
        }

        if (GroupEntryUXML == null)
        {
            GroupEntryUXML=
                Resources.Load<VisualTreeAsset>("ToggleMakerGroupEntry");
        }
        

        Base = ToggleGUIBaseUXML.Instantiate();
        Base.style.flexGrow = 1;

        ObjectField objectField = Base.Q<ObjectField>("TargetObjectField");

        objectField.RegisterValueChangedCallback(evt =>
        {
            avatardata.targetObject = evt.newValue as GameObject;

            ObjSelected = avatardata.targetObject != null;

            CaptureAvatarState();
            RefreshMainUI();
        });

        Button GenerateButton = Base.Q<Button>("GenerateButton");

        GenerateButton.clicked += () =>
        {
            processor.Process(avatardata);
        };

        root.Add(Base);

        lastAvatar = avatardata.avatar;

        ObjSelected = avatardata.targetObject != null;

        objectField.value = avatardata.targetObject;

        CaptureAvatarState();
        RefreshMainUI();
    }
}
