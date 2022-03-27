using log4net;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Utilities
{
    public static class ConfirmExternalUriHelper
    {
        #region Logger
        public static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        public static async Task<bool> OpenExternalUriAsync(string uri, object context, IDialogCoordinator dialogCoordinator, bool confirm = true)
        {
            try
            {
                if (!string.IsNullOrEmpty(uri))
                {
                    MessageDialogResult res = MessageDialogResult.Affirmative;
                    if (confirm)
                    {
                        res = await dialogCoordinator.ShowMessageAsync(context,
                            Strings.DialogOpenExternalUriHeadline,
                            string.Format(Strings.DialogOpenExternalUriFormatedContent, uri),
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                    }
                    if (res == MessageDialogResult.Affirmative)
                    {
                        _ = Process.Start(uri);
                        logger.Info(string.Format(Strings.EventOpenUri, uri));
                        return true;
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
            return false;
        }

        public static async Task<bool> OpenExternalUriAsync(Uri uri, object context, IDialogCoordinator dialogCoordinator, bool confirm = true)
        {
            return await OpenExternalUriAsync(uri?.OriginalString, context, dialogCoordinator, confirm);
        }
    }
}
