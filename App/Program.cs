
using KOP.Contract;

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace KOP.App;


internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        Application.Run(new LoginForm());
    }
}


public sealed class LoginForm : Form
{
    public LoginForm()
    {
        Text = "Вход — КОП ЛР №2";
        Size = new Size(390, 195);
        StartPosition = FormStartPosition.CenterScreen;

        Label label = new Label
        {
            Text = "Логин (guest / user / admin):",
            Left = 18,
            Top = 18,
            Width = 330
        };

        TextBox input = new TextBox
        {
            Left = 18,
            Top = 48,
            Width = 330,
            Text = "admin"
        };

        Button button = new Button
        {
            Text = "Войти",
            Left = 18,
            Top = 91,
            Width = 330,
            Height = 32
        };

        Controls.Add(label);
        Controls.Add(input);
        Controls.Add(button);

        AcceptButton = button;

        button.Click += (_, _) =>
        {
            // Получаем логин
            string login = input.Text
                .Trim()
                .ToLowerInvariant();

            // Проверяем правильность логина
            if (login != "guest" &&
                login != "user" &&
                login != "admin")
            {
                MessageBox.Show(
                    "Введите guest, user или admin"
                );

                return;
            }

            Hide();

            using (MainForm main = new MainForm(login))
            {
                main.ShowDialog();
            }

            Close();
        };
    }
}


// Главное окно приложения
public sealed class MainForm : Form
{
    // Элемент для отображения вкладок
    private readonly TabControl tabs = new TabControl
    {
        Dock = DockStyle.Fill
    };

    // Главное меню программы
    private readonly MenuStrip menu = new MenuStrip();

    // Пункт меню "Справочники"
    private readonly ToolStripMenuItem dirs =
        new ToolStripMenuItem("Справочники");

    private readonly ToolStripMenuItem reports =
        new ToolStripMenuItem("Отчёты");


    public MainForm(string login)
    {
        // Настройка главного окна
        Text = $"КОП — ЛР №3 — Вариант 8 — {login}";
        Size = new Size(980, 650);
        StartPosition = FormStartPosition.CenterScreen;

        // Добавляем разделы в главное меню
        menu.Items.Add(dirs);
        menu.Items.Add(reports);

        //////////
        if (login == "admin")
        {
            // Создаём пункт меню
            ToolStripMenuItem extensions =
                new ToolStripMenuItem("Расширения (ЛР №3)");

            // Обработка нажатия на пункт меню
            extensions.Click += (_, _) =>
            {
                // Создаём форму расширений
                using (ExtensionsForm form = new ExtensionsForm())
                {
                    // Открываем окно расширений
                    form.ShowDialog(this);
                }
            };

            // Добавляем расширения в меню "Отчёты"
            reports.DropDownItems.Add(extensions);
        }


        // Добавляем вкладки и меню на форму
        Controls.Add(tabs);
        Controls.Add(menu);

        // Указываем главное меню окна
        MainMenuStrip = menu;


        // Закрытие вкладки двойным нажатием мыши
        tabs.MouseDoubleClick += (_, _) =>
        {
            // Проверяем наличие выбранной вкладки
            if (tabs.SelectedTab != null)
            {
                // Получаем выбранную вкладку
                TabPage page = tabs.SelectedTab;

                // Удаляем вкладку из списка
                tabs.TabPages.Remove(page);

                // Освобождаем ресурсы вкладки
                page.Dispose();
            }
        };


        // Определяем уровень доступа пользователя
        int level;

        if (login == "admin")
        {
            // Администратор — полный доступ
            level = 3;
        }
        else if (login == "user")
        {
            // Обычный пользователь
            level = 2;
        }
        else
        {
            // Гость
            level = 1;
        }


        // Загружаем плагины приложения
        try
        {
            // Получаем список всех найденных плагинов
            IEnumerable<IExtension> extensions = LoadExtensions();

            // Отбираем плагины по уровню доступа
            IEnumerable<IExtension> availableExtensions =
                extensions
                    .Where(extension =>
                        extension.RequiredLevel <= level)
                    .OrderBy(extension =>
                        extension.RequiredLevel);


            // Перебираем доступные плагины
            foreach (IExtension extension in availableExtensions)
            {
                // Создаём пункт меню для плагина
                ToolStripMenuItem item =
                    new ToolStripMenuItem(extension.Title);

                // При нажатии открываем плагин
                item.Click += (_, _) =>
                {
                    Open(extension);
                };


                // Проверяем, является ли плагин отчётом
                if (extension.IsReport)
                {
                    // Добавляем в меню "Отчёты"
                    reports.DropDownItems.Add(item);
                }
                else
                {
                    // Добавляем в меню "Справочники"
                    dirs.DropDownItems.Add(item);
                }
            }
        }
        catch (Exception ex)
        {
            // Показываем сообщение об ошибке
            MessageBox.Show(
                ex.Message,
                "Ошибка загрузки компонентов"
            );
        }
    }


