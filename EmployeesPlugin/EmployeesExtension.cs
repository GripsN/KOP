
using KOP.Contract;
using KOP.Storage;
using KOP.Components;

using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace KOP.EmployeesPlugin;


// Класс плагина сотрудников.
// Реализует интерфейс IExtension.
public sealed class EmployeesExtension : IExtension
{
    // Уникальный идентификатор плагина
    public string Id => "employees";

    // Название плагина в меню
    public string Title => "Сотрудники";

    // Это не отчёт, а справочник
    public bool IsReport => false;

    // Минимальный уровень доступа — user (2)
    public int RequiredLevel => 2;

    // Создаём интерфейс плагина
    public UserControl CreateControl()
    {
        return new EmployeesControl();
    }
}


// Визуальный компонент со списком сотрудников
public sealed class EmployeesControl : UserControl
{
    // Таблица сотрудников
    private readonly DataGridView grid = new DataGridView
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false
    };

    // Контекстное меню
    private readonly ContextMenuStrip menu =
        new ContextMenuStrip();


    public EmployeesControl()
    {
        // Добавляем таблицу на компонент
        Controls.Add(grid);

        // Создаём колонки таблицы
        grid.Columns.Add("Id", "ID");
        grid.Columns[0].Visible = false;

        grid.Columns.Add("FullName", "ФИО");
        grid.Columns.Add("Skill", "Навык");
        grid.Columns.Add("Phone", "Телефон");

        // Колонки растягиваются по ширине таблицы
        grid.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;


        // Кнопка добавления сотрудника
        menu.Items.Add(
            "Добавить (Ctrl+A)",
            null,
            (_, _) =>
            {
                Edit(null);
            }
        );

        // Кнопка изменения сотрудника
        menu.Items.Add(
            "Изменить (Ctrl+U)",
            null,
            (_, _) =>
            {
                Edit(Selected());
            }
        );

        // Кнопка удаления сотрудника
        menu.Items.Add(
            "Удалить (Ctrl+D)",
            null,
            (_, _) =>
            {
                Delete();
            }
        );

        // Привязываем контекстное меню к таблице
        grid.ContextMenuStrip = menu;


        // Обработка горячих клавиш
        KeyDown += KeysHandler;
        grid.KeyDown += KeysHandler;

        grid.PreviewKeyDown += (_, e) =>
        {
            if (e.Control)
            {
                e.IsInputKey = true;
            }
        };

        // Загружаем сотрудников из базы
        LoadData();
    }


    // Обработка сочетаний клавиш Ctrl+A, Ctrl+U, Ctrl+D
    private void KeysHandler(object? sender, KeyEventArgs e)
    {
        // Проверяем, зажат ли Ctrl
        if (!e.Control)
        {
            return;
        }

        if (e.KeyCode == Keys.A)
        {
            // Добавление сотрудника
            Edit(null);
        }
        else if (e.KeyCode == Keys.U)
        {
            // Редактирование сотрудника
            Edit(Selected());
        }
        else if (e.KeyCode == Keys.D)
        {
            // Удаление сотрудника
            Delete();
        }
        else
        {
            return;
        }

        // Подавляем стандартную обработку клавиши
        e.SuppressKeyPress = true;
    }


    // Получение выбранного сотрудника
    private Employee? Selected()
    {
        // Если строка не выбрана
        if (grid.CurrentRow == null)
        {
            return null;
        }

        // Получаем ID выбранного сотрудника
        long id = Convert.ToInt64(
            grid.CurrentRow.Cells[0].Value
        );

        // Ищем сотрудника с этим ID в базе
        Employee? employee = Database.Employees()
            .FirstOrDefault(x => x.Id == id);

        return employee;
    }


    // Загрузка сотрудников из базы данных
    private void LoadData()
    {
        // Очищаем таблицу
        grid.Rows.Clear();

        // Получаем сотрудников из базы
        foreach (Employee employee in Database.Employees())
        {
            // Добавляем сотрудника в таблицу
            grid.Rows.Add(
                employee.Id,
                employee.FullName,
                employee.Skill,
                employee.Phone
            );
        }
    }


    // Добавление или редактирование сотрудника
    private void Edit(Employee? employee)
    {
        // Открываем форму сотрудника
        using (EmployeeForm form = new EmployeeForm(employee))
        {
            // Если пользователь сохранил изменения
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                // Обновляем таблицу
                LoadData();
            }
        }
    }


    // Удаление сотрудника
    private void Delete()
    {
        // Получаем выбранного сотрудника
        Employee? employee = Selected();

        if (employee == null)
        {
            return;
        }

        // Спрашиваем подтверждение удаления
        DialogResult result = MessageBox.Show(
            $"Удалить {employee.FullName}?",
            "Подтверждение",
            MessageBoxButtons.YesNo
        );

        if (result != DialogResult.Yes)
        {
            return;
        }

        // Удаляем сотрудника из базы
        Database.DeleteEmployee(employee.Id);

        // Обновляем таблицу
        LoadData();
    }
}


