using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Xsl;

namespace AvaloniaXmlLab;

public partial class MainWindow : Window
{
    private string _xmlPath = "";

    public MainWindow()
    {
        InitializeComponent();
    }

    // 1. ВІДКРИТИ ФАЙЛ
    private async void OnPickXmlClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Відкрити XML",
                AllowMultiple = false
            });

            if (files.Count >= 1)
            {
                _xmlPath = files[0].Path.LocalPath;
                TxtStatus.Text = $"Файл: {files[0].Name}";
                
                LoadAttributesSafely();
                ShowAllRecords(); // Одразу показуємо вміст
            }
        }
        catch { }
    }

    // 2. СТВОРИТИ БАЗУ (ДЕМО)
    private void OnDemoClick(object sender, RoutedEventArgs e)
    {
        string xmlContent = @"<?xml version=""1.0"" encoding=""utf-8""?>
<Dormitory>
  <Student ПІБ=""Петренко Петро"" Факультет=""ФІТ"" Кафедра=""ІПЗ"" Курс=""3"" Кімната=""101"" />
  <Student ПІБ=""Іваненко Іван"" Факультет=""ФКНК"" Кафедра=""Кібернетика"" Курс=""1"" Кімната=""205"" />
  <Student ПІБ=""Сидоренко Анна"" Факультет=""ФІТ"" Кафедра=""Математика"" Курс=""2"" Кімната=""101"" />
  <Student ПІБ=""Коваль Марія"" Факультет=""ФКНК"" Кафедра=""Системний аналіз"" Курс=""4"" Кімната=""304"" />
  <Student ПІБ=""Бондар Олег"" Факультет=""ФІТ"" Кафедра=""Інженерія"" Курс=""1"" Кімната=""205"" />
  <Student ПІБ=""Мельник Андрій"" Факультет=""ФКНК"" Кафедра=""ШІ"" Курс=""3"" Кімната=""101"" />
  <Student ПІБ=""Шевченко Тарас"" Факультет=""ФІТ"" Кафедра=""КБ"" Курс=""1"" Кімната=""205"" />
</Dormitory>";

        string tempPath = Path.Combine(Path.GetTempPath(), "dormitory_ua.xml");
        File.WriteAllText(tempPath, xmlContent);
        _xmlPath = tempPath;

        TxtStatus.Text = "Базу створено!";
        
        ComboAttr.ItemsSource = new List<string> { "Факультет", "Кімната", "Курс", "ПІБ", "Кафедра" };
        ComboAttr.SelectedIndex = 0; 
        TxtKeyword.Text = "";

        ShowAllRecords(); // Одразу показуємо вміст
    }

    // Допоміжний метод: показати все
    private void ShowAllRecords()
    {
        try
        {
            var doc = XDocument.Load(_xmlPath);
            var allStudents = doc.Descendants("Student").Select(s => s.ToString()).ToList();
            TxtResult.Text = $"Всього студентів: {allStudents.Count}\n====================\n\n" + string.Join("\n\n", allStudents);
        }
        catch (Exception ex) { TxtResult.Text = "Помилка: " + ex.Message; }
    }

    private void LoadAttributesSafely()
    {
        try
        {
            var doc = XDocument.Load(_xmlPath);
            var attrs = doc.Descendants().SelectMany(x => x.Attributes()).Select(a => a.Name.LocalName).Distinct().ToList();
            ComboAttr.ItemsSource = attrs;
            if (attrs.Count > 0) ComboAttr.SelectedIndex = 0;
        }
        catch { }
    }

    // 3. ПОШУК
    private void OnAnalyzeClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_xmlPath))
        {
            TxtResult.Text = "Спочатку відкрийте файл або натисніть 'Створити Базу'!";
            return;
        }

        string attr = ComboAttr.SelectedItem?.ToString() ?? "Факультет";
        string keyword = TxtKeyword.Text ?? "";
        
        if (string.IsNullOrWhiteSpace(keyword))
        {
            ShowAllRecords();
            return;
        }

        IAnalysisStrategy strategy = null;
        if (RbLinq.IsChecked == true) strategy = new LinqStrategy();
        else if (RbDom.IsChecked == true) strategy = new DomStrategy();
        else strategy = new SaxStrategy();

        try
        {
            var results = strategy.Analyze(_xmlPath, attr, keyword);
            if (results.Count > 0)
                TxtResult.Text = $"Знайдено записів: {results.Count}\n====================\n\n" + string.Join("\n\n", results);
            else
                TxtResult.Text = "Нічого не знайдено.";
        }
        catch (Exception ex) { TxtResult.Text = "Error: " + ex.Message; }
    }

    // 4. HTML
    private void OnHtmlClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_xmlPath)) 
        {
            TxtResult.Text = "Немає даних для звіту.";
            return;
        }

        try
        {
            string fileToTransform = _xmlPath;
            string attr = ComboAttr.SelectedItem?.ToString() ?? "";
            string keyword = TxtKeyword.Text ?? "";

            // Якщо є фільтр - робимо звіт тільки по знайденому
            if (!string.IsNullOrEmpty(keyword))
            {
                var doc = XDocument.Load(_xmlPath);
                var filteredElements = doc.Descendants()
                    .Where(x => x.Attribute(attr) != null && 
                                x.Attribute(attr).Value.Contains(keyword, StringComparison.OrdinalIgnoreCase));

                var newDoc = new XDocument(new XElement("Dormitory", filteredElements));
                string filteredPath = Path.Combine(Path.GetTempPath(), "filtered_report.xml");
                newDoc.Save(filteredPath);
                fileToTransform = filteredPath;
            }

            string xsl = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<xsl:stylesheet version=""1.0"" xmlns:xsl=""http://www.w3.org/1999/XSL/Transform"">
<xsl:template match=""/"">
  <html>
  <head><style>
    body { font-family: Arial, sans-serif; padding: 20px; }
    table { width: 100%; border-collapse: collapse; margin-top: 20px; }
    th, td { border: 1px solid #ddd; padding: 10px; text-align: left; }
    th { background-color: #007AFF; color: white; }
    tr:nth-child(even) { background-color: #f2f2f2; }
  </style></head>
  <body>
  <h2>Звіт: Мешканці гуртожитку</h2>
    <table>
      <tr><th>ПІБ</th><th>Факультет</th><th>Кафедра</th><th>Курс</th><th>Кімната</th></tr>
      <xsl:for-each select=""Dormitory/Student"">
      <tr>
        <td><xsl:value-of select=""@ПІБ""/></td>
        <td><xsl:value-of select=""@Факультет""/></td>
        <td><xsl:value-of select=""@Кафедра""/></td>
        <td><xsl:value-of select=""@Курс""/></td>
        <td><xsl:value-of select=""@Кімната""/></td>
      </tr>
      </xsl:for-each>
    </table>
  </body>
  </html>
</xsl:template>
</xsl:stylesheet>";

            string xslPath = Path.Combine(Path.GetTempPath(), "style.xsl");
            File.WriteAllText(xslPath, xsl);

            string htmlPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Zvit_Gurtozhytok.html");
            
            var xslt = new XslCompiledTransform();
            xslt.Load(xslPath);
            xslt.Transform(fileToTransform, htmlPath);

            TxtResult.Text = $"✅ Звіт збережено!\nШлях: {htmlPath}";
        }
        catch (Exception ex) { TxtResult.Text = "Error HTML: " + ex.Message; }
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        TxtResult.Text = "";
        TxtKeyword.Text = "";
    }
    
    private void OnExitClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}