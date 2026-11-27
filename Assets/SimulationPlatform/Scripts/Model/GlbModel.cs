using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;


[Serializable]
public class GlbModel
{
    [XmlElement("Path")]
    public string FilePath { get; set; }

    //导入时的原始文件名（含后缀），不含保存到项目目录时追加的时间戳
    [XmlElement("FileName")]
    public string FileName { get; set; }
}
