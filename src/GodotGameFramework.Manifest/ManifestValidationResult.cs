//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using System.Collections.Generic;

namespace GodotGameFramework.Manifest
{
    /// <summary>
    /// 清单校验结果。
    /// </summary>
    public sealed partial class ManifestValidationResult
    {
        /// <summary>
        /// 获取错误信息集合（任意一条都表示清单不可用）。
        /// </summary>
        public List<string> Errors
        {
            get;
        } = new List<string>();

        /// <summary>
        /// 获取警告信息集合（不影响清单可用性）。
        /// </summary>
        public List<string> Warnings
        {
            get;
        } = new List<string>();

        /// <summary>
        /// 获取清单是否合法。
        /// </summary>
        public bool IsValid
        {
            get
            {
                return Errors.Count == 0;
            }
        }

        /// <summary>
        /// 获取首个错误（没有错误时为 null）。
        /// </summary>
        public string FirstError
        {
            get
            {
                return Errors.Count > 0 ? Errors[0] : null;
            }
        }

        /// <summary>
        /// 获取合并后的错误信息文本。
        /// </summary>
        public string ErrorMessage
        {
            get
            {
                return string.Join("；", Errors);
            }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return IsValid
                ? (Warnings.Count == 0 ? "清单校验通过。" : string.Format("清单校验通过（{0} 条警告）。", Warnings.Count))
                : string.Format("清单校验失败：{0}", ErrorMessage);
        }
    }

    /// <summary>
    /// 分组统计信息。
    /// </summary>
    public sealed partial class ManifestGroupStatistics
    {
        /// <summary>
        /// 初始化分组统计信息的新实例。
        /// </summary>
        /// <param name="name">分组名称。</param>
        public ManifestGroupStatistics(string name)
        {
            Name = name;
        }

        /// <summary>
        /// 获取分组名称。
        /// </summary>
        public string Name
        {
            get;
        }

        /// <summary>
        /// 获取分组包含的资源数量。
        /// </summary>
        public int AssetCount
        {
            get;
            internal set;
        }

        /// <summary>
        /// 获取分组包含的资源总大小（字节）。
        /// </summary>
        public long TotalLength
        {
            get;
            internal set;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.Format("{0}: {1} 个资源，{2} 字节", Name, AssetCount, TotalLength);
        }
    }

    /// <summary>
    /// 清单相关异常。
    /// </summary>
    public sealed partial class ManifestException : System.Exception
    {
        /// <summary>
        /// 初始化清单异常的新实例。
        /// </summary>
        /// <param name="message">错误信息。</param>
        public ManifestException(string message)
            : base(message)
        {
        }
    }
}
