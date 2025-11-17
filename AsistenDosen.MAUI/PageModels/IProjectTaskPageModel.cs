using AsistenDosen.MAUI.Models;
using CommunityToolkit.Mvvm.Input;

namespace AsistenDosen.MAUI.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}