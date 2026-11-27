using KOP.Contract;using KOP.Storage;using KOP.Components;using System.Windows.Forms;using System.Drawing;using System.Text.RegularExpressions;
namespace KOP.EmployeesPlugin;
public sealed class EmployeesExtension:IExtension
{
 public string Id=>"employees";public string Title=>"Сотрудники";public bool IsReport=>false;public int RequiredLevel=>2;public UserControl CreateControl()=>new EmployeesControl();
}
public sealed class EmployeesControl:UserControl
{
 readonly DataGridView grid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false};
 readonly ContextMenuStrip menu=new();
 public EmployeesControl()
 {
  Controls.Add(grid);grid.Columns.Add("Id","ID");grid.Columns[0].Visible=false;grid.Columns.Add("FullName","ФИО");grid.Columns.Add("Skill","Навык");grid.Columns.Add("Phone","Телефон");grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
  menu.Items.Add("Добавить (Ctrl+A)",null,(_,_)=>Edit(null));menu.Items.Add("Изменить (Ctrl+U)",null,(_,_)=>Edit(Selected()));menu.Items.Add("Удалить (Ctrl+D)",null,(_,_)=>Delete());grid.ContextMenuStrip=menu;
  KeyDown+=KeysHandler;grid.KeyDown+=KeysHandler;grid.PreviewKeyDown+=(_,e)=>{if(e.Control)e.IsInputKey=true;};LoadData();
 }
 void KeysHandler(object? sender,KeyEventArgs e){if(!e.Control)return;if(e.KeyCode==Keys.A)Edit(null);else if(e.KeyCode==Keys.U)Edit(Selected());else if(e.KeyCode==Keys.D)Delete();else return;e.SuppressKeyPress=true;}
 Employee? Selected(){if(grid.CurrentRow==null)return null;var id=Convert.ToInt64(grid.CurrentRow.Cells[0].Value);return Database.Employees().FirstOrDefault(x=>x.Id==id);}
 void LoadData(){grid.Rows.Clear();foreach(var e in Database.Employees())grid.Rows.Add(e.Id,e.FullName,e.Skill,e.Phone);}
 void Edit(Employee? e){using var form=new EmployeeForm(e);if(form.ShowDialog(this)==DialogResult.OK)LoadData();}
 void Delete(){var e=Selected();if(e==null)return;if(MessageBox.Show($"Удалить {e.FullName}?","Подтверждение",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;Database.DeleteEmployee(e.Id);LoadData();}
}
public sealed class EmployeeForm:Form
{
 readonly TextBox name=new(){Dock=DockStyle.Fill};readonly MaskedTextBox phone=new(){Mask="0-000-00-00",Dock=DockStyle.Fill};readonly SingleCheckedList skills=new(){Dock=DockStyle.Fill};readonly PictureBox picture=new(){SizeMode=PictureBoxSizeMode.Zoom,Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle};
 readonly Employee? employee;string? photo;bool dirty;bool saved;
 public EmployeeForm(Employee? e)
 {
  employee=e;photo=e?.PhotoPath;Text=e==null?"Добавление сотрудника":"Редактирование сотрудника";Size=new(560,590);StartPosition=FormStartPosition.CenterParent;
  var table=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=6,Padding=new Padding(12)};table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,140));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  table.RowStyles.Add(new RowStyle(SizeType.Absolute,38));table.RowStyles.Add(new RowStyle(SizeType.Absolute,38));table.RowStyles.Add(new RowStyle(SizeType.Absolute,135));table.RowStyles.Add(new RowStyle(SizeType.Absolute,190));table.RowStyles.Add(new RowStyle(SizeType.Absolute,40));table.RowStyles.Add(new RowStyle(SizeType.Absolute,45));
  table.Controls.Add(new Label{Text="ФИО",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,0);table.Controls.Add(name,1,0);
  table.Controls.Add(new Label{Text="Телефон",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,1);table.Controls.Add(phone,1,1);
  table.Controls.Add(new Label{Text="Навык (ЛР №1)",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,2);table.Controls.Add(skills,1,2);
  table.Controls.Add(new Label{Text="Фотография",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,3);table.Controls.Add(picture,1,3);
  var pick=new Button{Text="Выбрать фото...",Dock=DockStyle.Fill};pick.Click+=(_,_)=>{using var d=new OpenFileDialog{Filter="Изображения|*.png;*.jpg;*.jpeg;*.bmp"};if(d.ShowDialog()==DialogResult.OK){photo=d.FileName;ShowPhoto();dirty=true;}};table.Controls.Add(pick,1,4);
  var save=new Button{Text="Сохранить",Dock=DockStyle.Fill};save.Click+=(_,_)=>Save();table.Controls.Add(save,1,5);Controls.Add(table);
  foreach(var s in Database.Skills())skills.Items.Add(s);
  if(e!=null){name.Text=e.FullName;phone.Text=e.Phone;skills.SelectedValue=e.Skill;ShowPhoto();}
  name.TextChanged+=(_,_)=>dirty=true;phone.TextChanged+=(_,_)=>dirty=true;skills.ValueChanged+=(_,_)=>dirty=true;
  FormClosing+=(_,ev)=>{if(!saved&&dirty&&MessageBox.Show("Закрыть без сохранения изменений?","Внимание",MessageBoxButtons.YesNo)!=DialogResult.Yes)ev.Cancel=true;};
 }
 void ShowPhoto(){try{if(!string.IsNullOrEmpty(photo)&&File.Exists(photo)){using var img=Image.FromFile(photo);picture.Image?.Dispose();picture.Image=new Bitmap(img);}}catch{picture.Image=null;}}
 void Save()
 {
  if(string.IsNullOrWhiteSpace(name.Text)||string.IsNullOrWhiteSpace(skills.SelectedValue)||!phone.MaskCompleted){MessageBox.Show("Заполните ФИО, навык и телефон формата X-XXX-XX-XX");return;}
  string? savedPhoto=photo;
  if(!string.IsNullOrEmpty(photo)&&File.Exists(photo))
  {
   var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KOP_Lab2_Variant8","photos");Directory.CreateDirectory(folder);
   if(!Path.GetFullPath(photo).StartsWith(Path.GetFullPath(folder)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)){savedPhoto=Path.Combine(folder,Guid.NewGuid().ToString()+Path.GetExtension(photo));File.Copy(photo,savedPhoto);}
  }
  Database.Save(new Employee(employee?.Id??0,name.Text.Trim(),skills.SelectedValue,phone.Text,savedPhoto));saved=true;DialogResult=DialogResult.OK;Close();
 }
}
