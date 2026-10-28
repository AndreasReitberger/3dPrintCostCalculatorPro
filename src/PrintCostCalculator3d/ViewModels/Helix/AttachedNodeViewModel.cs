
using HelixToolkit.SharpDX;
using HelixToolkit.SharpDX.Model.Scene;

namespace PrintCostCalculator3d.ViewModels.Helix
{
    public partial class AttachedNodeViewModel : ObservableObject
    {
        #region Properties
        [ObservableProperty]
        public partial bool Selected { get; set; } = false;
        partial void OnSelectedChanged(bool value)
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

        [ObservableProperty]
        public partial bool Expanded { get; set; } = false;
        #endregion

        #region Fields
        public bool IsAnimationNode { get => node.IsAnimationNode; }

        public string Name { get => node.Name; }

        private readonly SceneNode node;
        #endregion

        #region Ctor
        public AttachedNodeViewModel(SceneNode node)
        {
            this.node = node;
            node.Tag = this;
        }
        #endregion
    }
}
