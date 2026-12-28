namespace Chores.Core.Data;

/// <summary>Queues work that touches the screen. It never waits.</summary>
public interface IUiThread
{
    void Post(Action action);
}
