//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Resource;
using Godot;
using GodotGameFramework.Manifest;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源管理器（Godot 实现）—— 校验 / 应用 / 更新部分。
    /// </summary>
    /// <remarks>
    /// 上游这三块能力围绕“版本资源列表 + 单个资源文件”：
    /// <c>VerifyResources</c> 逐文件校验 CRC，<c>ApplyResources</c> 把下载下来的资源搬进读写区，
    /// <c>UpdateResources</c> 按资源粒度断点续传。Godot 没有这些机制，热更新的单位是 <c>.pck</c>：
    /// <list type="bullet">
    /// <item><b>校验</b>：按清单逐资源检查“文件存在 + 大小一致”，不做 CRC（<see cref="ResourceLimitations.VerifyByFileSize"/>）；</item>
    /// <item><b>应用</b>：<c>ProjectSettings.LoadResourcePack(pck, true)</c> 挂载资源包，先做 pck 魔数校验；</item>
    /// <item><b>更新</b>：从 <see cref="UpdatePrefixUri"/> 下载 <c>组名.pck</c>（或直接给的 .pck 地址）到
    ///       <c>user://ResourcePacks/</c>，再走“应用”；没有单文件断点续传
    ///       （<see cref="ResourceLimitations.PackLevelUpdate"/>）。</item>
    /// </list>
    /// 所有事件/回调都在主线程触发（下载完成经 <see cref="MainThreadDispatcher"/> 回主线程）。
    /// </remarks>
    public sealed partial class GodotResourceManager
    {
        /// <summary>pck 文件头魔数（Godot 的 "GDPC"）。</summary>
        private static readonly byte[] PckMagic = new byte[] { (byte)'G', (byte)'D', (byte)'P', (byte)'C' };

        private VerifyOperation m_VerifyOperation;
        private readonly List<ApplyInfo> m_ApplyWaiting = new List<ApplyInfo>();
        private bool m_Applying;
        private string m_ApplyingResourcePackPath;
        private UpdateOperation m_UpdateOperation;
        private IResourceGroup m_UpdatingResourceGroup;

        #region 校验

        /// <summary>
        /// 使用可更新模式并校验资源。
        /// </summary>
        /// <param name="verifyResourceLengthPerFrame">每帧至少校验资源的大小，以字节为单位。</param>
        /// <param name="verifyResourcesCompleteCallback">使用可更新模式并校验资源完成时的回调函数。</param>
        public void VerifyResources(int verifyResourceLengthPerFrame, VerifyResourcesCompleteCallback verifyResourcesCompleteCallback)
        {
            if (m_Manifest == null)
            {
                Log.Warning("资源清单尚未初始化，无法校验资源。");
                InvokeVerifyResourcesCompleteCallback(verifyResourcesCompleteCallback, false);
                return;
            }

            if (m_VerifyOperation != null)
            {
                Log.Warning("正在校验资源，请稍候。");
                InvokeVerifyResourcesCompleteCallback(verifyResourcesCompleteCallback, false);
                return;
            }

            string[] assetNames = m_Manifest.GetAssetNames();
            ManifestAsset[] assets = new ManifestAsset[assetNames.Length];
            long totalLength = 0L;
            for (int i = 0; i < assetNames.Length; i++)
            {
                assets[i] = m_Manifest.GetAsset(assetNames[i]);
                if (assets[i] != null)
                {
                    totalLength += assets[i].Length;
                }
            }

            m_VerifyOperation = new VerifyOperation();
            m_VerifyOperation.Assets = assets;
            m_VerifyOperation.TotalLength = totalLength;
            m_VerifyOperation.LengthPerFrame = Math.Max(1, verifyResourceLengthPerFrame);
            m_VerifyOperation.Callback = verifyResourcesCompleteCallback;

            RaiseVerifyStart(assets.Length, totalLength);
        }

        /// <summary>
        /// 使用可更新模式并校验资源（默认每帧 1MB）。
        /// </summary>
        /// <param name="verifyResourcesCompleteCallback">使用可更新模式并校验资源完成时的回调函数。</param>
        public void VerifyResources(VerifyResourcesCompleteCallback verifyResourcesCompleteCallback)
        {
            VerifyResources(1024 * 1024, verifyResourcesCompleteCallback);
        }

        /// <summary>
        /// 校验资源包。
        /// </summary>
        /// <param name="resourcePackPath">要校验的资源包路径。</param>
        /// <returns>是否校验资源包成功。</returns>
        public bool VerifyResourcePack(string resourcePackPath)
        {
            if (string.IsNullOrEmpty(resourcePackPath))
            {
                return false;
            }

            if (!GodotResourceFile.Exists(resourcePackPath))
            {
                return false;
            }

            long length = GodotResourceFile.GetLength(resourcePackPath);
            if (length <= 0L)
            {
                return false;
            }

            byte[] head = GodotResourceFile.ReadHead(resourcePackPath, PckMagic.Length);
            if (head == null || head.Length < PckMagic.Length)
            {
                return false;
            }

            for (int i = 0; i < PckMagic.Length; i++)
            {
                if (head[i] != PckMagic[i])
                {
                    return false;
                }
            }

            return true;
        }

        #endregion

        #region 应用

        /// <summary>
        /// 使用可更新模式并应用资源包资源。
        /// </summary>
        /// <param name="resourcePackPath">要应用的资源包路径。</param>
        /// <param name="applyResourcesCompleteCallback">使用可更新模式并应用资源包资源完成时的回调函数。</param>
        public void ApplyResources(string resourcePackPath, ApplyResourcesCompleteCallback applyResourcesCompleteCallback)
        {
            if (string.IsNullOrEmpty(resourcePackPath))
            {
                Log.Error("要应用的资源包路径为空。");
                if (applyResourcesCompleteCallback != null)
                {
                    applyResourcesCompleteCallback(resourcePackPath, false);
                }

                return;
            }

            ApplyInfo info = new ApplyInfo();
            info.Path = resourcePackPath;
            info.Callback = applyResourcesCompleteCallback;
            m_ApplyWaiting.Add(info);
        }

        private void UpdateApplyOperations()
        {
            if (m_Applying || m_ApplyWaiting.Count == 0)
            {
                return;
            }

            ApplyInfo info = m_ApplyWaiting[0];
            m_ApplyWaiting.RemoveAt(0);

            m_Applying = true;
            m_ApplyingResourcePackPath = info.Path;

            bool result;
            try
            {
                result = ApplyResourcePack(info.Path);
            }
            catch (Exception exception)
            {
                Log.Error("应用资源包 '{0}' 时发生异常：{1}", info.Path, exception);
                result = false;
            }

            m_Applying = false;
            m_ApplyingResourcePackPath = null;

            if (info.Callback != null)
            {
                try
                {
                    info.Callback(info.Path, result);
                }
                catch (Exception exception)
                {
                    Log.Error("应用资源包完成回调抛出异常：{0}", exception);
                }
            }
        }

        private bool ApplyResourcePack(string resourcePackPath)
        {
            string packName = GetResourcePackName(resourcePackPath);
            long length = GodotResourceFile.GetLength(resourcePackPath);
            if (length <= 0L)
            {
                RaiseApplyFailure(packName, resourcePackPath, "资源包不存在或为空。");
                return false;
            }

            if (!VerifyResourcePack(resourcePackPath))
            {
                RaiseApplyFailure(packName, resourcePackPath, "资源包校验失败：不是有效的 Godot pck（文件头不是 GDPC）。");
                return false;
            }

            RaiseApplyStart(resourcePackPath, 1, length);

            bool result;
            try
            {
                result = ProjectSettings.LoadResourcePack(resourcePackPath, true);
            }
            catch (Exception exception)
            {
                RaiseApplyFailure(packName, resourcePackPath, string.Format("挂载资源包失败：{0}", exception.Message));
                return false;
            }

            if (!result)
            {
                RaiseApplyFailure(packName, resourcePackPath, "ProjectSettings.LoadResourcePack 返回失败。");
                return false;
            }

            RaiseApplySuccess(packName, resourcePackPath, resourcePackPath, (int)length, (int)length);
            return true;
        }

        #endregion

        #region 更新

        /// <summary>
        /// 使用可更新模式并检查版本资源列表。
        /// </summary>
        /// <param name="latestInternalResourceVersion">最新的内部资源版本号。</param>
        /// <returns>检查版本资源列表结果。</returns>
        public CheckVersionListResult CheckVersionList(int latestInternalResourceVersion)
        {
            if (m_Manifest == null)
            {
                Log.Warning("资源清单尚未初始化，按需要更新处理。");
                return CheckVersionListResult.NeedUpdate;
            }

            return m_Manifest.InternalResourceVersion >= latestInternalResourceVersion
                ? CheckVersionListResult.Updated
                : CheckVersionListResult.NeedUpdate;
        }

        /// <summary>
        /// 使用可更新模式并更新版本资源列表。
        /// </summary>
        /// <param name="versionListLength">版本资源列表大小。</param>
        /// <param name="versionListHashCode">版本资源列表哈希值。</param>
        /// <param name="versionListCompressedLength">版本资源列表压缩后大小。</param>
        /// <param name="versionListCompressedHashCode">版本资源列表压缩后哈希值。</param>
        /// <param name="updateVersionListCallbacks">版本资源列表更新回调函数集。</param>
        /// <remarks>
        /// 本移植的“版本资源列表”就是资源清单 JSON：从 <see cref="UpdatePrefixUri"/> 下载到读写区，
        /// 校验长度（参数大于 0 时）与清单结构，然后替换当前清单。
        /// 哈希值参数只做记录，不做校验（Godot 侧没有对应的哈希算法约定）。
        /// </remarks>
        public void UpdateVersionList(int versionListLength, int versionListHashCode, int versionListCompressedLength, int versionListCompressedHashCode, UpdateVersionListCallbacks updateVersionListCallbacks)
        {
            if (updateVersionListCallbacks == null)
            {
                throw new GameFrameworkException("Update version list callbacks is invalid.");
            }

            if (string.IsNullOrEmpty(m_UpdatePrefixUri))
            {
                InvokeUpdateVersionListFailure(updateVersionListCallbacks, string.Empty, "资源更新下载地址（UpdatePrefixUri）为空。");
                return;
            }

            string downloadUri = CombineUri(m_UpdatePrefixUri, m_ManifestFileName);
            string downloadPath = GodotResourceFile.Combine(m_ReadWritePath, m_ManifestFileName);

            DownloadFile(downloadUri, downloadPath, CancellationToken.None, null, (result, errorMessage) =>
            {
                if (!result)
                {
                    InvokeUpdateVersionListFailure(updateVersionListCallbacks, downloadUri, errorMessage ?? "下载版本资源列表失败。");
                    return;
                }

                byte[] bytes = GodotResourceFile.ReadAllBytes(downloadPath);
                if (bytes == null)
                {
                    InvokeUpdateVersionListFailure(updateVersionListCallbacks, downloadUri, "读取下载后的版本资源列表失败。");
                    return;
                }

                if (versionListLength > 0 && bytes.Length != versionListLength)
                {
                    InvokeUpdateVersionListFailure(updateVersionListCallbacks, downloadUri,
                        string.Format("版本资源列表大小不符：期望 {0}，实际 {1}。", versionListLength, bytes.Length));
                    return;
                }

                ResourceManifest manifest;
                try
                {
                    manifest = ManifestSerializer.Deserialize(Encoding.UTF8.GetString(bytes));
                }
                catch (Exception exception)
                {
                    InvokeUpdateVersionListFailure(updateVersionListCallbacks, downloadUri, exception.Message);
                    return;
                }

                ManifestValidationResult validation = manifest.Validate();
                if (!validation.IsValid)
                {
                    InvokeUpdateVersionListFailure(updateVersionListCallbacks, downloadUri, validation.ErrorMessage);
                    return;
                }

                m_Manifest = manifest;
                BuildResourceGroups();
                m_Initialized = true;

                if (updateVersionListCallbacks.UpdateVersionListSuccessCallback != null)
                {
                    try
                    {
                        updateVersionListCallbacks.UpdateVersionListSuccessCallback(downloadPath, downloadUri);
                    }
                    catch (Exception exception)
                    {
                        Log.Error("版本资源列表更新成功回调抛出异常：{0}", exception);
                    }
                }
            });
        }

        /// <summary>
        /// 使用可更新模式并检查资源。
        /// </summary>
        /// <param name="checkResourcesCompleteCallback">使用可更新模式并检查资源完成时的回调函数。</param>
        public void CheckResources(CheckResourcesCompleteCallback checkResourcesCompleteCallback)
        {
            CheckResources(true, checkResourcesCompleteCallback);
        }

        /// <summary>
        /// 使用可更新模式并检查资源。
        /// </summary>
        /// <param name="ignoreOtherVariant">是否忽略处理其它变体的资源，若不忽略，将会移除其它变体的资源。</param>
        /// <param name="checkResourcesCompleteCallback">使用可更新模式并检查资源完成时的回调函数。</param>
        /// <remarks>
        /// 本移植不区分变体（清单只有一个 currentVariant），<paramref name="ignoreOtherVariant"/> 只做兼容。
        /// 统计口径：读写区清单（如果存在）视为“最新版本”，与当前清单比较得出可更新/已移除数量。
        /// </remarks>
        public void CheckResources(bool ignoreOtherVariant, CheckResourcesCompleteCallback checkResourcesCompleteCallback)
        {
            int movedCount = 0;
            int removedCount = 0;
            int updateCount = 0;
            long updateTotalLength = 0L;
            long updateTotalCompressedLength = 0L;

            if (m_Manifest == null)
            {
                Log.Warning("资源清单尚未初始化，检查资源结果全部为 0。");
            }
            else
            {
                ResourceManifest latest = null;
                string readWriteManifestPath = GodotResourceFile.Combine(m_ReadWritePath, m_ManifestFileName);
                if (GodotResourceFile.Exists(readWriteManifestPath))
                {
                    try
                    {
                        latest = ManifestSerializer.Deserialize(Encoding.UTF8.GetString(GodotResourceFile.ReadAllBytes(readWriteManifestPath)));
                    }
                    catch (Exception exception)
                    {
                        Log.Warning("读写区资源清单 '{0}' 解析失败，按已是最新处理：{1}", readWriteManifestPath, exception.Message);
                    }
                }

                if (latest != null && latest.Validate().IsValid)
                {
                    string[] currentNames = m_Manifest.GetAssetNames();
                    for (int i = 0; i < currentNames.Length; i++)
                    {
                        ManifestAsset current = m_Manifest.GetAsset(currentNames[i]);
                        ManifestAsset target = latest.GetAsset(currentNames[i]);
                        if (target == null)
                        {
                            removedCount++;
                            continue;
                        }

                        if (!string.Equals(current.Path, target.Path, StringComparison.Ordinal) || current.Length != target.Length)
                        {
                            updateCount++;
                            updateTotalLength += target.Length;
                            updateTotalCompressedLength += target.Length;
                        }
                    }

                    string[] latestNames = latest.GetAssetNames();
                    for (int i = 0; i < latestNames.Length; i++)
                    {
                        if (m_Manifest.GetAsset(latestNames[i]) != null)
                        {
                            continue;
                        }

                        ManifestAsset target = latest.GetAsset(latestNames[i]);
                        updateCount++;
                        updateTotalLength += target.Length;
                        updateTotalCompressedLength += target.Length;
                    }

                    m_Manifest = latest;
                    BuildResourceGroups();
                    m_Initialized = true;
                }
            }

            if (checkResourcesCompleteCallback != null)
            {
                try
                {
                    checkResourcesCompleteCallback(movedCount, removedCount, updateCount, updateTotalLength, updateTotalCompressedLength);
                }
                catch (Exception exception)
                {
                    Log.Error("检查资源完成回调抛出异常：{0}", exception);
                }
            }
        }

        /// <summary>
        /// 使用可更新模式并更新所有资源。
        /// </summary>
        /// <param name="updateResourcesCompleteCallback">使用可更新模式并更新默认资源组完成时的回调函数。</param>
        public void UpdateResources(UpdateResourcesCompleteCallback updateResourcesCompleteCallback)
        {
            UpdateResourcesInternal(null, updateResourcesCompleteCallback);
        }

        /// <summary>
        /// 使用可更新模式并更新指定资源组的资源。
        /// </summary>
        /// <param name="resourceGroupName">要更新的资源组名称。</param>
        /// <param name="updateResourcesCompleteCallback">使用可更新模式并更新指定资源组完成时的回调函数。</param>
        public void UpdateResources(string resourceGroupName, UpdateResourcesCompleteCallback updateResourcesCompleteCallback)
        {
            UpdateResourcesInternal(resourceGroupName, updateResourcesCompleteCallback);
        }

        /// <summary>
        /// 停止更新资源。
        /// </summary>
        public void StopUpdateResources()
        {
            UpdateOperation operation = m_UpdateOperation;
            if (operation == null)
            {
                return;
            }

            m_UpdateOperation = null;
            m_UpdatingResourceGroup = null;

            try
            {
                operation.Cancellation.Cancel();
            }
            catch (Exception exception)
            {
                Log.Warning("取消资源更新下载时发生异常：{0}", exception.Message);
            }

            Log.Info("资源更新已停止（资源组 '{0}'）。", string.IsNullOrEmpty(operation.GroupName) ? "默认" : operation.GroupName);
            InvokeUpdateResourcesCompleteCallback(operation, false);
        }

        private void UpdateResourcesInternal(string resourceGroupName, UpdateResourcesCompleteCallback updateResourcesCompleteCallback)
        {
            if (m_UpdateOperation != null)
            {
                Log.Warning("正在更新资源，请稍候。");
                InvokeUpdateResourcesCompleteCallback(new UpdateOperation
                {
                    GroupName = resourceGroupName,
                    Group = GetResourceGroup(resourceGroupName),
                    Callback = updateResourcesCompleteCallback,
                }, false);
                return;
            }

            IResourceGroup resourceGroup = GetResourceGroup(resourceGroupName);
            if (m_Manifest == null || resourceGroup == null)
            {
                Log.Warning("资源清单未初始化或资源组 '{0}' 不存在，无法更新资源。", resourceGroupName);
                InvokeUpdateResourcesCompleteCallback(new UpdateOperation
                {
                    GroupName = resourceGroupName,
                    Group = resourceGroup,
                    Callback = updateResourcesCompleteCallback,
                }, false);
                return;
            }

            if (string.IsNullOrEmpty(m_UpdatePrefixUri))
            {
                Log.Warning("资源更新下载地址（UpdatePrefixUri）为空，无法更新资源。");
                InvokeUpdateResourcesCompleteCallback(new UpdateOperation
                {
                    GroupName = resourceGroupName,
                    Group = resourceGroup,
                    Callback = updateResourcesCompleteCallback,
                }, false);
                return;
            }

            string packName = string.IsNullOrEmpty(resourceGroupName)
                ? "resources"
                : resourceGroupName.Replace('/', '_').Replace('\\', '_');

            string downloadUri = ResolveResourcePackUri(packName);
            string directory = GodotResourceFile.Combine(m_ReadWritePath, ResourcePackDirectoryName);
            PathUtil.EnsureDirectory(directory);
            string downloadPath = GodotResourceFile.Combine(directory, packName + ".pck");

            UpdateOperation operation = new UpdateOperation();
            operation.GroupName = resourceGroupName;
            operation.Group = resourceGroup;
            operation.Callback = updateResourcesCompleteCallback;
            operation.PackName = packName;
            operation.DownloadPath = downloadPath;
            operation.DownloadUri = downloadUri;
            operation.Cancellation = new CancellationTokenSource();

            m_UpdateOperation = operation;
            m_UpdatingResourceGroup = resourceGroup;

            // 读写区里已经有校验通过的包时直接应用（等价于“断点续传”的最小实现：不重复下载）。
            if (VerifyResourcePack(downloadPath))
            {
                Log.Info("资源包 '{0}' 已存在且校验通过，直接应用。", downloadPath);
                bool applied = ApplyResourcePack(downloadPath);
                FinishUpdateOperation(operation, applied);
                return;
            }

            RaiseUpdateStart(packName, downloadPath, downloadUri, 0, 0, 0);

            DownloadFile(downloadUri, downloadPath, operation.Cancellation.Token, (currentLength, totalLength) =>
            {
                RaiseUpdateChanged(packName, downloadPath, downloadUri, (int)currentLength, (int)totalLength);
            },
            (result, errorMessage) =>
            {
                // 已经被 StopUpdateResources 取消：丢弃结果。
                if (m_UpdateOperation != operation)
                {
                    return;
                }

                if (!result)
                {
                    RaiseUpdateFailure(packName, downloadUri, m_UpdateRetryCount, m_UpdateRetryCount, errorMessage ?? "下载资源包失败。");
                    FinishUpdateOperation(operation, false);
                    return;
                }

                long length = GodotResourceFile.GetLength(downloadPath);
                if (length <= 0L)
                {
                    RaiseUpdateFailure(packName, downloadUri, m_UpdateRetryCount, m_UpdateRetryCount, "下载后的资源包为空。");
                    FinishUpdateOperation(operation, false);
                    return;
                }

                RaiseUpdateSuccess(packName, downloadPath, downloadUri, (int)length, (int)length);
                bool applied = ApplyResourcePack(downloadPath);
                FinishUpdateOperation(operation, applied);
            });
        }

        private void FinishUpdateOperation(UpdateOperation operation, bool result)
        {
            if (operation == null || m_UpdateOperation != operation)
            {
                return;
            }

            m_UpdateOperation = null;
            m_UpdatingResourceGroup = null;
            operation.Cancellation.Dispose();

            RaiseUpdateAllComplete();
            InvokeUpdateResourcesCompleteCallback(operation, result);
        }

        #endregion

        #region 网络下载（内部）

        private void DownloadFile(string downloadUri, string downloadPath, CancellationToken cancellationToken, Action<long, long> onProgress, Action<bool, string> onCompleted)
        {
            if (string.IsNullOrEmpty(downloadUri))
            {
                if (onCompleted != null)
                {
                    onCompleted(false, "下载地址为空。");
                }

                return;
            }

            string absolutePath = GodotResourceFile.GetAbsolutePath(downloadPath);
            string directory = System.IO.Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            System.Threading.Tasks.Task.Run(async () =>
            {
                string errorMessage = null;
                try
                {
                    await DownloadFileAsync(downloadUri, absolutePath, cancellationToken, onProgress);
                }
                catch (OperationCanceledException)
                {
                    errorMessage = "下载已取消。";
                }
                catch (Exception exception)
                {
                    errorMessage = exception.Message;
                }

                MainThreadDispatcher.Enqueue(() =>
                {
                    if (onCompleted != null)
                    {
                        onCompleted(errorMessage == null, errorMessage);
                    }
                });
            });
        }

        private static async System.Threading.Tasks.Task DownloadFileAsync(string downloadUri, string absolutePath, CancellationToken cancellationToken, Action<long, long> onProgress)
        {
            using (System.Net.Http.HttpClient client = new System.Net.Http.HttpClient())
            {
                using (System.Net.Http.HttpResponseMessage response = await client.GetAsync(downloadUri, System.Net.Http.HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();

                    long totalLength = response.Content.Headers.ContentLength ?? -1L;
                    using (System.IO.Stream stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    {
                        using (System.IO.FileStream file = new System.IO.FileStream(absolutePath, System.IO.FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.None, 81920, true))
                        {
                            byte[] buffer = new byte[81920];
                            long currentLength = 0L;
                            long lastReportedLength = 0L;
                            int count;
                            while ((count = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                await file.WriteAsync(buffer, 0, count, cancellationToken).ConfigureAwait(false);
                                currentLength += count;

                                if (onProgress != null && (currentLength - lastReportedLength >= 262144L || (totalLength > 0L && currentLength >= totalLength)))
                                {
                                    lastReportedLength = currentLength;
                                    long reportedLength = currentLength;
                                    long reportedTotal = totalLength;
                                    MainThreadDispatcher.Enqueue(() => onProgress(reportedLength, reportedTotal));
                                }
                            }
                        }
                    }
                }
            }
        }

        private static string CombineUri(string prefix, string relativePath)
        {
            if (string.IsNullOrEmpty(prefix))
            {
                return relativePath ?? string.Empty;
            }

            string left = prefix.EndsWith("/", StringComparison.Ordinal) ? prefix : prefix + "/";
            string right = (relativePath ?? string.Empty).StartsWith("/", StringComparison.Ordinal)
                ? relativePath.Substring(1)
                : relativePath;
            return left + right;
        }

        private string ResolveResourcePackUri(string packName)
        {
            if (string.IsNullOrEmpty(m_UpdatePrefixUri))
            {
                return string.Empty;
            }

            // 允许 UpdatePrefixUri 直接指向单个 .pck；否则按“前缀 + 组名.pck”约定拼接。
            if (m_UpdatePrefixUri.EndsWith(".pck", StringComparison.OrdinalIgnoreCase))
            {
                return m_UpdatePrefixUri;
            }

            return CombineUri(m_UpdatePrefixUri, packName + ".pck");
        }

        private static string GetResourcePackName(string resourcePackPath)
        {
            if (string.IsNullOrEmpty(resourcePackPath))
            {
                return string.Empty;
            }

            string fileName = resourcePackPath;
            int slashIndex = fileName.LastIndexOf('/');
            if (slashIndex >= 0)
            {
                fileName = fileName.Substring(slashIndex + 1);
            }

            int dotIndex = fileName.LastIndexOf('.');
            if (dotIndex > 0)
            {
                fileName = fileName.Substring(0, dotIndex);
            }

            return fileName;
        }

        private static void InvokeVerifyResourcesCompleteCallback(VerifyResourcesCompleteCallback callback, bool result)
        {
            if (callback == null)
            {
                return;
            }

            try
            {
                callback(result);
            }
            catch (Exception exception)
            {
                Log.Error("校验资源完成回调抛出异常：{0}", exception);
            }
        }

        private static void InvokeUpdateVersionListFailure(UpdateVersionListCallbacks callbacks, string downloadUri, string errorMessage)
        {
            if (callbacks.UpdateVersionListFailureCallback != null)
            {
                try
                {
                    callbacks.UpdateVersionListFailureCallback(downloadUri, errorMessage);
                }
                catch (Exception exception)
                {
                    Log.Error("版本资源列表更新失败回调抛出异常：{0}", exception);
                }
            }
        }

        private static void InvokeUpdateResourcesCompleteCallback(UpdateOperation operation, bool result)
        {
            if (operation == null || operation.Callback == null)
            {
                return;
            }

            try
            {
                operation.Callback(operation.Group, result);
            }
            catch (Exception exception)
            {
                Log.Error("更新资源完成回调抛出异常：{0}", exception);
            }
        }

        #endregion

        #region 内部类型

        /// <summary>
        /// 一次资源校验的进度状态。
        /// </summary>
        private sealed class VerifyOperation
        {
            public ManifestAsset[] Assets;
            public int Index;
            public long TotalLength;
            public int LengthPerFrame;
            public bool AnyFailure;
            public VerifyResourcesCompleteCallback Callback;
        }

        /// <summary>
        /// 一次资源包应用的排队信息。
        /// </summary>
        private sealed class ApplyInfo
        {
            public string Path;
            public ApplyResourcesCompleteCallback Callback;
        }

        /// <summary>
        /// 一次资源更新的状态。
        /// </summary>
        private sealed class UpdateOperation
        {
            public string GroupName;
            public IResourceGroup Group;
            public UpdateResourcesCompleteCallback Callback;
            public string PackName;
            public string DownloadPath;
            public string DownloadUri;
            public CancellationTokenSource Cancellation;
        }

        #endregion

        private void UpdateVerifyOperation()
        {
            VerifyOperation operation = m_VerifyOperation;
            if (operation == null)
            {
                return;
            }

            long budget = operation.LengthPerFrame;
            long consumed = 0L;
            while (operation.Index < operation.Assets.Length && consumed < budget)
            {
                ManifestAsset asset = operation.Assets[operation.Index];
                operation.Index++;
                if (asset == null)
                {
                    continue;
                }

                consumed += Math.Max(asset.Length, 1L);

                string path = ResolveAssetPath(asset.Path);
                bool exists = GodotResourceFile.Exists(path) || ResourceLoader.Exists(path);
                long length = exists ? GodotResourceFile.GetLength(path) : -1L;

                // 清单记录了大小且能读到真实大小时，才做大小校验（导入产物的大小与源文件不同，跳过）。
                bool sizeMatches = !exists || asset.Length <= 0L || length < 0L || length == asset.Length;

                if (exists && sizeMatches)
                {
                    RaiseVerifySuccess(asset.Name, (int)(length >= 0L ? length : asset.Length));
                }
                else
                {
                    operation.AnyFailure = true;
                    RaiseVerifyFailure(asset.Name);
                }
            }

            if (operation.Index < operation.Assets.Length)
            {
                return;
            }

            m_VerifyOperation = null;
            InvokeVerifyResourcesCompleteCallback(operation.Callback, !operation.AnyFailure);
        }
    }
}
