using System.Windows;

namespace LogicSimulator.Views;

public partial class MessageWindow : Window
{
    public MessageWindow(string title, string message)
    {
        InitializeComponent();
        HeaderText.Text = title;
        BodyText.Text = message;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
