
using Microsoft.Data.Sqlite;

using System;
using System.Collections.Generic;
using System.IO;

namespace KOP.Storage;


// Модель сотрудника.
// Record хранит данные об одном сотруднике.
public record Employee(
    long Id,
    string FullName,
    string Skill,
    string Phone,
    string? PhotoPath
);


// Класс для работы с базой данных SQLite
public static class Database
{
    // Путь к файлу базы данных
    private static readonly string DbPath = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData
        ),
        "KOP_Lab2_Variant8",
        "employees.db"
    );


    ///////////////////////////// Метод открытия подключения к базе данных
    public static SqliteConnection Open()
    {
        // Создаём папку для базы данных,
        // если она ещё не существует
        string directory = Path.GetDirectoryName(DbPath)!;

        Directory.CreateDirectory(directory);


        // Создаём подключение к SQLite
        SqliteConnection connection = new SqliteConnection(
            $"Data Source={DbPath}"
        );

        // Открываем подключение
        connection.Open();


        // Создаём SQL-команду
        using (SqliteCommand command = connection.CreateCommand())
        {
            // Создаём таблицы, если они ещё не существуют
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Skills
                (
                    Id INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Employees
                (
                    Id INTEGER PRIMARY KEY,
                    FullName TEXT NOT NULL,
                    Skill TEXT NOT NULL,
                    Phone TEXT NOT NULL,
                    PhotoPath TEXT
                );
            ";

            // Выполняем SQL-команду
            command.ExecuteNonQuery();
        }

        // Возвращаем открытое подключение
        return connection;
    }


    // Метод получения всех навыков
    public static List<string> Skills()
    {
        // Открываем подключение
        using (SqliteConnection connection = Open())
        {
            // Создаём SQL-команду
            using (SqliteCommand command = connection.CreateCommand())
            {
                // Запрос на получение навыков
                command.CommandText =
                    "SELECT Name FROM Skills ORDER BY Name";

                // Выполняем запрос и получаем результат
                using (SqliteDataReader reader = command.ExecuteReader())
                {
                    // Список навыков
                    List<string> skills = new List<string>();

                    // Читаем строки из результата
                    while (reader.Read())
                    {
                        // Получаем название навыка
                        string skillName = reader.GetString(0);

                        // Добавляем навык в список
                        skills.Add(skillName);
                    }

                    // Возвращаем список навыков
                    return skills;
                }
            }
        }
    }


    // Метод добавления нового навыка
    public static void AddSkill(string name)
    {
        // Открываем подключение
        using (SqliteConnection connection = Open())
        {
            // Создаём SQL-команду
            using (SqliteCommand command = connection.CreateCommand())
            {
                // SQL-запрос добавления навыка
                command.CommandText =
                    "INSERT INTO Skills(Name) VALUES($name)";

                // Передаём значение параметра
                command.Parameters.AddWithValue("$name", name);

                // Выполняем запрос
                command.ExecuteNonQuery();
            }
        }
    }


    // Метод изменения названия навыка
    public static void UpdateSkill(
        string oldName,
        string newName
    )
    {
        // Открываем подключение
        using (SqliteConnection connection = Open())
        {
            // Начинаем транзакцию
            using (SqliteTransaction transaction =
                connection.BeginTransaction())
            {
                // Создаём SQL-команду
                using (SqliteCommand command =
                    connection.CreateCommand())
                {
                    // Привязываем команду к транзакции
                    command.Transaction = transaction;

                    // Изменяем навык в двух таблицах
                    command.CommandText = @"
                        UPDATE Skills
                        SET Name = $new
                        WHERE Name = $old;

                        UPDATE Employees
                        SET Skill = $new
                        WHERE Skill = $old;
                    ";

                    // Старое название навыка
                    command.Parameters.AddWithValue(
                        "$old",
                        oldName
                    );

                    // Новое название навыка
                    command.Parameters.AddWithValue(
                        "$new",
                        newName
                    );

                    // Выполняем SQL-команды
                    command.ExecuteNonQuery();
                }

                // Подтверждаем изменения
                transaction.Commit();
            }
        }
    }


    // Метод удаления нескольких навыков
    public static void DeleteSkills(IEnumerable<string> names)
    {
        // Открываем подключение
        using (SqliteConnection connection = Open())
        {
            // Начинаем транзакцию
            using (SqliteTransaction transaction =
                connection.BeginTransaction())
            {
                // Перебираем названия навыков
                foreach (string name in names)
                {
                    // Создаём SQL-команду
                    using (SqliteCommand command =
                        connection.CreateCommand())
                    {
                        // Привязываем команду к транзакции
                        command.Transaction = transaction;

                        // SQL-запрос удаления навыка
                        command.CommandText =
                            "DELETE FROM Skills WHERE Name = $name";

                        // Передаём название навыка
                        command.Parameters.AddWithValue(
                            "$name",
                            name
                        );

                        // Выполняем удаление
                        command.ExecuteNonQuery();
                    }
                }

                // Подтверждаем удаление навыков
                transaction.Commit();
            }
        }
    }


    ///////////////////////////////////// Метод получения сотрудников.
    // Если skill == null, получаем всех сотрудников.
    // Если skill указан, получаем сотрудников с этим навыком.
    public static List<Employee> Employees(string? skill = null)
    {
        // Открываем подключение
        using (SqliteConnection connection = Open())
        {
            // Создаём SQL-команду
            using (SqliteCommand command = connection.CreateCommand())
            {
                // Основная часть SQL-запроса
                string sql = @"
                    SELECT
                        Id,
                        FullName,
                        Skill,
                        Phone,
                        PhotoPath
                    FROM Employees
                ";

                // Если навык указан, добавляем фильтрацию
                if (!string.IsNullOrWhiteSpace(skill))
                {
                    sql += " WHERE Skill = $skill";

                    // Передаём выбранный навык
                    command.Parameters.AddWithValue(
                        "$skill",
                        skill
                    );
                }

                // Сортировка сотрудников по ФИО
                sql += " ORDER BY FullName";

                // Устанавливаем SQL-запрос
                command.CommandText = sql;


                // Выполняем запрос
                using (SqliteDataReader reader =
                    command.ExecuteReader())
                {
                    // Список сотрудников
                    List<Employee> employees =
                        new List<Employee>();

                    // Читаем сотрудников из результата
                    while (reader.Read())
                    {
                        // ID сотрудника
                        long id = reader.GetInt64(0);

                        // ФИО сотрудника
                        string fullName = reader.GetString(1);

                        // Навык сотрудника
                        string employeeSkill = reader.GetString(2);

                        // Телефон сотрудника
                        string phone = reader.GetString(3);

                        // Путь к фотографии
                        string? photoPath;

                        if (reader.IsDBNull(4))
                        {
                            photoPath = null;
                        }
                        else
                        {
                            photoPath = reader.GetString(4);
                        }


                        // Создаём объект сотрудника
                        Employee employee = new Employee(
                            id,
                            fullName,
                            employeeSkill,
                            phone,
                            photoPath
                        );

                        // Добавляем сотрудника в список
                        employees.Add(employee);
                    }

                    // Возвращаем сотрудников
                    return employees;
                }
            }
        }
    }


    // Метод добавления или изменения сотрудника
    public static void Save(Employee employee)
    {
        // Открываем подключение
        using (SqliteConnection connection = Open())
        {
            // Создаём SQL-команду
            using (SqliteCommand command = connection.CreateCommand())
            {
                // Если ID равен нулю,
                // добавляем нового сотрудника
                if (employee.Id == 0)
                {
                    command.CommandText = @"
                        INSERT INTO Employees
                        (
                            FullName,
                            Skill,
                            Phone,
                            PhotoPath
                        )
                        VALUES
                        (
                            $name,
                            $skill,
                            $phone,
                            $photo
                        )
                    ";
                }
                else
                {
                    // Если ID не равен нулю,
                    // изменяем существующего сотрудника
                    command.CommandText = @"
                        UPDATE Employees
                        SET
                            FullName = $name,
                            Skill = $skill,
                            Phone = $phone,
                            PhotoPath = $photo
                        WHERE Id = $id
                    ";
                }


                // Передаём ФИО сотрудника
                command.Parameters.AddWithValue(
                    "$name",
                    employee.FullName
                );

                // Передаём навык сотрудника
                command.Parameters.AddWithValue(
                    "$skill",
                    employee.Skill
                );

                // Передаём телефон сотрудника
                command.Parameters.AddWithValue(
                    "$phone",
                    employee.Phone
                );

                // Передаём путь к фотографии
                object photoValue;

                if (employee.PhotoPath == null)
                {
                    photoValue = DBNull.Value;
                }
                else
                {
                    photoValue = employee.PhotoPath;
                }

                command.Parameters.AddWithValue(
                    "$photo",
                    photoValue
                );

                // Передаём ID сотрудника
                command.Parameters.AddWithValue(
                    "$id",
                    employee.Id
                );

                // Выполняем SQL-запрос
                command.ExecuteNonQuery();
            }
        }
    }


    //////////////////////////////// Метод удаления сотрудника по ID
    public static void DeleteEmployee(long id)
    {
        // Открываем подключение
        using (SqliteConnection connection = Open())
        {
            // Создаём SQL-команду
            using (SqliteCommand command = connection.CreateCommand())
            {
                // SQL-запрос удаления сотрудника
                command.CommandText =
                    "DELETE FROM Employees WHERE Id = $id";

                // Передаём ID сотрудника
                command.Parameters.AddWithValue("$id", id);

                // Выполняем удаление
                command.ExecuteNonQuery();
            }
        }
    }
}
