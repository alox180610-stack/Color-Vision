using System;
using System.Windows.Input;

namespace TacticalColor.ViewModels
{
    public sealed class RelayCommand : ICommand
    {
        readonly Action<object?> _run;
        readonly Func<object?, bool>? _can;
        public RelayCommand(Action run, Func<bool>? can = null) : this(_ => run(), can == null ? null : _ => can()) { }
        public RelayCommand(Action<object?> run, Func<object?, bool>? can = null) { _run = run; _can = can; }
        public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
        public bool CanExecute(object? p) => _can?.Invoke(p) ?? true;
        public void Execute(object? p) => _run(p);
    }
}
