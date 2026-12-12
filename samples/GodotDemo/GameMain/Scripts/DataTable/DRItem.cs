//------------------------------------------------------------
// Game Framework - Godot port (demo / RE_BA integration)
// Ported from SANaoi/RE_BA: Assets/GameMain/Scripts/DataTable/DRItem.cs
// Original project: Game Framework by Jiang Yin (MIT)
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GodotGameFramework.Runtime;
using System.IO;
using System.Text;

namespace GodotDemo.GameMain
{
    /// <summary>
    /// 物品配置表（对应 RE_BA 的 <c>DRItem</c>）。
    /// </summary>
    /// <remarks>
    /// 列：Id / 策划备注 / GroupName / NameKey / DescriptionKey / IconAsset。
    /// 二进制布局沿用 RE_BA 的 <c>DataTables/Item.bytes</c>：
    /// <c>[4 字节行长度][4 字节 Id][7bit 长度 + UTF8 字符串]...</c>。
    ///
    /// 注意：RE_BA 生成的 <c>DRItem</c> 用 <c>Read7BitEncodedInt32()</c> 读 Id，
    /// 而它自己的生成器实际写的是 4 字节 Int32——这是个上游缺陷（见 docs/analysis-re-ba.md）。
    /// 本移植按**真实字节**读取（<see cref="BinaryReader.ReadInt32"/>），保证能解析 RE_BA 的产物。
    /// </remarks>
    public class DRItem : DataRowBase
    {
        private int m_Id;

        /// <inheritdoc/>
        public override int Id
        {
            get
            {
                return m_Id;
            }
        }

        /// <summary>获取所处资源组名称。</summary>
        public string GroupName { get; private set; }

        /// <summary>获取名称文本 Id。</summary>
        public string NameKey { get; private set; }

        /// <summary>获取描述文本 Id。</summary>
        public string DescriptionKey { get; private set; }

        /// <summary>获取图标资源名称。</summary>
        public string IconAsset { get; private set; }

        /// <inheritdoc/>
        public override bool ParseDataRow(string dataRowString, object userData)
        {
            string[] columnStrings = dataRowString.Split(DataTableExtension.DataSplitSeparators);
            for (int i = 0; i < columnStrings.Length; i++)
            {
                columnStrings[i] = columnStrings[i].Trim(DataTableExtension.DataTrimSeparators);
            }

            int index = 0;
            index++;                                        // 首列（行号/空列）
            m_Id = int.Parse(columnStrings[index++]);
            index++;                                        // 策划备注
            GroupName = columnStrings[index++];
            NameKey = columnStrings[index++];
            DescriptionKey = columnStrings[index++];
            IconAsset = columnStrings[index++];
            return true;
        }

        /// <inheritdoc/>
        public override bool ParseDataRow(byte[] dataRowBytes, int startIndex, int length, object userData)
        {
            using (MemoryStream memoryStream = new MemoryStream(dataRowBytes, startIndex, length, false))
            using (BinaryReader binaryReader = new BinaryReader(memoryStream, Encoding.UTF8))
            {
                m_Id = binaryReader.ReadInt32();
                GroupName = binaryReader.ReadString();
                NameKey = binaryReader.ReadString();
                DescriptionKey = binaryReader.ReadString();
                IconAsset = binaryReader.ReadString();
            }

            return true;
        }
    }
}
