
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

using KOP.ReportContracts;
using KOP.Storage;

namespace KOP.App;


public sealed class ExtensionsForm : Form
{
    // Выпадающий список плагинов для документов с фотографиями
    private readonly ComboBox photos = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Left = 20,
        Top = 65,
        Width = 220
    };

    private readonly ComboBox chart = new ComboBox
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Left = 20,
        Top = 180,
        Width = 220
    };

    // Словарь плагинов
    private readonly Dictionary<string, IReportDocumentWithContextImagesContract>
        photoPlugins =
            new Dictionary<string, IReportDocumentWithContextImagesContract>();

    private readonly Dictionary<string, IReportDocumentWithChartBarContract>
        chartPlugins =
            new Dictionary<string, IReportDocumentWithChartBarContract>();


    // Конструктор формы
    public ExtensionsForm()
    {
        Text = "Отчёты → Расширения (ЛР №3, вариант 8)";
        Size = new System.Drawing.Size(540, 340);
        StartPosition = FormStartPosition.CenterParent;



        Label photosLabel = new Label
        {
            Text = "Фотографии сотрудников — документ Word",
            Left = 20,
            Top = 30,
            Width = 460
        };

        Label chartLabel = new Label
        {
            Text = "Навыки сотрудников — гистограмма Excel",
            Left = 20,
            Top = 145,
            Width = 460
        };

        Controls.Add(photosLabel);
        Controls.Add(chartLabel);

        Controls.Add(photos);
        Controls.Add(chart);


        Button savePhotosButton = new Button
        {
            Text = "Сохранить фотографии",
            Left = 255,
            Top = 64,
            Width = 230,
            Height = 30
        };

        Button saveChartButton = new Button
        {
            Text = "Сохранить диаграмму",
            Left = 255,
            Top = 179,
            Width = 230,
            Height = 30
        };

        Controls.Add(savePhotosButton);
        Controls.Add(saveChartButton);


        // Загружаем плагины создания документов
        try
        {
            LoadPlugins();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Ошибка плагинов"
            );
        }


        // Обработчик нажатия кнопки сохранения фотографий
        savePhotosButton.Click += async (_, _) =>
        {
            await SavePhotos();
        };

        saveChartButton.Click += async (_, _) =>
        {
            await SaveChart();
        };
    }


    // Метод динамической загрузки плагинов
    private void LoadPlugins()
    {
        // Получаем папку, в которой находится приложение
        string folder = AppContext.BaseDirectory;

        // Находим все DLL-файлы плагинов
        string[] pluginFiles = Directory.GetFiles(
            folder,
            "*Plugin.dll"
        );


        // Перебираем найденные DLL
        foreach (string file in pluginFiles)
        {
            // Загружаем DLL во время выполнения программы
            Assembly assembly = Assembly.LoadFrom(file);

            // Получаем все типы из сборки
            Type[] types = assembly.GetTypes();


            // Перебираем классы из DLL
            foreach (Type type in types)
            {
                // Проверяем, что тип является классом
                bool isClass = type.IsClass;

                // Проверяем, что класс не абстрактный
                bool isNotAbstract = !type.IsAbstract;

                // Проверяем наличие конструктора без параметров
                bool hasEmptyConstructor =
                    type.GetConstructor(Type.EmptyTypes) != null;


                // Если класс не подходит — пропускаем его
                if (!isClass ||
                    !isNotAbstract ||
                    !hasEmptyConstructor)
                {
                    continue;
                }


                // Проверяем, реализует ли класс контракт
                // для создания документов с фотографиями
                bool supportsImages =
                    typeof(IReportDocumentWithContextImagesContract)
                        .IsAssignableFrom(type);

                if (supportsImages)
                {
                    // Создаём объект плагина
                    object? instance = Activator.CreateInstance(type);

                    // Проверяем, что объект реализует нужный контракт
                    if (instance is IReportDocumentWithContextImagesContract
                        photoPlugin)
                    {
                        // Сохраняем плагин по его формату документа
                        photoPlugins[photoPlugin.DocumentFormat] =
                            photoPlugin;
                    }
                }


                // Проверяем, реализует ли класс контракт
                // для создания документов с диаграммами
                bool supportsChart =
                    typeof(IReportDocumentWithChartBarContract)
                        .IsAssignableFrom(type);

                if (supportsChart)
                {
                    // Создаём объект плагина
                    object? instance = Activator.CreateInstance(type);

                    // Проверяем, что объект реализует нужный контракт
                    if (instance is IReportDocumentWithChartBarContract
                        chartPlugin)
                    {
                        // Сохраняем плагин по его формату документа
                        chartPlugins[chartPlugin.DocumentFormat] =
                            chartPlugin;
                    }
                }
            }
        }


        // Добавляем форматы документов с фотографиями
        // в первый выпадающий список
        foreach (string format in photoPlugins.Keys)
        {
            photos.Items.Add(format);
        }


        // Добавляем форматы документов с диаграммами
        // во второй выпадающий список
        foreach (string format in chartPlugins.Keys)
        {
            chart.Items.Add(format);
        }


        // Выбираем первый доступный формат фотографий
        if (photos.Items.Count > 0)
        {
            photos.SelectedIndex = 0;
        }

        // Выбираем первый доступный формат диаграммы
        if (chart.Items.Count > 0)
        {
            chart.SelectedIndex = 0;
        }
    }


    // Метод создания Word-документа с фотографиями
    private async Task SavePhotos()
    {
        // Проверяем, выбран ли формат документа
        if (photos.SelectedItem is not string format)
        {
            MessageBox.Show("Плагин фотографий не найден");
            return;
        }


        // Получаем всех сотрудников из базы
        var employees = Database.Employees();

        // Выбираем пути к существующим фотографиям
        List<string> files = employees
            .Where(employee =>
                !string.IsNullOrWhiteSpace(employee.PhotoPath) &&
                File.Exists(employee.PhotoPath))
            .Select(employee => employee.PhotoPath!)
            .ToList();


        // Если фотографий нет
        if (files.Count == 0)
        {
            MessageBox.Show(
                "Сначала добавьте сотрудникам фотографии " +
                "в разделе Сотрудники."
            );

            return;
        }


        // Создаём окно выбора места сохранения Word-файла
        using (SaveFileDialog dialog = new SaveFileDialog())
        {
            dialog.Filter = "Word (*.docx)|*.docx";

            dialog.FileName = "Фотографии_сотрудников.docx";


            // Если пользователь отменил сохранение
            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }


            try
            {
                // Преобразуем фотографии в массивы байтов
                List<byte[]> images = files
                    .Select(File.ReadAllBytes)
                    .ToList();


                // Получаем выбранный плагин
                IReportDocumentWithContextImagesContract plugin =
                    photoPlugins[format];


                // Вызываем метод создания Word-документа
                await plugin.CreateDocumentAsync(
                    dialog.FileName,
                    "Фотографии сотрудников",
                    images
                );


                // Сообщаем об успешном сохранении
                MessageBox.Show(
                    "Документ сохранён: " + dialog.FileName
                );
            }
            catch (Exception ex)
            {
                // Показываем ошибку сохранения
                MessageBox.Show(
                    ex.Message,
                    "Ошибка сохранения"
                );
            }
        }
    }


    // Метод создания Excel-документа с диаграммой
    private async Task SaveChart()
    {
        // Проверяем, выбран ли формат документа
        if (chart.SelectedItem is not string format)
        {
            MessageBox.Show("Плагин диаграммы не найден");
            return;
        }


        // Получаем сотрудников из базы
        var employees = Database.Employees();


        // Группируем сотрудников по навыкам
        // и подсчитываем количество сотрудников
        var data = employees
            .GroupBy(employee => employee.Skill)
            .OrderBy(group => group.Key)
            .Select(group => (
                Parameter: group.Key,
                Value: (double)group.Count()
            ))
            .ToList();


        // Если данных нет
        if (data.Count == 0)
        {
            MessageBox.Show(
                "Сначала добавьте сотрудников и навыки."
            );

            return;
        }


        // Создаём окно сохранения Excel-файла
        using (SaveFileDialog dialog = new SaveFileDialog())
        {
            dialog.Filter = "Excel (*.xlsx)|*.xlsx";

            dialog.FileName = "Навыки_сотрудников.xlsx";


            // Если пользователь отменил сохранение
            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }


            try
            {
                // Получаем выбранный плагин диаграммы
                IReportDocumentWithChartBarContract plugin =
                    chartPlugins[format];


                // Создаём Excel-документ с диаграммой
                await plugin.CreateDocumentAsync(
                    dialog.FileName,
                    "Отчёт по навыкам сотрудников",
                    "Количество сотрудников по навыкам",
                    "Сотрудники",
                    data
                );


                // Сообщаем об успешном сохранении
                MessageBox.Show(
                    "Документ сохранён: " + dialog.FileName
                );
            }
            catch (Exception ex)
            {
                // Показываем ошибку сохранения
                MessageBox.Show(
                    ex.Message,
                    "Ошибка сохранения"
                );
            }
        }
    }
}