// Форма добавления и редактирования сотрудника
public sealed class EmployeeForm : Form
{
    // Поле ФИО
    private readonly TextBox name = new TextBox
    {
        Dock = DockStyle.Fill
    };

    // Поле телефона с маской
    private readonly MaskedTextBox phone = new MaskedTextBox
    {
        Mask = "0-000-00-00",
        Dock = DockStyle.Fill
    };

    // Компонент из первой лабораторной
    private readonly SingleCheckedList skills =
        new SingleCheckedList
        {
            Dock = DockStyle.Fill
        };

    // Поле для фотографии
    private readonly PictureBox picture = new PictureBox
    {
        SizeMode = PictureBoxSizeMode.Zoom,
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.FixedSingle
    };

    // Сотрудник, которого редактируем
    private readonly Employee? employee;

    // Путь к фотографии
    private string? photo;

    // Были ли изменения в форме
    private bool dirty;

    // Сохранены ли изменения
    private bool saved;


    public EmployeeForm(Employee? employeeToEdit)
    {
        // Запоминаем сотрудника
        employee = employeeToEdit;

        // Получаем путь к фотографии
        photo = employeeToEdit?.PhotoPath;

        // Определяем название окна
        if (employeeToEdit == null)
        {
            Text = "Добавление сотрудника";
        }
        else
        {
            Text = "Редактирование сотрудника";
        }

        Size = new Size(560, 590);
        StartPosition = FormStartPosition.CenterParent;


        // Создаём таблицу для размещения полей
        TableLayoutPanel table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 6,
            Padding = new Padding(12)
        };

