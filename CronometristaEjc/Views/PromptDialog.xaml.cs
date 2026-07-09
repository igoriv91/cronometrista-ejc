using System.Windows;
using System.Windows.Input;

namespace CronometristaEjc.Views;

public partial class PromptDialog : Window
{
    public string Valor => TxtInput.Text;

    private PromptDialog(string titulo, string label, string inicial,
                         bool multiline, string okText)
    {
        InitializeComponent();
        TxtTitulo.Text = titulo;
        TxtLabel.Text = label;
        TxtInput.Text = inicial;
        BtnOk.Content = okText;

        if (multiline)
        {
            TxtInput.AcceptsReturn = true;
            TxtInput.TextWrapping = TextWrapping.Wrap;
            TxtInput.Height = 110;
            TxtInput.VerticalContentAlignment = VerticalAlignment.Top;
            TxtInput.VerticalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto;
        }

        Loaded += (_, _) => { TxtInput.Focus(); TxtInput.SelectAll(); };
    }

    /// <summary>Modal de texto. Retorna o texto (ou null se cancelado).</summary>
    public static string? Ask(Window owner, string titulo, string label,
                              string inicial = "", bool multiline = false, string okText = "OK")
    {
        var dlg = new PromptDialog(titulo, label, inicial, multiline, okText) { Owner = owner };
        return dlg.ShowDialog() == true ? dlg.Valor : null;
    }

    private void Header_Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    private void Cancelar_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
