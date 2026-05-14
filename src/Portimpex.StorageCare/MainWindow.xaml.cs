using System.Windows;
using Portimpex.StorageCare.ViewModels;

namespace Portimpex.StorageCare;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
