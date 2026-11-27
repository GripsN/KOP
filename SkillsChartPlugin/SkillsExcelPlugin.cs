using System.IO.Compression;
using System.Security;
using KOP.ReportContracts;
namespace KOP.SkillsChartPlugin;
public sealed class SkillsExcelPlugin : IReportDocumentWithChartBarContract
{
 public string DocumentFormat => "xlsx";
 static string X(string s)=>SecurityElement.Escape(s)??"";
 public Task CreateDocumentAsync(string filePath,string header,string chartTitle,string seriesName,List<(string Parameter,double Value)> series)
 {
  ArgumentException.ThrowIfNullOrWhiteSpace(filePath);ArgumentException.ThrowIfNullOrWhiteSpace(header);
  ArgumentException.ThrowIfNullOrWhiteSpace(chartTitle);ArgumentNullException.ThrowIfNull(series);
  if(series.Count==0)throw new ArgumentOutOfRangeException(nameof(series));
  using var fs=File.Create(filePath);using var z=new ZipArchive(fs,ZipArchiveMode.Create);
  void Put(string name,string xml){using var w=new StreamWriter(z.CreateEntry(name).Open());w.Write(xml);}
  Put("[Content_Types].xml","""<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/drawings/drawing1.xml" ContentType="application/vnd.openxmlformats-officedocument.drawing+xml"/><Override PartName="/xl/charts/chart1.xml" ContentType="application/vnd.openxmlformats-officedocument.drawingml.chart+xml"/></Types>""");
  Put("_rels/.rels","""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
  Put("xl/workbook.xml","""<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Навыки" sheetId="1" r:id="rId1"/></sheets></workbook>""");
  Put("xl/_rels/workbook.xml.rels","""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>""");
  var rows=new System.Text.StringBuilder($"<row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>{X(header)}</t></is></c></row><row r=\"2\"><c r=\"A2\" t=\"inlineStr\"><is><t>Навык</t></is></c><c r=\"B2\" t=\"inlineStr\"><is><t>Количество сотрудников</t></is></c></row>");
  for(int i=0;i<series.Count;i++){int r=i+3;rows.Append($"<row r=\"{r}\"><c r=\"A{r}\" t=\"inlineStr\"><is><t>{X(series[i].Parameter)}</t></is></c><c r=\"B{r}\"><v>{series[i].Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}</v></c></row>");}
  Put("xl/worksheets/sheet1.xml",$"<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheetData>{rows}</sheetData><drawing r:id=\"rId1\"/></worksheet>");
  Put("xl/worksheets/_rels/sheet1.xml.rels","""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing" Target="../drawings/drawing1.xml"/></Relationships>""");
  Put("xl/drawings/drawing1.xml","""<xdr:wsDr xmlns:xdr="http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"><xdr:twoCellAnchor><xdr:from><xdr:col>3</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>2</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from><xdr:to><xdr:col>16</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>24</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to><xdr:graphicFrame macro=""><xdr:nvGraphicFramePr><xdr:cNvPr id="2" name="Гистограмма"/><xdr:cNvGraphicFramePr/></xdr:nvGraphicFramePr><xdr:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/></xdr:xfrm><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/chart"><c:chart xmlns:c="http://schemas.openxmlformats.org/drawingml/2006/chart" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" r:id="rId1"/></a:graphicData></a:graphic></xdr:graphicFrame><xdr:clientData/></xdr:twoCellAnchor></xdr:wsDr>""");
  Put("xl/drawings/_rels/drawing1.xml.rels","""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/chart" Target="../charts/chart1.xml"/></Relationships>""");
  int end = series.Count + 2;
  var chart = new System.Text.StringBuilder();
  chart.Append($"""<c:chartSpace xmlns:c="http://schemas.openxmlformats.org/drawingml/2006/chart" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"><c:chart><c:title><c:tx><c:rich><a:bodyPr/><a:lstStyle/><a:p><a:r><a:rPr lang="ru-RU"/><a:t>{X(chartTitle)}</a:t></a:r></a:p></c:rich></c:tx></c:title><c:plotArea><c:layout/><c:barChart><c:barDir val="col"/><c:grouping val="clustered"/><c:ser><c:idx val="0"/><c:order val="0"/><c:tx><c:v>{X(seriesName)}</c:v></c:tx><c:cat><c:strRef><c:f>'Навыки'!$A$3:$A${end}</c:f><c:strCache><c:ptCount val="{series.Count}"/>""");
  for(int i=0;i<series.Count;i++)chart.Append($"""<c:pt idx="{i}"><c:v>{X(series[i].Parameter)}</c:v></c:pt>""");
  chart.Append($"""</c:strCache></c:strRef></c:cat><c:val><c:numRef><c:f>'Навыки'!$B$3:$B${end}</c:f><c:numCache><c:formatCode>General</c:formatCode><c:ptCount val="{series.Count}"/>""");
  for(int i=0;i<series.Count;i++)chart.Append($"""<c:pt idx="{i}"><c:v>{series[i].Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}</c:v></c:pt>""");
  chart.Append("""</c:numCache></c:numRef></c:val></c:ser><c:axId val="100"/><c:axId val="200"/></c:barChart><c:catAx><c:axId val="100"/><c:scaling><c:orientation val="minMax"/></c:scaling><c:axPos val="b"/><c:crossAx val="200"/><c:crosses val="autoZero"/></c:catAx><c:valAx><c:axId val="200"/><c:scaling><c:orientation val="minMax"/></c:scaling><c:axPos val="l"/><c:crossAx val="100"/><c:crosses val="autoZero"/></c:valAx></c:plotArea><c:plotVisOnly val="1"/></c:chart></c:chartSpace>""");
  Put("xl/charts/chart1.xml",chart.ToString());
  return Task.CompletedTask;
 }
}
