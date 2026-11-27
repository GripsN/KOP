using System.Windows.Forms;
namespace KOP.Contract;
public interface IExtension
{
 string Id {get;}
 string Title {get;}
 bool IsReport {get;}
 int RequiredLevel {get;} //ћинимальный уровень доступа пользовател€
 UserControl CreateControl();
}
