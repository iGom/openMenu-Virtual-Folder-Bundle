using System.Windows;

namespace GDMENUCardManager
{
    public partial class AppearanceWindow : Window
    {
        public AppearanceWindow(MainWindow main)
        {
            InitializeComponent();
            DataContext = main;
        }
    }
}
