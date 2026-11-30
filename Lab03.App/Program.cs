namespace KpzDemo;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        using var form = new DemoForm("ЛР3. Одинак");
        if (args.Contains("--self-test"))
        {
            Demo.Check();
            return 0;
        }
        Application.Run(form);
        return 0;
    }
}

internal sealed class DemoForm : Form
{
    public DemoForm(string title)
    {
        Text = title;
        ClientSize = new Size(850, 600);
        MinimumSize = new Size(700, 500);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 11);
        StartPosition = FormStartPosition.CenterScreen;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        Controls.Add(tabs);
        Demo.Setup(tabs);
    }
}

internal sealed class PanelView
{
    public PanelView(TabControl tabs, string name, string instructions)
    {
        var page = new TabPage(name) { Padding = new Padding(12) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var hint = new Label { Text = instructions, AutoSize = true, Padding = new Padding(3, 5, 3, 10) };
        Actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        Output = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        layout.Controls.Add(hint, 0, 0);
        layout.Controls.Add(Actions, 0, 1);
        layout.Controls.Add(Output, 0, 2);
        page.Controls.Add(layout);
        tabs.TabPages.Add(page);
    }

    public FlowLayoutPanel Actions { get; }
    public TextBox Output { get; }

    public void Button(string caption, Action action)
    {
        var button = new Button { Text = caption, AutoSize = true };
        button.Click += (_, _) =>
        {
            try { action(); }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException)
            {
                Output.Text = ex.Message;
            }
        };
        Actions.Controls.Add(button);
    }

    public ComboBox Choose(params string[] values)
    {
        var control = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 205 };
        control.Items.AddRange(values);
        control.SelectedIndex = 0;
        Actions.Controls.Add(control);
        return control;
    }

    public TextBox Field(string hint, int width = 145)
    {
        var control = new TextBox { PlaceholderText = hint, Width = width };
        Actions.Controls.Add(control);
        return control;
    }

    public static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