        // Настройка ширины столбцов
        table.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 140)
        );

        table.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100)
        );


        // Настройка высоты строк
        table.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 38)
        );

        table.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 38)
        );

        table.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 135)
        );

        table.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 190)
        );

        table.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 40)
        );

        table.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 45)
        );


        // Надпись "ФИО"
        Label nameLabel = new Label
        {
            Text = "ФИО",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        table.Controls.Add(nameLabel, 0, 0);
        table.Controls.Add(name, 1, 0);


        // Надпись "Телефон"
        Label phoneLabel = new Label
        {
            Text = "Телефон",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        table.Controls.Add(phoneLabel, 0, 1);
        table.Controls.Add(phone, 1, 1);


        // Надпись "Навык"
        Label skillLabel = new Label
        {
            Text = "Навык (ЛР №1)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        table.Controls.Add(skillLabel, 0, 2);
        table.Controls.Add(skills, 1, 2);


        // Надпись "Фотография"
        Label photoLabel = new Label
        {
            Text = "Фотография",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        table.Controls.Add(photoLabel, 0, 3);
        table.Controls.Add(picture, 1, 3);


        // Кнопка выбора фотографии
        Button pick = new Button
        {
            Text = "Выбрать фото...",
            Dock = DockStyle.Fill
        };

        pick.Click += (_, _) =>
        {
            // Открываем диалог выбора файла
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter =
                    "Изображения|*.png;*.jpg;*.jpeg;*.bmp";

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    // Сохраняем путь к выбранной фотографии
                    photo = dialog.FileName;

                    // Показываем фотографию
                    ShowPhoto();

                    // Отмечаем, что данные изменились
                    dirty = true;
                }
            }
        };

        table.Controls.Add(pick, 1, 4);


        // Кнопка сохранения
        Button saveButton = new Button
        {
            Text = "Сохранить",
            Dock = DockStyle.Fill
        };

        saveButton.Click += (_, _) =>
        {
            Save();
        };

        table.Controls.Add(saveButton, 1, 5);

        // Добавляем таблицу на форму
        Controls.Add(table);


        // Заполняем список навыков из базы
        foreach (string skill in Database.Skills())
        {
            skills.Items.Add(skill);
        }


        // Если редактируем сотрудника,
        // заполняем форму его данными
        if (employeeToEdit != null)
        {
            name.Text = employeeToEdit.FullName;
            phone.Text = employeeToEdit.Phone;

            skills.SelectedValue = employeeToEdit.Skill;

            ShowPhoto();
        }


        // Отслеживаем изменение ФИО
        name.TextChanged += (_, _) =>
        {
            dirty = true;
        };

        // Отслеживаем изменение телефона
        phone.TextChanged += (_, _) =>
        {
            dirty = true;
        };

        // Отслеживаем изменение навыка
        skills.ValueChanged += (_, _) =>
        {
            dirty = true;
        };


        // Обработка закрытия формы
        FormClosing += (_, e) =>
        {
            // Если есть несохранённые изменения
            if (!saved && dirty)
            {
                DialogResult result = MessageBox.Show(
                    "Закрыть без сохранения изменений?",
                    "Внимание",
                    MessageBoxButtons.YesNo
                );

                // Если пользователь отказался,
                // отменяем закрытие формы
                if (result != DialogResult.Yes)
                {
                    e.Cancel = true;
                }
            }
        };
    }


    // Отображение фотографии
    private void ShowPhoto()
    {
        try
        {
            // Проверяем, указан ли путь
            // и существует ли файл
            if (!string.IsNullOrEmpty(photo) &&
                File.Exists(photo))
            {
                // Загружаем изображение
                using (Image image = Image.FromFile(photo))
                {
                    // Освобождаем старое изображение
                    picture.Image?.Dispose();

                    // Создаём копию нового изображения
                    picture.Image = new Bitmap(image);
                }
            }
        }
        catch
        {
            // Если фотографию не удалось открыть
            picture.Image = null;
        }
    }


    ////////////////////////////////////////// Сохранение сотрудника
    private void Save()
    {
        // Проверяем заполнение обязательных полей
        if (string.IsNullOrWhiteSpace(name.Text) ||
            string.IsNullOrWhiteSpace(skills.SelectedValue) ||
            !phone.MaskCompleted)
        {
            MessageBox.Show(
                "Заполните ФИО, навык и телефон " +
                "формата X-XXX-XX-XX"
            );

            return;
        }

        // Путь к сохраняемой фотографии
        string? savedPhoto = photo;


        // Если фотография выбрана и файл существует
        if (!string.IsNullOrEmpty(photo) &&
            File.Exists(photo))
        {
            // Папка для хранения фотографий
            string folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "KOP_Lab2_Variant8",
                "photos"
            );

            // Создаём папку, если её нет
            Directory.CreateDirectory(folder);


            // Проверяем, находится ли фото
            // уже в папке приложения
            string fullPhotoPath = Path.GetFullPath(photo);

            string fullFolderPath = Path.GetFullPath(folder);

            bool photoIsInFolder = fullPhotoPath.StartsWith(
                fullFolderPath + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase
            );


            // Если фотография находится вне папки,
            // копируем её в папку приложения
            if (!photoIsInFolder)
            {
                // Генерируем уникальное имя файла
                string fileName =
                    Guid.NewGuid().ToString() +
                    Path.GetExtension(photo);

                // Полный путь к новой фотографии
                savedPhoto = Path.Combine(folder, fileName);

                // Копируем фотографию
                File.Copy(photo, savedPhoto);
            }
        }


        // Определяем ID сотрудника
        long employeeId;

        if (employee == null)
        {
            // Новый сотрудник
            employeeId = 0;
        }
        else
        {
            // Редактирование существующего сотрудника
            employeeId = employee.Id;
        }


        // Создаём объект сотрудника
        Employee employeeData = new Employee(
            employeeId,
            name.Text.Trim(),
            skills.SelectedValue,
            phone.Text,
            savedPhoto
        );


        // Сохраняем сотрудника в SQLite
        Database.Save(employeeData);

        // Отмечаем успешное сохранение
        saved = true;

        // Возвращаем результат OK
        DialogResult = DialogResult.OK;

        // Закрываем форму
        Close();
    }
}
