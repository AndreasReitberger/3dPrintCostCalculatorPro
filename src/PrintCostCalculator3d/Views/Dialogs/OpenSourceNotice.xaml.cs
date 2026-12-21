using PrintCostCalculator3d.Models.Documentation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PrintCostCalculator3d.Views.Dialogs;

public partial class OpenSourceNotice : UserControl
{
    private readonly TaskCompletionSource _acknowledged = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public OpenSourceNotice() => InitializeComponent();

    public Task Acknowledged => _acknowledged.Task;

    private void Acknowledge(object sender, RoutedEventArgs e) => _acknowledged.TrySetResult();

    private void OpenRepository(object sender, RoutedEventArgs e) =>
        ConfirmExternalUriHelper.OpenExternalUri(CommunityManager.GithubSourceCodeUrl);
}
