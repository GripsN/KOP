using KOP.Contract;
using KOP.Storage;
using System.Windows.Forms;

namespace KOP.SkillsPlugin;

public sealed class SkillsExtension : IExtension
{
    public string Id => "skills";
    public string Title => "Навыки";
    public bool IsReport => false;
    public int RequiredLevel => 1;
    public UserControl CreateControl() => new SkillsControl();
}

public sealed class SkillsControl : UserControl
{
    readonly DataGridView grid = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        MultiSelect = true,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        RowHeadersVisible = false
    };
    readonly List<string> original = new();
    bool loading;

    public SkillsControl()
    {
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(5) };
        var addButton = new Button { Text = "Добавить навык", AutoSize = true };
        var deleteButton = new Button { Text = "Удалить выбранное", AutoSize = true };
        toolbar.Controls.Add(addButton);
        toolbar.Controls.Add(deleteButton);
        Controls.Add(grid);
        Controls.Add(toolbar);

        grid.Columns.Add("Name", "Название навыка");
        grid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

        addButton.Click += (_, _) => AddRow();
        deleteButton.Click += (_, _) => Delete();
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Insert)
            {
                AddRow();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Delete && !grid.IsCurrentCellInEditMode)
            {
                Delete();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        };
        grid.CellEndEdit += (_, e) => SaveRow(e.RowIndex);
        grid.RowValidating += (_, e) =>
        {
            if (loading || e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var value = grid.Rows[e.RowIndex].Cells[0].Value?.ToString()?.Trim();
            if (string.IsNullOrEmpty(value))
            {
                // Для новой строки разрешаем отказаться от ввода, но не сохраняем пустое значение.
                if (e.RowIndex >= original.Count) return;
                e.Cancel = true;
                MessageBox.Show("Пустой навык сохранять нельзя");
            }
        };
        LoadData();
    }

    void AddRow()
    {
        // Не создаём вторую пустую строку, пока пользователь не заполнил первую.
        for (int i = original.Count; i < grid.Rows.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(grid.Rows[i].Cells[0].Value?.ToString()))
            {
                FocusRow(i);
                return;
            }
        }
        int index = grid.Rows.Add();
        FocusRow(index);
    }

    void FocusRow(int index)
    {
        grid.Focus();
        grid.ClearSelection();
        grid.CurrentCell = grid.Rows[index].Cells[0];
        grid.Rows[index].Selected = true;
        grid.BeginEdit(true);
    }

    void LoadData()
    {
        loading = true;
        try
        {
            grid.Rows.Clear();
            original.Clear();
            foreach (var name in Database.Skills())
            {
                grid.Rows.Add(name);
                original.Add(name);
            }
        }
        finally { loading = false; }
    }

    void SaveRow(int index)
    {
        if (loading || index < 0 || index >= grid.Rows.Count) return;
        var name = grid.Rows[index].Cells[0].Value?.ToString()?.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        try
        {
            if (index >= original.Count) Database.AddSkill(name);
            else if (original[index] != name) Database.UpdateSkill(original[index], name);
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка сохранения");
            LoadData();
        }
    }

    void Delete()
    {
        if (grid.IsCurrentCellInEditMode) grid.EndEdit();
        var indices = grid.SelectedRows.Cast<DataGridViewRow>()
            .Where(r => !r.IsNewRow)
            .Select(r => r.Index).Distinct().ToList();
        if (indices.Count == 0) return;
        if (MessageBox.Show("Удалить выбранные навыки?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Database.DeleteSkills(indices.Where(i => i < original.Count).Select(i => original[i]));
        LoadData();
    }
}
