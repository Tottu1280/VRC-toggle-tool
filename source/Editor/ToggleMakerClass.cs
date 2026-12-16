using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Linq;
using System.Collections.Generic;
using System;

namespace ToggleMakerClass
{

    public class ToggleItem
    {
        public string                               name;
        public int                                  offSlider           = 0;
        public int                                  onSlider            = 100;
        public bool                                 selected;
        public SkinnedMeshRenderer                  targetMesh;
        public string                               selectedShapeKey;
        public VRCExpressionsMenu                   targetMenu;

        public bool                                 isGroup;
        public List<ToggleItem>                     children            = new List<ToggleItem>();
    }

    public class AvatarData{
        public GameObject                           targetObject;
        public VRCAvatarDescriptor                  avatar;  
        public VRCExpressionParameters              parameters;
        public VRCExpressionsMenu                   menu;
        public AnimatorController                   fxLayer; 

        public List<ToggleItem>                     toggleItems         = new List<ToggleItem>();
    }

    //for save and load
    [Serializable]
    public class ToggleItemSave{
        public string                               name;
        public string                               paramname;
        public int                                  offSlider;
        public int                                  onSlider;
        public string                               targetMeshID;
        public string                               selectedShapeKey;
        public string                               targetMenuGUID;

        public bool                                 isGroup;
        public List<ToggleItemSave>                 children            = new List<ToggleItemSave>();
    }
    
    [Serializable]
    public class AvatarDataSave{
        public string                               targetObjectID;
        public string                               targetparametersGUID;
        public string                               targetfxLayerGUID; 
        public List<ToggleItemSave>                 toggleItemsSave     = new List<ToggleItemSave>();
    }
}