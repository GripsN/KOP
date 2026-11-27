using KOP.Contract;using KOP.Storage;using KOP.Components;using System.Windows.Forms;
namespace KOP.ReportPlugin;
public sealed class ReportExtension:IExtension
{
 public string Id=>"report";public string Title=>"Отчёт по навыку";public bool IsReport=>true;public int RequiredLevel=>3;public UserControl CreateControl()=>new ReportControl();
}
public sealed class ReportControl:UserControl
{
 readonly SingleCheckedList skills=new(){Dock=DockStyle.Fill};readonly DataGridView grid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false};
 public ReportControl()
 {
  var top=new Panel{Dock=DockStyle.Top,Height=150};top.Controls.Add(skills);var button=new Button{Text="Сформировать отчёт",Dock=DockStyle.Bottom,Height=32};top.Controls.Add(button);Controls.Add(grid);Controls.Add(top);
  grid.Columns.Add("Name","ФИО");grid.Columns.Add("Skill","Навык");grid.Columns.Add("Phone","Телефон");grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
  foreach(var s in Database.Skills())skills.Items.Add(s);button.Click+=(_,_)=>{grid.Rows.Clear();foreach(var e in Database.Employees(skills.SelectedValue))grid.Rows.Add(e.FullName,e.Skill,e.Phone);};
 }
}
