using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TodoApp
{
    // Basis voor objecten die het scherm laten weten dat er iets veranderd is.
    public abstract class Observable : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void Notify([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
