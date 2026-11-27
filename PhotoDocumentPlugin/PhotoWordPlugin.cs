using System.IO.Compression;
using System.Security;
using KOP.ReportContracts;
namespace KOP.PhotoDocumentPlugin;
public sealed class PhotoWordPlugin : IReportDocumentWithContextImagesContract
{
 public string DocumentFormat => "docx";
 static string Xml(string s) => SecurityElement.Escape(s) ?? "";
 public Task CreateDocumentAsync(string filePath,string header,List<byte[]> images)
 {
  ArgumentException.ThrowIfNullOrWhiteSpace(filePath);ArgumentException.ThrowIfNullOrWhiteSpace(header);
  ArgumentNullException.ThrowIfNull(images);if(images.Count==0)throw new ArgumentOutOfRangeException(nameof(images));
  foreach(var b in images)if(b is null||b.Length==0)throw new ArgumentException("Пустое изображение");
  using var fs=File.Create(filePath);using var zip=new ZipArchive(fs,ZipArchiveMode.Create);
  void Put(string name,string value){using var sw=new StreamWriter(zip.CreateEntry(name).Open());sw.Write(value);}
  Put("[Content_Types].xml", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Default Extension="png" ContentType="image/png"/><Default Extension="jpg" ContentType="image/jpeg"/><Default Extension="jpeg" ContentType="image/jpeg"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>""");
  Put("_rels/.rels","""<?xml version="1.0" encoding="UTF-8"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>""");
  var body=new System.Text.StringBuilder();
  body.Append($"<w:p><w:pPr><w:pStyle w:val=\"Title\"/></w:pPr><w:r><w:t>{Xml(header)}</w:t></w:r></w:p>");
  var rel=new System.Text.StringBuilder("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
  for(int i=0;i<images.Count;i++)
  {
   var b=images[i];var ext=b.Length>3&&b[0]==0x89&&b[1]==0x50?"png":"jpg";
   var entry=zip.CreateEntry($"word/media/image{i+1}.{ext}");using(var st=entry.Open())st.Write(b);
   rel.Append($"<Relationship Id=\"img{i+1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"media/image{i+1}.{ext}\"/>");
   body.Append($"<w:p><w:r><w:t>Сотрудник {i+1}</w:t></w:r></w:p><w:p><w:r><w:drawing><wp:inline xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\"><wp:extent cx=\"3200000\" cy=\"2500000\"/><wp:docPr id=\"{i+1}\" name=\"Фото {i+1}\"/><a:graphic xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\"><a:graphicData uri=\"http://schemas.openxmlformats.org/drawingml/2006/picture\"><pic:pic xmlns:pic=\"http://schemas.openxmlformats.org/drawingml/2006/picture\"><pic:nvPicPr><pic:cNvPr id=\"0\" name=\"Фото\"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" r:embed=\"img{i+1}\"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"3200000\" cy=\"2500000\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>");
  }
  rel.Append("</Relationships>");Put("word/_rels/document.xml.rels",rel.ToString());
  Put("word/document.xml",$"<?xml version=\"1.0\" encoding=\"UTF-8\"?><w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>{body}<w:sectPr/></w:body></w:document>");
  return Task.CompletedTask;
 }
}
