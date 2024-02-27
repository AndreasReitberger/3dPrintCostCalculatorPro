using log4net;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Utilities
{
    public static class ConfirmExternalUriHelper
    {
        #region Logger
        public static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        public static bool OpenExternalUri(string uri)
        {
            try
            {
                if (!string.IsNullOrEmpty(uri))
                {
#if NET6_0_OR_GREATER
                    // Source: https://stackoverflow.com/a/54763978/10083577
                    new Process
                    {
                        StartInfo = new ProcessStartInfo(uri)
                        {
                            UseShellExecute = true
                        }
                    }.Start();
#else
                    _ = Process.Start(uri);
#endif
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenUri, uri));
                    return true;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return false;
        }

        public static async Task<bool> OpenExternalUriAsync(string uri, object context, IDialogCoordinator dialogCoordinator, bool confirm = true, string? title = null, string? content = null)
        {
            try
            {
                if (!string.IsNullOrEmpty(uri))
                {
                    MessageDialogResult res = MessageDialogResult.Affirmative;
                    if (confirm)
                    {
                        res = await dialogCoordinator.ShowMessageAsync(context,
                            title == null ? Strings.DialogOpenExternalUriHeadline : title,
                            content == null ? string.Format(Strings.DialogOpenExternalUriFormatedContent, uri) : content,
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                    }
                    if (res == MessageDialogResult.Affirmative)
                    {
#if NET6_0_OR_GREATER
                        // Source: https://stackoverflow.com/a/54763978/10083577
                        new Process
                        {
                            StartInfo = new ProcessStartInfo(uri)
                            {
                                UseShellExecute = true
                            }
                        }.Start();
#else
                        _ = Process.Start(uri);
#endif
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventOpenUri, uri));
                        return true;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return false;
        }

        public static async Task<bool> OpenExternalUriAsync(Uri uri, object context, IDialogCoordinator dialogCoordinator, bool confirm = true)
        {
            return await OpenExternalUriAsync(uri?.OriginalString, context, dialogCoordinator, confirm);
        }

        public static async Task<bool> OpenExternalUriAsync(Uri uri, object context, IDialogCoordinator dialogCoordinator, string title, string content, bool confirm = true)
        {
            return await OpenExternalUriAsync(uri?.OriginalString, context, dialogCoordinator, confirm, title: title, content: content);
        }
    }
}
