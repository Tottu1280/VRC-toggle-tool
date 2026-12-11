using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using System.Linq;
using System.Collections.Generic;
using ToggleMakerClass;

namespace ToggleMakerClass
{
    public enum ParameterType
    {
        Bool,
        Int
    }

    public class ToggleItem
    {
        public string                               name;
        public int                                  offSlider           = 0;
        public int                                  onSlider            = 100;
        public bool                                 selected;
        public bool                                 isGroup;
        public SkinnedMeshRenderer                  targetMesh;
        public int                                  selectedShapeKey    = 0;
        public VRCExpressionsMenu                   targetMenu;
        public bool                                 isExpanded          = false;

        public List<ToggleItem>                     children            = new List<ToggleItem>();
        public ParameterType                        selectedType        = ParameterType.Bool;
    }

    public class AvatarData{
        public GameObject                           targetObject;
        public VRCAvatarDescriptor                  avatar;  
        public VRCExpressionParameters              parameters;
        public VRCExpressionsMenu                   menu;
        public AnimatorController                   fxLayer; 

        public List<ToggleItem>                     toggleItems         = new List<ToggleItem>();
    }
    
}