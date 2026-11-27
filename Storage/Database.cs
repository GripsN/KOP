using Microsoft.Data.Sqlite;
namespace KOP.Storage;
public record Employee(long Id,string FullName,string Skill,string Phone,string? PhotoPath);
public static class Database
{
 private static readonly string DbPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KOP_Lab2_Variant8","employees.db");
 public static SqliteConnection Open()
 {
  Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
  var c=new SqliteConnection($"Data Source={DbPath}");c.Open();
  using var cmd=c.CreateCommand();cmd.CommandText="CREATE TABLE IF NOT EXISTS Skills(Id INTEGER PRIMARY KEY, Name TEXT NOT NULL UNIQUE); CREATE TABLE IF NOT EXISTS Employees(Id INTEGER PRIMARY KEY, FullName TEXT NOT NULL, Skill TEXT NOT NULL, Phone TEXT NOT NULL, PhotoPath TEXT);";cmd.ExecuteNonQuery();
  return c;
 }
 public static List<string> Skills()
 {
  using var c=Open();using var cmd=c.CreateCommand();cmd.CommandText="SELECT Name FROM Skills ORDER BY Name";using var r=cmd.ExecuteReader();var list=new List<string>();while(r.Read())list.Add(r.GetString(0));return list;
 }
 public static void AddSkill(string name)
 {
  using var c=Open();using var cmd=c.CreateCommand();cmd.CommandText="INSERT INTO Skills(Name) VALUES($name)";cmd.Parameters.AddWithValue("$name",name);cmd.ExecuteNonQuery();
 }
 public static void UpdateSkill(string oldName,string newName)
 {
  using var c=Open();using var tx=c.BeginTransaction();using var cmd=c.CreateCommand();cmd.Transaction=tx;cmd.CommandText="UPDATE Skills SET Name=$new WHERE Name=$old; UPDATE Employees SET Skill=$new WHERE Skill=$old;";cmd.Parameters.AddWithValue("$old",oldName);cmd.Parameters.AddWithValue("$new",newName);cmd.ExecuteNonQuery();tx.Commit();
 }
 public static void DeleteSkills(IEnumerable<string> names)
 {
  using var c=Open();using var tx=c.BeginTransaction();foreach(var name in names){using var cmd=c.CreateCommand();cmd.Transaction=tx;cmd.CommandText="DELETE FROM Skills WHERE Name=$name";cmd.Parameters.AddWithValue("$name",name);cmd.ExecuteNonQuery();}tx.Commit();
 }
 public static List<Employee> Employees(string? skill=null)
 {
  using var c=Open();using var cmd=c.CreateCommand();cmd.CommandText="SELECT Id,FullName,Skill,Phone,PhotoPath FROM Employees"+(string.IsNullOrWhiteSpace(skill)?"":" WHERE Skill=$skill")+" ORDER BY FullName";if(!string.IsNullOrWhiteSpace(skill))cmd.Parameters.AddWithValue("$skill",skill);
  using var r=cmd.ExecuteReader();var list=new List<Employee>();while(r.Read())list.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4)));return list;
 }
 public static void Save(Employee e)
 {
  using var c=Open();using var cmd=c.CreateCommand();cmd.CommandText=e.Id==0?"INSERT INTO Employees(FullName,Skill,Phone,PhotoPath) VALUES($name,$skill,$phone,$photo)":"UPDATE Employees SET FullName=$name,Skill=$skill,Phone=$phone,PhotoPath=$photo WHERE Id=$id";
  cmd.Parameters.AddWithValue("$name",e.FullName);cmd.Parameters.AddWithValue("$skill",e.Skill);cmd.Parameters.AddWithValue("$phone",e.Phone);cmd.Parameters.AddWithValue("$photo",(object?)e.PhotoPath??DBNull.Value);cmd.Parameters.AddWithValue("$id",e.Id);cmd.ExecuteNonQuery();
 }
 public static void DeleteEmployee(long id){using var c=Open();using var cmd=c.CreateCommand();cmd.CommandText="DELETE FROM Employees WHERE Id=$id";cmd.Parameters.AddWithValue("$id",id);cmd.ExecuteNonQuery();}
}
