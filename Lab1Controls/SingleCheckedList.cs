using System.ComponentModel;
using System.Windows.Forms;

namespace KOP.Components;

/// <summary>Список, в котором можно отметить не более одного элемента.</summary>
public class SingleCheckedList : UserControl
{
    private readonly CheckedListBox list = new()
    {
        Dock = DockStyle.Fill,
        CheckOnClick = true
    };

    private bool updating;
    public event EventHandler? ValueChanged;

    public SingleCheckedList()
    {
        Controls.Add(list);
        Size = new(240, 180);

        list.ItemCheck += (_, e) =>
        {
            if (updating) return;
            updating = true;
            try
            {
                if (e.NewValue == CheckState.Checked)
                {
                    for (int i = 0; i < list.Items.Count; i++)
                        if (i != e.Index)
                            list.SetItemChecked(i, false);
                }
            }
            finally
            {
                updating = false;
            }

            // ItemCheck вызывается до фактического изменения галочки.
            if (IsHandleCreated)
                BeginInvoke((Action)(() => ValueChanged?.Invoke(this, EventArgs.Empty)));
        };
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public CheckedListBox.ObjectCollection Items => list.Items;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SelectedValue
    {
        get => list.CheckedItems.Count == 0
            ? ""
            : list.CheckedItems[0]?.ToString() ?? "";
        set
        {
            updating = true;
            try
            {
                bool selected = false;
                for (int i = 0; i < list.Items.Count; i++)
                {
                    bool match = !selected &&
                                 !string.IsNullOrEmpty(value) &&
                                 list.Items[i]?.ToString() == value;
                    list.SetItemChecked(i, match);
                    if (match) selected = true;
                }
            }
            finally
            {
                updating = false;
            }
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ClearItems()
    {
        list.Items.Clear();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }
}
