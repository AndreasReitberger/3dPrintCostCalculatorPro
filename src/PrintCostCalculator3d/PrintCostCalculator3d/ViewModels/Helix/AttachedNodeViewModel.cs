#if NETFRAMEWORK
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.Wpf.SharpDX.Model.Scene;
#else
using HelixToolkit.SharpDX.Core;
using HelixToolkit.SharpDX.Core.Model.Scene;
#endif
using PrintCostCalculator3d.Utilities;

namespace PrintCostCalculator3d.ViewModels.Helix
{
    public class AttachedNodeViewModel : ViewModelBase
    {
        bool selected = false;
        public bool Selected
        {
            set
            {
#if NET6_0_OR_GREATER
                if (SetProperty(ref selected, value))
#else
                if (SetValue(ref selected, value))
#endif
                {
                    if (node is MeshNode m)
                    {
                        m.PostEffects = value ? $"highlight[color:#FFFF00]" : "";
                        foreach (var n in node.TraverseUp())
                        {
                            if (n.Tag is AttachedNodeViewModel vm)
                            {
                                vm.Expanded = true;
                            }
                        }
                    }
                }
            }
            get => selected;
        }

        bool expanded = false;
        public bool Expanded
        {
#if NET6_0_OR_GREATER
            set => SetProperty(ref expanded, value);
#else
            set => SetValue(ref expanded, value);
#endif
            get => expanded;
        }

        public bool IsAnimationNode { get => node.IsAnimationNode; }

        public string Name { get => node.Name; }

        SceneNode node;

        public AttachedNodeViewModel(SceneNode node)
        {
            this.node = node;
            node.Tag = this;
        }
    }
}
