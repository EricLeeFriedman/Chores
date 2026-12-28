using Chores.Core.Data;

namespace Chores.App;

internal sealed class UiThread : IUiThread
{
    public void Post(Action action) => MainThread.BeginInvokeOnMainThread(action);
}
