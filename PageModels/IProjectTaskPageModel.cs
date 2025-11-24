using CommunityToolkit.Mvvm.Input;
using PIMStreaming.Models;

namespace PIMStreaming.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}