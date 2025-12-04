using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace AvaloniaXmlLab;

public interface IAnalysisStrategy
{
    List<string> Analyze(string path, string attr, string keyword);
}

// 1. LINQ
public class LinqStrategy : IAnalysisStrategy
{
    public List<string> Analyze(string path, string attr, string keyword)
    {
        if (string.IsNullOrEmpty(keyword)) return new List<string>();
        var doc = XDocument.Load(path);
        var list = new List<string>();
        var items = doc.Descendants().Where(x => x.Attribute(attr) != null && 
                                                 x.Attribute(attr).Value.Contains(keyword, System.StringComparison.OrdinalIgnoreCase));
        foreach (var item in items) list.Add(item.ToString());
        return list;
    }
}

// 2. DOM
public class DomStrategy : IAnalysisStrategy
{
    public List<string> Analyze(string path, string attr, string keyword)
    {
        if (string.IsNullOrEmpty(keyword)) return new List<string>();
        var doc = new XmlDocument();
        doc.Load(path);
        var list = new List<string>();
        var nodes = doc.SelectNodes($"//*[@{attr}]");
        if (nodes != null)
            foreach (XmlNode node in nodes)
                if (node.Attributes[attr].Value.Contains(keyword, System.StringComparison.OrdinalIgnoreCase)) list.Add(node.OuterXml);
        return list;
    }
}

// 3. SAX
public class SaxStrategy : IAnalysisStrategy
{
    public List<string> Analyze(string path, string attr, string keyword)
    {
        if (string.IsNullOrEmpty(keyword)) return new List<string>();
        var list = new List<string>();
        using (var reader = XmlReader.Create(path))
        {
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element && reader.HasAttributes)
                {
                    string val = reader.GetAttribute(attr);
                    if (!string.IsNullOrEmpty(val) && val.Contains(keyword, System.StringComparison.OrdinalIgnoreCase))
                        using (var sub = reader.ReadSubtree()) { sub.Read(); list.Add(sub.ReadOuterXml()); }
                }
            }
        }
        return list;
    }
}