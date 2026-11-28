namespace Nexus.Views;

public interface IView
{
    object? DataContext { get; set; }
}

public interface IView<out TViewModel> : IView { }
