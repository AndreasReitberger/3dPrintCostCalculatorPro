using CommunityToolkit.Mvvm.ComponentModel;
using log4net;

namespace PrintCostCalculator3d.Models.Firebase
{
    public partial class FirebaseHandler : ObservableObject
    {

        #region Logger
        public static readonly ILog logger = LogManager.GetLogger(type: System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

    }
}