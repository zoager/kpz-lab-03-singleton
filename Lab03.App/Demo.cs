namespace KpzDemo;

internal static class Demo
{
    public static void Setup(TabControl tabs)
    {
        var matrix = new PanelView(tabs, "Сумісність", "Демонстраційна таблиця груп ABO. Ліворуч донор, праворуч реципієнт.");
        var donor = matrix.Choose("O", "A", "B", "AB");
        var recipient = matrix.Choose("O", "A", "B", "AB");
        matrix.Button("Перевірити", () => matrix.Output.Text = DbManager.Instance.Describe(donor.Text, recipient.Text));

        var store = new PanelView(tabs, "Документи й журнал", "Збережіть результат або перегляньте спільний журнал дій.");
        store.Button("Зберегти результат", () =>
        {
            if (string.IsNullOrEmpty(matrix.Output.Text)) throw new InvalidOperationException("Спочатку виконайте перевірку на першій вкладці.");
            DocumentSaver.Instance.Save("result.txt", matrix.Output.Text);
            Logger.Instance.Write("Збережено результат");
            store.Output.Text = Path.Combine(DocumentSaver.Instance.Folder, "result.txt");
        });
        store.Button("Переглянути журнал", () =>
        {
            Logger.Instance.Write("Відкрито журнал");
            store.Output.Text = File.ReadAllText(Path.Combine(DocumentSaver.Instance.Folder, "actions.log"));
        });
        tabs.SelectedIndexChanged += (_, _) => Logger.Instance.Write($"Вкладка — {tabs.SelectedTab?.Text}");
        donor.SelectedIndexChanged += (_, _) => Logger.Instance.Write($"Донор — {donor.Text}");
        recipient.SelectedIndexChanged += (_, _) => Logger.Instance.Write($"Реципієнт — {recipient.Text}");
    }

    public static void Check()
    {
        PanelView.Expect(ReferenceEquals(DbManager.Instance, DbManager.Instance), "DbManager");
        PanelView.Expect(ReferenceEquals(Logger.Instance, Logger.Instance), "Logger");
        PanelView.Expect(ReferenceEquals(DocumentSaver.Instance, DocumentSaver.Instance), "DocumentSaver");
        PanelView.Expect(DbManager.Instance.Describe("O", "AB").Contains(": сумісні"), "Сумісна пара");
        PanelView.Expect(DbManager.Instance.Describe("AB", "O").Contains(": несумісні"), "Несумісна пара");
        PanelView.Expect(File.ReadAllText(Path.Combine(DocumentSaver.Instance.Folder, "actions.log")).Contains("AB → O"), "Дані журналу");
    }
}
