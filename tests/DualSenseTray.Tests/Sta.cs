namespace DualSenseTray.Tests;

/// <summary>Runs WPF rendering code on an STA thread and rethrows anything it throws.</summary>
internal static class Sta
{
    public static T Run<T>(Func<T> body)
    {
        T result = default!;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { result = body(); }
            catch (Exception e) { error = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null) throw new AggregateException(error);
        return result;
    }
}
