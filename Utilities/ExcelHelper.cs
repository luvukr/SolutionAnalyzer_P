using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Utilities
{
    using OfficeOpenXml;
    using System;
    using System.Collections.Generic;
    using System.IO;

    public class ParsedData
    {
        public string Namespace { get; set; }
        public string File { get; set; }
        public string PropertyOrMethod { get; set; }
        public string Values { get; set; }
        public bool IsMethod { get; set; }
    }



    public class ExcelParser
    {
        public static List<ParsedData> ParseExcel(string filePath, string sheetName)
        {
            List<ParsedData> parsedData = new List<ParsedData>();
            FileInfo fileInfo = new FileInfo(filePath);

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using (var package = new ExcelPackage(fileInfo))
            {
                ExcelWorksheet worksheet = package.Workbook.Worksheets[sheetName];
                if (worksheet == null) throw new Exception("Sheet not found");

                int rowCount = worksheet.Dimension.Rows;
                string lastNamespace = "";
                string lastFile = "";

                for (int row = 2; row <= rowCount; row++) // Assuming first row is headers
                {
                    string namespaceValue = worksheet.Cells[row, 1].Text.Trim();
                    string fileValue = worksheet.Cells[row, 2].Text.Trim();
                    string methodValue = worksheet.Cells[row, 3].Text.Trim();

                    string propertyValue = worksheet.Cells[row, 4].Text.Trim();
                    string valuesValue = worksheet.Cells[row, 5].Text.Trim();
                    //if (string.IsNullOrEmpty(propertyValue)) continue;

                    if (string.IsNullOrEmpty(namespaceValue)) namespaceValue = lastNamespace;
                    if (string.IsNullOrEmpty(fileValue)) fileValue = lastFile;

                    parsedData.Add(new ParsedData
                    {
                        Namespace = namespaceValue,
                        File = fileValue,
                        PropertyOrMethod = string.IsNullOrEmpty(methodValue)?propertyValue:methodValue,
                        IsMethod = !string.IsNullOrEmpty(methodValue),
                        Values = valuesValue
                    });

                    lastNamespace = namespaceValue;
                    lastFile = fileValue;
                }
            }

            return parsedData;
        }
    }
}
