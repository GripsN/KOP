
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


// Форма авторизации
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
            string login = input.Text.Trim().ToLowerInvariant();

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
    private readonly TabControl tabs = new TabControl
    {
        Dock = DockStyle.Fill
    };

    private readonly MenuStrip menu = new MenuStrip();

    private readonly ToolStripMenuItem dirs =
        new ToolStripMenuItem("Справочники");

    private readonly ToolStripMenuItem reports =
        new ToolStripMenuItem("Отчёты");


    public MainForm(string login)
    {
        Text = $"КОП — ЛР №2 — Вариант 8 — {login}";
        Size = new Size(980, 650);
        StartPosition = FormStartPosition.CenterScreen;

        menu.Items.Add(dirs);
        menu.Items.Add(reports);

        Controls.Add(tabs);
        Controls.Add(menu);

        MainMenuStrip = menu;

        tabs.MouseDoubleClick += (_, _) =>
        {
            if (tabs.SelectedTab != null)
            {
                TabPage page = tabs.SelectedTab;

                tabs.TabPages.Remove(page);

                page.Dispose();
            }
        };


        // РАЗГРАНИЧЕНИЕ ДОСТУПА

        int level;

        if (login == "admin")
        {
            level = 3;
        }
        else if (login == "user")
        {
            level = 2;
        }
        else
        {
            level = 1;
        }


        try
        {
            // ВЫЗОВ ЗАГРУЗКИ ПЛАГИНОВ
            // Вызываем LoadExtensions(),
            // который находит и загружает DLL-плагины.

            IEnumerable<IExtension> extensions =
                LoadExtensions();


            // ФИЛЬТРАЦИЯ ПО УРОВНЮ ДОСТУПА
            // Показываем только плагины,
            // разрешённые текущему пользователю.

            IEnumerable<IExtension> availableExtensions =
                extensions
                    .Where(extension =>
                        extension.RequiredLevel <= level)
                    .OrderBy(extension =>
                        extension.RequiredLevel);


            foreach (IExtension extension in availableExtensions)
            {
                ToolStripMenuItem item =
                    new ToolStripMenuItem(extension.Title);

                item.Click += (_, _) =>
                {
                    Open(extension);
                };


                // Разделяем плагины по пунктам меню
                if (extension.IsReport)
                {
                    reports.DropDownItems.Add(item);
                }
                else
                {
                    dirs.DropDownItems.Add(item);
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Ошибка загрузки компонентов"
            );
        }
    }


    // ОТКРЫТИЕ ПЛАГИНА
    // Этот метод создаёт вкладку для плагина
    // и отображает его интерфейс.

    private void Open(IExtension extension)
    {
        TabPage? found = tabs.TabPages
            .Cast<TabPage>()
            .FirstOrDefault(page =>
                page.Name == extension.Id
            );

        if (found != null)
        {
            tabs.SelectedTab = found;
            return;
        }

        TabPage page = new TabPage(extension.Title)
        {
            Name = extension.Id
        };


        // СОЗДАНИЕ ВИЗУАЛЬНОГО КОМПОНЕНТА
        // Метод CreateControl() объявлен в IExtension.
        // Каждый плагин возвращает свой UserControl.

        UserControl control = extension.CreateControl();

        control.Dock = DockStyle.Fill;

        page.Controls.Add(control);

        tabs.TabPages.Add(page);

        tabs.SelectedTab = page;
    }



    private static IEnumerable<IExtension> LoadExtensions()
    {
        // Получаем путь к конфигурации
        string configPath = Path.Combine(
            AppContext.BaseDirectory,
            "plugins.config"
        );

        string folder = ".";

        if (File.Exists(configPath))
        {
            string[] lines = File.ReadAllLines(configPath);

            string? line = lines.FirstOrDefault(
                value => value.StartsWith("PluginDirectory=")
            );

            if (line != null)
            {
                folder = line
                    .Substring("PluginDirectory=".Length)
                    .Trim();
            }
        }

        string directory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                folder
            )
        );

        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException(directory);
        }

        List<IExtension> found = new List<IExtension>();


        // ПОИСК DLL-ФАЙЛОВ
        // Программа ищет файлы,
        // названия которых заканчиваются на Plugin.dll.

        string[] dllFiles = Directory.GetFiles(
            directory,
            "*Plugin.dll"
        );


        foreach (string dll in dllFiles)
        {
            // 8. ДИНАМИЧЕСКАЯ ЗАГРУЗКА DLL
            // Assembly.LoadFrom() загружает библиотеку
            // во время выполнения программы.

            Assembly assembly = Assembly.LoadFrom(dll);


            // 9. РЕФЛЕКСИЯ
            // GetTypes() получает информацию
            // обо всех типах внутри DLL.

            Type[] types = assembly.GetTypes();


            foreach (Type type in types)
            {
                // ПРОВЕРКА ИНТЕРФЕЙСА
                // IsAssignableFrom() проверяет,
                // реализует ли класс интерфейс IExtension.

                bool implementsInterface =
                    typeof(IExtension).IsAssignableFrom(type);

                bool isClass = type.IsClass;

                bool isNotAbstract = !type.IsAbstract;


                if (implementsInterface &&
                    isClass &&
                    isNotAbstract)
                {
                    // ПОЗДНЕЕ СВЯЗЫВАНИЕ

                    object? instance =
                        Activator.CreateInstance(type);


                    // ⭐ 12. ДОБАВЛЕНИЕ ПЛАГИНА
                    // Проверяем, что созданный объект
                    // реализует интерфейс IExtension.
                    // Затем добавляем его в список.

                    if (instance is IExtension extension)
                    {
                        found.Add(extension);
                    }
                }
            }
        }


        if (found.Count == 0)
        {
            throw new InvalidOperationException(
                "Компоненты не найдены. " +
                "Проверьте plugins.config и DLL."
            );
        }

        return found;
    }
}
