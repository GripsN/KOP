namespace KOP.ReportContracts;
public interface IReportDocumentContract { string DocumentFormat { get; } }
public interface IReportDocumentWithContextImagesContract : IReportDocumentContract
{
 Task CreateDocumentAsync(string filePath, string header, List<byte[]> images);
}
public interface IReportDocumentWithChartBarContract : IReportDocumentContract
{
 Task CreateDocumentAsync(string filePath, string header, string chartTitle, string seriesName, List<(string Parameter, double Value)> series);
}