    // Метод открытия плагина во вкладке
    private void Open(IExtension extension)
    {
        // Ищем уже открытую вкладку этого плагина
        TabPage? found = tabs.TabPages
            .Cast<TabPage>()
            .FirstOrDefault(page =>
                page.Name == extension.Id
            );

        // Если вкладка уже открыта
        if (found != null)
        {
            // Переключаемся на неё
            tabs.SelectedTab = found;

            return;
        }


        // Создаём новую вкладку
        TabPage page = new TabPage(extension.Title)
        {
            Name = extension.Id
        };

        // Получаем визуальный компонент плагина
        UserControl control = extension.CreateControl();

        // Растягиваем компонент на всю вкладку
        control.Dock = DockStyle.Fill;

        // Добавляем компонент на вкладку
        page.Controls.Add(control);

        // Добавляем вкладку в главное окно
        tabs.TabPages.Add(page);

        // Делаем вкладку активной
        tabs.SelectedTab = page;
    }


    // Метод динамической загрузки плагинов
    private static IEnumerable<IExtension> LoadExtensions()
    {
        // Получаем путь к файлу конфигурации
        string configPath = Path.Combine(
            AppContext.BaseDirectory,
            "plugins.config"
        );

        // По умолчанию ищем плагины
        // в папке с приложением
        string folder = ".";


        // Проверяем существование конфигурационного файла
        if (File.Exists(configPath))
        {
            // Читаем все строки файла
            string[] lines = File.ReadAllLines(configPath);

            // Ищем строку PluginDirectory=
            string? line = lines.FirstOrDefault(
                value => value.StartsWith("PluginDirectory=")
            );

            // Если строка найдена
            if (line != null)
            {
                // Получаем название папки с плагинами
                folder = line
                    .Substring("PluginDirectory=".Length)
                    .Trim();
            }
        }


        // Формируем полный путь к папке с DLL
        string directory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                folder
            )
        );


        // Проверяем существование папки
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException(directory);
        }


        // Создаём список найденных плагинов
        List<IExtension> found = new List<IExtension>();

        // Получаем все DLL-файлы плагинов
        string[] dllFiles = Directory.GetFiles(
            directory,
            "*Plugin.dll"
        );


        // Перебираем найденные DLL
        foreach (string dll in dllFiles)
        {
            // Загружаем DLL во время выполнения программы
            Assembly assembly = Assembly.LoadFrom(dll);

            // Получаем все типы из загруженной сборки
            Type[] types = assembly.GetTypes();


            // Перебираем типы
            foreach (Type type in types)
            {
                // Проверяем, реализует ли тип
                // интерфейс IExtension
                bool implementsInterface =
                    typeof(IExtension).IsAssignableFrom(type);

                // Проверяем, является ли тип классом
                bool isClass = type.IsClass;

                // Проверяем, что класс не абстрактный
                bool isNotAbstract = !type.IsAbstract;


                // Если класс подходит под требования
                if (implementsInterface &&
                    isClass &&
                    isNotAbstract)
                {
                    // Создаём объект найденного класса
                    object? instance =
                        Activator.CreateInstance(type);

                    // Проверяем, что объект реализует IExtension
                    if (instance is IExtension extension)
                    {
                        // Добавляем плагин в список
                        found.Add(extension);
                    }
                }
            }
        }


        // Проверяем, найдены ли плагины
        if (found.Count == 0)
        {
            throw new InvalidOperationException(
                "Компоненты не найдены. " +
                "Проверьте plugins.config и DLL."
            );
        }

        // Возвращаем список найденных плагинов
        return found;
    }
}
