using KOP.Components;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace KOP.Demo;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private readonly SingleCheckedList choices = new()
    {
        Location = new(20, 115),
        Size = new(440, 185)
    };

    private readonly TextBox input = new()
    {
        Location = new(20, 70),
        Size = new(295, 30),
        PlaceholderText = "Введите новый элемент"
    };

    private readonly Label status = new()
    {
        Location = new(20, 415),
        Size = new(440, 30),
        Text = "Выбрано: ничего"
    };

    public MainForm()
    {
        Text = "КОП — лабораторная №1 — вариант 8 (на оценку 3)";
        ClientSize = new(480, 460);
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(new Label
        {
            Text = "CheckedListBox: только одна галочка",
            Location = new(20, 20),
            AutoSize = true,
            Font = new Font("Segoe UI", 11, FontStyle.Bold)
        });

        Controls.Add(input);
        Controls.Add(choices);
        Controls.Add(status);

        // Демонстрация заполнения через публичное свойство Items 
        choices.Items.AddRange(new object[] { "Первый", "Второй", "Третий", "Четвёртый" });
        choices.ValueChanged += (_, _) => UpdateStatus();

        Controls.Add(MakeButton("Добавить", 325, 68, 135, () =>
        {
            string value = input.Text.Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                MessageBox.Show("Введите название элемента.", "Пустое значение",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Не допускаем повторов, чтобы выбранное значение было однозначным.
            foreach (object item in choices.Items)
            {
                if (string.Equals(item?.ToString(), value, StringComparison.Ordinal))
                {
                    MessageBox.Show("Такой элемент уже есть в списке.", "Повтор",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            choices.Items.Add(value);
            input.Clear();
            input.Focus();
            UpdateStatus();
        }));

        Controls.Add(MakeButton("Очистить список", 20, 315, 215, () =>
            choices.ClearItems()));

        Controls.Add(MakeButton("Заполнить примером", 245, 315, 215, () =>
        {
            choices.ClearItems();
            choices.Items.AddRange(new object[] { "Первый", "Второй", "Третий", "Четвёртый" });
            UpdateStatus();
        }));

        Controls.Add(MakeButton("Выбрать «Второй»", 20, 365, 215, () =>
            choices.SelectedValue = "Второй"));

        Controls.Add(MakeButton("Снять выбор", 245, 365, 215, () =>
            choices.SelectedValue = ""));

        // Enter в поле ввода добавляет элемент.
        input.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                foreach (Control control in Controls)
                    if (control is Button button && button.Text == "Добавить")
                    {
                        button.PerformClick();
                        break;
                    }
            }
        };
    }

    private void UpdateStatus() => status.Text = "Выбрано: " +
        (choices.SelectedValue == "" ? "ничего" : choices.SelectedValue);

    private static Button MakeButton(string text, int x, int y, int width, Action action)
    {
        var button = new Button
        {
            Text = text,
            Location = new(x, y),
            Size = new(width, 35)
        };
        button.Click += (_, _) => action();
        return button;
    }
}
