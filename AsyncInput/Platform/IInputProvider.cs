using System;

namespace AsyncInput.Platform
{
    public interface IInputProvider : IDisposable
    {
        string Name { get; }
        bool IsRunning { get; }
        void Start();
        void Stop();
        event Action<int, bool> OnKeyEvent;
    }
}
