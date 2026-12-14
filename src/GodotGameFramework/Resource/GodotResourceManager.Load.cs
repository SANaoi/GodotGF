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

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源管理器（Godot 实现）—— 加载部分。
    /// </summary>
    /// <remarks>
    /// 加载流水线（与 <c>docs/resource-design.md</c> 第 2.2 节一致）：
    /// <list type="number">
    /// <item>调用方 <c>LoadAsset</c>：查清单，把“一次加载请求（<see cref="LoadRequest"/>）”放进等待队列，
    ///       同一资源的多个调用方共享同一个请求（引用计数 +1）；</item>
    /// <item>被依赖的资源先成为独立请求，父请求要等所有直接依赖完成才启动（读者-写者式的依赖栅栏）；</item>
    /// <item>每帧 <see cref="UpdateLoadRequests"/> 选择一个空闲代理，调用
    ///       <see cref="ILoadResourceAgentHelper.ReadFile"/>；代理数量 = <see cref="LoadTotalAgentCount"/>，即并发上限；</item>
    /// <item>代理在主线程 <c>Poll</c> 到 <c>Loaded</c> 后抛事件，本类完成请求、建立依赖引用、触发调用方回调；</item>
    /// <item>回调一律在主线程（哪怕是缓存命中，也会延后到下一帧，保持“加载一定异步”的语义）。</item>
    /// </list>
    /// </remarks>
    public sealed partial class GodotResourceManager
    {
        #region 加载资源

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="assetName">要加载资源的名称。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        public void LoadAsset(string assetName, LoadAssetCallbacks loadAssetCallbacks)
        {
            LoadAsset(assetName, null, DefaultPriority, loadAssetCallbacks, null);
        }

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="assetName">要加载资源的名称。</param>
        /// <param name="assetType">要加载资源的类型。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        public void LoadAsset(string assetName, Type assetType, LoadAssetCallbacks loadAssetCallbacks)
        {
            LoadAsset(assetName, assetType, DefaultPriority, loadAssetCallbacks, null);
        }

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="assetName">要加载资源的名称。</param>
        /// <param name="priority">加载资源的优先级。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        public void LoadAsset(string assetName, int priority, LoadAssetCallbacks loadAssetCallbacks)
        {
            LoadAsset(assetName, null, priority, loadAssetCallbacks, null);
        }

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="assetName">要加载资源的名称。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadAsset(string assetName, LoadAssetCallbacks loadAssetCallbacks, object userData)
        {
            LoadAsset(assetName, null, DefaultPriority, loadAssetCallbacks, userData);
        }

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="assetName">要加载资源的名称。</param>
        /// <param name="assetType">要加载资源的类型。</param>
        /// <param name="priority">加载资源的优先级。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        public void LoadAsset(string assetName, Type assetType, int priority, LoadAssetCallbacks loadAssetCallbacks)
        {
            LoadAsset(assetName, assetType, priority, loadAssetCallbacks, null);
        }

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="assetName">要加载资源的名称。</param>
        /// <param name="assetType">要加载资源的类型。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadAsset(string assetName, Type assetType, LoadAssetCallbacks loadAssetCallbacks, object userData)
        {
            LoadAsset(assetName, assetType, DefaultPriority, loadAssetCallbacks, userData);
        }

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="assetName">要加载资源的名称。</param>
        /// <param name="priority">加载资源的优先级。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadAsset(string assetName, int priority, LoadAssetCallbacks loadAssetCallbacks, object userData)
        {
            LoadAsset(assetName, null, priority, loadAssetCallbacks, userData);
        }

        /// <summary>
        /// 异步加载资源。
        /// </summary>
        /// <param name="assetName">要加载资源的名称。</param>
        /// <param name="assetType">要加载资源的类型。</param>
        /// <param name="priority">加载资源的优先级。</param>
        /// <param name="loadAssetCallbacks">加载资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadAsset(string assetName, Type assetType, int priority, LoadAssetCallbacks loadAssetCallbacks, object userData)
        {
            if (string.IsNullOrEmpty(assetName))
            {
                Log.Error("要加载的资源名称为空。");
                return;
            }

            if (loadAssetCallbacks == null)
            {
                Log.Error("加载资源 '{0}' 的回调函数集为空。", assetName);
                return;
            }

            LoadTask task = new LoadTask();
            task.AssetName = assetName;
            task.AssetType = assetType;
            task.UserData = userData;
            task.AssetCallbacks = loadAssetCallbacks;
            task.Priority = priority;
            task.IsScene = false;
            task.StartTime = (float)NowSeconds();

            LoadAssetInternal(task);
        }

        /// <summary>
        /// 卸载资源。
        /// </summary>
        /// <param name="asset">要卸载的资源。</param>
        public void UnloadAsset(object asset)
        {
            if (asset == null)
            {
                return;
            }

            AssetEntry entry = FindAssetEntryByObject(asset);
            if (entry == null)
            {
                Log.Warning("要卸载的资源并非由资源模块加载，已忽略（资源类型 '{0}'）。", asset.GetType().Name);
                return;
            }

            if (entry.RefCount <= 0)
            {
                Log.Warning("资源 '{0}' 已经卸载过了。", entry.Name);
                return;
            }

            entry.RefCount--;
            entry.LastUseTime = (float)NowSeconds();
        }

        #endregion

        #region 加载场景

        /// <summary>
        /// 异步加载场景。
        /// </summary>
        /// <param name="sceneAssetName">要加载场景资源的名称。</param>
        /// <param name="loadSceneCallbacks">加载场景回调函数集。</param>
        public void LoadScene(string sceneAssetName, LoadSceneCallbacks loadSceneCallbacks)
        {
            LoadScene(sceneAssetName, DefaultPriority, loadSceneCallbacks, null);
        }

        /// <summary>
        /// 异步加载场景。
        /// </summary>
        /// <param name="sceneAssetName">要加载场景资源的名称。</param>
        /// <param name="priority">加载场景资源的优先级。</param>
        /// <param name="loadSceneCallbacks">加载场景回调函数集。</param>
        public void LoadScene(string sceneAssetName, int priority, LoadSceneCallbacks loadSceneCallbacks)
        {
            LoadScene(sceneAssetName, priority, loadSceneCallbacks, null);
        }

        /// <summary>
        /// 异步加载场景。
        /// </summary>
        /// <param name="sceneAssetName">要加载场景资源的名称。</param>
        /// <param name="loadSceneCallbacks">加载场景回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadScene(string sceneAssetName, LoadSceneCallbacks loadSceneCallbacks, object userData)
        {
            LoadScene(sceneAssetName, DefaultPriority, loadSceneCallbacks, userData);
        }

        /// <summary>
        /// 异步加载场景。
        /// </summary>
        /// <param name="sceneAssetName">要加载场景资源的名称。</param>
        /// <param name="priority">加载场景资源的优先级。</param>
        /// <param name="loadSceneCallbacks">加载场景回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadScene(string sceneAssetName, int priority, LoadSceneCallbacks loadSceneCallbacks, object userData)
        {
            if (string.IsNullOrEmpty(sceneAssetName))
            {
                Log.Error("要加载的场景名称为空。");
                return;
            }

            if (loadSceneCallbacks == null)
            {
                Log.Error("加载场景 '{0}' 的回调函数集为空。", sceneAssetName);
                return;
            }

            LoadTask task = new LoadTask();
            task.AssetName = sceneAssetName;
            task.UserData = userData;
            task.SceneCallbacks = loadSceneCallbacks;
            task.Priority = priority;
            task.IsScene = true;
            task.StartTime = (float)NowSeconds();

            LoadAssetInternal(task);
        }

        /// <summary>
        /// 异步卸载场景。
        /// </summary>
        /// <param name="sceneAssetName">要卸载场景资源的名称。</param>
        /// <param name="unloadSceneCallbacks">卸载场景回调函数集。</param>
        public void UnloadScene(string sceneAssetName, UnloadSceneCallbacks unloadSceneCallbacks)
        {
            UnloadScene(sceneAssetName, unloadSceneCallbacks, null);
        }

        /// <summary>
        /// 异步卸载场景。
        /// </summary>
        /// <param name="sceneAssetName">要卸载场景资源的名称。</param>
        /// <param name="unloadSceneCallbacks">卸载场景回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void UnloadScene(string sceneAssetName, UnloadSceneCallbacks unloadSceneCallbacks, object userData)
        {
            if (string.IsNullOrEmpty(sceneAssetName))
            {
                Log.Error("要卸载的场景名称为空。");
                return;
            }

            if (unloadSceneCallbacks == null)
            {
                Log.Error("卸载场景 '{0}' 的回调函数集为空。", sceneAssetName);
                return;
            }

            AssetEntry entry;
            if (m_Manifest == null || !m_AssetEntries.TryGetValue(sceneAssetName, out entry) || !entry.Loaded)
            {
                if (unloadSceneCallbacks.UnloadSceneFailureCallback != null)
                {
                    unloadSceneCallbacks.UnloadSceneFailureCallback(sceneAssetName, userData);
                }

                return;
            }

            if (m_ResourceHelper != null)
            {
                m_ResourceHelper.UnloadScene(sceneAssetName, unloadSceneCallbacks, userData);
            }
            else if (unloadSceneCallbacks.UnloadSceneSuccessCallback != null)
            {
                unloadSceneCallbacks.UnloadSceneSuccessCallback(sceneAssetName, userData);
            }

            if (entry.RefCount > 0)
            {
                entry.RefCount--;
            }

            entry.LastUseTime = (float)NowSeconds();
        }

        #endregion

        #region 检查资源

        /// <summary>
        /// 检查资源是否存在。
        /// </summary>
        /// <param name="assetName">要检查资源的名称。</param>
        /// <returns>检查资源是否存在的结果。</returns>
        public HasAssetResult HasAsset(string assetName)
        {
            if (string.IsNullOrEmpty(assetName))
            {
                return HasAssetResult.NotExist;
            }

            if (m_Manifest == null)
            {
                return HasAssetResult.NotReady;
            }

            ManifestAsset info = ResolveAssetInfo(assetName);
            if (info == null)
            {
                return HasAssetResult.NotExist;
            }

            string path = ResolveAssetPath(info.Path);
            if (info.IsBinary)
            {
                return GodotResourceFile.Exists(path) ? HasAssetResult.BinaryOnDisk : HasAssetResult.NotExist;
            }

            if (GodotResourceFile.Exists(path))
            {
                return HasAssetResult.AssetOnDisk;
            }

            // 导入资源（纹理/音频等）的源文件可能已被替换成导入产物，此时只有 ResourceLoader 认得。
            if (ResourceLoader.Exists(path))
            {
                return HasAssetResult.AssetOnFileSystem;
            }

            return HasAssetResult.NotExist;
        }

        /// <summary>
        /// 获取所有加载资源任务的信息。
        /// </summary>
        /// <returns>所有加载资源任务的信息。</returns>
        public TaskInfo[] GetAllLoadAssetInfos()
        {
            List<TaskInfo> results = new List<TaskInfo>();
            GetAllLoadAssetInfos(results);
            return results.ToArray();
        }

        /// <summary>
        /// 获取所有加载资源任务的信息。
        /// </summary>
        /// <param name="results">所有加载资源任务的信息。</param>
        public void GetAllLoadAssetInfos(List<TaskInfo> results)
        {
            if (results == null)
            {
                throw new GameFrameworkException("Results is invalid.");
            }

            results.Clear();
            foreach (KeyValuePair<string, LoadRequest> pair in m_LoadRequests)
            {
                LoadRequest request = pair.Value;
                LoadTask firstTask = request.Waiters.Count > 0 ? request.Waiters[0] : null;
                results.Add(new TaskInfo(
                    request.SerialId,
                    request.AssetName,
                    request.Priority,
                    firstTask == null ? null : firstTask.UserData,
                    request.Status,
                    string.Format("Load asset '{0}'.", request.AssetName)));
            }
        }

        #endregion

        #region 二进制资源

        /// <summary>
        /// 获取二进制资源的实际路径。
        /// </summary>
        /// <param name="binaryAssetName">要获取实际路径的二进制资源的名称。</param>
        /// <returns>二进制资源的实际路径。</returns>
        /// <remarks>此方法仅适用于二进制资源存储在磁盘（而非文件系统）中的情况。本移植没有文件系统，因此始终返回磁盘路径或 null。</remarks>
        public string GetBinaryPath(string binaryAssetName)
        {
            ManifestAsset info = GetBinaryInfo(binaryAssetName);
            if (info == null)
            {
                return null;
            }

            string path = ResolveAssetPath(info.Path);
            if (!GodotResourceFile.Exists(path))
            {
                return null;
            }

            return GodotResourceFile.GetAbsolutePath(path);
        }

        /// <summary>
        /// 获取二进制资源的实际路径。
        /// </summary>
        /// <param name="binaryAssetName">要获取实际路径的二进制资源的名称。</param>
        /// <param name="storageInReadOnly">二进制资源是否存储在只读区中。</param>
        /// <param name="storageInFileSystem">二进制资源是否存储在文件系统中。</param>
        /// <param name="relativePath">二进制资源或存储二进制资源的文件系统，相对于只读区或者读写区的相对路径。</param>
        /// <param name="fileName">若二进制资源存储在文件系统中，则指示二进制资源在文件系统中的名称，否则此参数返回空。</param>
        /// <returns>是否获取二进制资源的实际路径成功。</returns>
        public bool GetBinaryPath(string binaryAssetName, out bool storageInReadOnly, out bool storageInFileSystem, out string relativePath, out string fileName)
        {
            storageInReadOnly = false;
            storageInFileSystem = false;
            relativePath = null;
            fileName = null;

            ManifestAsset info = GetBinaryInfo(binaryAssetName);
            if (info == null)
            {
                return false;
            }

            string path = ResolveAssetPath(info.Path);
            if (!GodotResourceFile.Exists(path))
            {
                return false;
            }

            storageInReadOnly = path.StartsWith(m_ReadOnlyPath, StringComparison.Ordinal);
            relativePath = GodotResourceFile.GetRelativePath(storageInReadOnly ? m_ReadOnlyPath : m_ReadWritePath, path);
            fileName = string.Empty;
            return true;
        }

        /// <summary>
        /// 获取二进制资源的长度。
        /// </summary>
        /// <param name="binaryAssetName">要获取长度的二进制资源的名称。</param>
        /// <returns>二进制资源的长度。</returns>
        public int GetBinaryLength(string binaryAssetName)
        {
            ManifestAsset info = GetBinaryInfo(binaryAssetName);
            if (info == null)
            {
                return -1;
            }

            string path = ResolveAssetPath(info.Path);
            long length = GodotResourceFile.GetLength(path);
            if (length >= 0L)
            {
                return (int)length;
            }

            return (int)info.Length;
        }

        /// <summary>
        /// 异步加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载二进制资源的名称。</param>
        /// <param name="loadBinaryCallbacks">加载二进制资源回调函数集。</param>
        public void LoadBinary(string binaryAssetName, LoadBinaryCallbacks loadBinaryCallbacks)
        {
            LoadBinary(binaryAssetName, loadBinaryCallbacks, null);
        }

        /// <summary>
        /// 异步加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载二进制资源的名称。</param>
        /// <param name="loadBinaryCallbacks">加载二进制资源回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadBinary(string binaryAssetName, LoadBinaryCallbacks loadBinaryCallbacks, object userData)
        {
            if (loadBinaryCallbacks == null)
            {
                Log.Error("加载二进制资源 '{0}' 的回调函数集为空。", binaryAssetName);
                return;
            }

            if (m_Manifest == null)
            {
                FailBinary(binaryAssetName, LoadResourceStatus.NotReady, "资源清单尚未初始化。", loadBinaryCallbacks, userData);
                return;
            }

            ManifestAsset info = ResolveAssetInfo(binaryAssetName, isBinary: true);
            if (info == null)
            {
                FailBinary(binaryAssetName, LoadResourceStatus.NotExist, string.Format("二进制资源 '{0}' 不在资源清单中。", binaryAssetName), loadBinaryCallbacks, userData);
                return;
            }

            string path = ResolveAssetPath(info.Path);
            if (!GodotResourceFile.Exists(path))
            {
                FailBinary(binaryAssetName, LoadResourceStatus.NotExist, string.Format("二进制资源 '{0}' 的文件 '{1}' 不存在。", binaryAssetName, path), loadBinaryCallbacks, userData);
                return;
            }

            float startTime = (float)NowSeconds();
            ReadBytesAsync(path, (bytes, errorMessage) =>
            {
                if (bytes == null)
                {
                    FailBinary(binaryAssetName, LoadResourceStatus.AssetError, errorMessage ?? "读取二进制资源失败。", loadBinaryCallbacks, userData);
                    return;
                }

                if (loadBinaryCallbacks.LoadBinarySuccessCallback != null)
                {
                    loadBinaryCallbacks.LoadBinarySuccessCallback(binaryAssetName, bytes, (float)NowSeconds() - startTime, userData);
                }
            });
        }

        /// <summary>
        /// 从文件系统中加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载二进制资源的名称。</param>
        /// <returns>存储加载二进制资源的二进制流。</returns>
        public byte[] LoadBinaryFromFileSystem(string binaryAssetName)
        {
            return ReadBinaryAll(binaryAssetName);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载二进制资源的名称。</param>
        /// <param name="buffer">存储加载二进制资源的二进制流。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinaryFromFileSystem(string binaryAssetName, byte[] buffer)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            return LoadBinaryFromFileSystem(binaryAssetName, buffer, 0, buffer.Length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载二进制资源的名称。</param>
        /// <param name="buffer">存储加载二进制资源的二进制流。</param>
        /// <param name="startIndex">存储加载二进制资源的二进制流的起始位置。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinaryFromFileSystem(string binaryAssetName, byte[] buffer, int startIndex)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            return LoadBinaryFromFileSystem(binaryAssetName, buffer, startIndex, buffer.Length - startIndex);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源。
        /// </summary>
        /// <param name="binaryAssetName">要加载二进制资源的名称。</param>
        /// <param name="buffer">存储加载二进制资源的二进制流。</param>
        /// <param name="startIndex">存储加载二进制资源的二进制流的起始位置。</param>
        /// <param name="length">存储加载二进制资源的二进制流的长度。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinaryFromFileSystem(string binaryAssetName, byte[] buffer, int startIndex, int length)
        {
            return CopyBinary(binaryAssetName, 0, buffer, startIndex, length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源的片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载片段的二进制资源的名称。</param>
        /// <param name="length">要加载片段的长度。</param>
        /// <returns>存储加载二进制资源片段内容的二进制流。</returns>
        public byte[] LoadBinarySegmentFromFileSystem(string binaryAssetName, int length)
        {
            return LoadBinarySegmentFromFileSystem(binaryAssetName, 0, length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源的片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载片段的二进制资源的名称。</param>
        /// <param name="offset">要加载片段的偏移。</param>
        /// <param name="length">要加载片段的长度。</param>
        /// <returns>存储加载二进制资源片段内容的二进制流。</returns>
        public byte[] LoadBinarySegmentFromFileSystem(string binaryAssetName, int offset, int length)
        {
            byte[] bytes = ReadBinaryAll(binaryAssetName);
            if (bytes == null)
            {
                return null;
            }

            int start = Math.Max(0, Math.Min(offset, bytes.Length));
            int count = Math.Max(0, Math.Min(length, bytes.Length - start));
            byte[] result = new byte[count];
            if (count > 0)
            {
                Array.Copy(bytes, start, result, 0, count);
            }

            return result;
        }

        /// <summary>
        /// 从文件系统中加载二进制资源的片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载片段的二进制资源的名称。</param>
        /// <param name="buffer">存储加载二进制资源片段内容的二进制流。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinarySegmentFromFileSystem(string binaryAssetName, byte[] buffer)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            return CopyBinary(binaryAssetName, 0, buffer, 0, buffer.Length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源的片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载片段的二进制资源的名称。</param>
        /// <param name="buffer">存储加载二进制资源片段内容的二进制流。</param>
        /// <param name="length">要加载片段的长度。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinarySegmentFromFileSystem(string binaryAssetName, byte[] buffer, int length)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            return CopyBinary(binaryAssetName, 0, buffer, 0, length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源的片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载片段的二进制资源的名称。</param>
        /// <param name="buffer">存储加载二进制资源片段内容的二进制流。</param>
        /// <param name="startIndex">存储加载二进制资源片段内容的二进制流的起始位置。</param>
        /// <param name="length">要加载片段的长度。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinarySegmentFromFileSystem(string binaryAssetName, byte[] buffer, int startIndex, int length)
        {
            return CopyBinary(binaryAssetName, 0, buffer, startIndex, length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源的片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载片段的二进制资源的名称。</param>
        /// <param name="offset">要加载片段的偏移。</param>
        /// <param name="buffer">存储加载二进制资源片段内容的二进制流。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinarySegmentFromFileSystem(string binaryAssetName, int offset, byte[] buffer)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            return CopyBinary(binaryAssetName, offset, buffer, 0, buffer.Length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源的片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载片段的二进制资源的名称。</param>
        /// <param name="offset">要加载片段的偏移。</param>
        /// <param name="buffer">存储加载二进制资源片段内容的二进制流。</param>
        /// <param name="length">要加载片段的长度。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinarySegmentFromFileSystem(string binaryAssetName, int offset, byte[] buffer, int length)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            return CopyBinary(binaryAssetName, offset, buffer, 0, length);
        }

        /// <summary>
        /// 从文件系统中加载二进制资源的片段。
        /// </summary>
        /// <param name="binaryAssetName">要加载片段的二进制资源的名称。</param>
        /// <param name="offset">要加载片段的偏移。</param>
        /// <param name="buffer">存储加载二进制资源片段内容的二进制流。</param>
        /// <param name="startIndex">存储加载二进制资源片段内容的二进制流的起始位置。</param>
        /// <param name="length">要加载片段的长度。</param>
        /// <returns>实际加载了多少字节。</returns>
        public int LoadBinarySegmentFromFileSystem(string binaryAssetName, int offset, byte[] buffer, int startIndex, int length)
        {
            return CopyBinary(binaryAssetName, offset, buffer, startIndex, length);
        }

        #endregion

        #region 加载调度（内部）

        private void UpdateLoadRequests()
        {
            FlushDeferredCompletions();

            if (m_WaitingRequests.Count == 0)
            {
                PollAgents();
                return;
            }

            // 先快照：回调里可能再次调用 LoadAsset，不能让新请求混进本帧的迭代。
            LoadRequest[] candidates = m_WaitingRequests.ToArray();
            m_WaitingRequests.Clear();
            Array.Sort(candidates, CompareLoadRequest);

            int freeAgentCount = LoadFreeAgentCount;
            for (int i = 0; i < candidates.Length; i++)
            {
                LoadRequest request = candidates[i];
                if (request.Status != TaskStatus.Todo)
                {
                    continue;
                }

                if (request.Waiters.Count == 0 && request.Dependents.Count == 0)
                {
                    // 请求已无意义（调用方全部消失），直接丢弃，避免泄漏。
                    m_LoadRequests.Remove(request.AssetName);
                    continue;
                }

                if (request.Failed)
                {
                    FailLoadRequest(request, request.FailStatus, request.FailMessage);
                    continue;
                }

                if (request.PendingDependencyCount > 0 || freeAgentCount <= 0)
                {
                    m_WaitingRequests.Add(request);
                    continue;
                }

                StartLoadRequest(request);
                freeAgentCount--;
            }

            PollAgents();
        }

        private void PollAgents()
        {
            for (int i = 0; i < m_Agents.Count; i++)
            {
                ResourceAgent agent = m_Agents[i];
                if (!agent.Busy)
                {
                    continue;
                }

                IGodotLoadResourceAgentPoller poller = agent.Helper as IGodotLoadResourceAgentPoller;
                if (poller != null)
                {
                    poller.Poll();
                }
            }
        }

        private void FlushDeferredCompletions()
        {
            if (m_DeferredCompletions.Count == 0)
            {
                return;
            }

            Action[] actions = m_DeferredCompletions.ToArray();
            m_DeferredCompletions.Clear();
            for (int i = 0; i < actions.Length; i++)
            {
                try
                {
                    actions[i]();
                }
                catch (Exception exception)
                {
                    Log.Error("执行延迟的资源回调失败：{0}", exception);
                }
            }
        }

        private static int CompareLoadRequest(LoadRequest left, LoadRequest right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            // 优先级数值越大越先加载；同优先级按提交顺序。
            int result = right.Priority.CompareTo(left.Priority);
            if (result != 0)
            {
                return result;
            }

            return left.SerialId.CompareTo(right.SerialId);
        }

        private void LoadAssetInternal(LoadTask task)
        {
            string assetName = task.AssetName;

            if (!m_Initialized || m_Manifest == null)
            {
                FailTaskDirect(task, LoadResourceStatus.NotReady, "资源清单尚未初始化。");
                return;
            }

            ManifestAsset info = ResolveAssetInfo(assetName);
            if (info == null)
            {
                FailTaskDirect(task, LoadResourceStatus.NotExist, string.Format("资源 '{0}' 不在资源清单中。", assetName));
                return;
            }

            if (info.IsBinary)
            {
                FailTaskDirect(task, LoadResourceStatus.TypeError,
                    string.Format("资源 '{0}' 是二进制资源（type = '{1}'），请使用 LoadBinary。", assetName, info.Type));
                return;
            }

            AssetEntry entry = GetOrCreateAssetEntry(info);
            entry.RefCount++;
            entry.LastUseTime = (float)NowSeconds();
            if (task.Priority > entry.Priority)
            {
                entry.Priority = task.Priority;
            }

            if (entry.Loaded && !entry.Pending)
            {
                // 命中对象池：回调延后到下一帧，保证“加载一定异步”。
                object cachedAsset = entry.Asset;
                m_DeferredCompletions.Add(() => CompleteTask(task, cachedAsset));
                return;
            }

            LoadRequest request = GetOrCreateRequest(info);
            if (request == null)
            {
                if (entry.RefCount > 0)
                {
                    entry.RefCount--;
                }

                FailTaskDirect(task, LoadResourceStatus.DependencyError, string.Format("资源 '{0}' 的依赖存在循环依赖。", assetName));
                return;
            }

            request.Waiters.Add(task);
            if (task.Priority > request.Priority)
            {
                request.Priority = task.Priority;
            }
        }

        private LoadRequest GetOrCreateRequest(ManifestAsset info)
        {
            if (m_CreatingRequests.Contains(info.Name))
            {
                Log.Error("资源 '{0}' 存在循环依赖，加载请求已取消。", info.Name);
                return null;
            }

            LoadRequest request;
            if (m_LoadRequests.TryGetValue(info.Name, out request))
            {
                return request;
            }

            m_CreatingRequests.Add(info.Name);
            try
            {
                request = new LoadRequest();
                request.SerialId = ++m_Serial;
                request.AssetName = info.Name;
                request.Info = info;
                request.Path = ResolveAssetPath(info.Path);
                request.Status = TaskStatus.Todo;
                request.Priority = DefaultPriority;
                m_LoadRequests.Add(info.Name, request);

                AssetEntry entry = GetOrCreateAssetEntry(info);
                entry.Pending = true;

                bool dependencyError = false;
                for (int i = 0; i < info.Dependencies.Count; i++)
                {
                    string dependencyName = info.Dependencies[i];
                    if (string.IsNullOrEmpty(dependencyName) || request.DirectDependencies.Contains(dependencyName))
                    {
                        continue;
                    }

                    ManifestAsset dependencyInfo = m_Manifest.GetAsset(dependencyName);
                    if (dependencyInfo == null)
                    {
                        Log.Error("资源 '{0}' 依赖的资源 '{1}' 不在资源清单中。", info.Name, dependencyName);
                        dependencyError = true;
                        break;
                    }

                    request.DirectDependencies.Add(dependencyName);
                    request.TotalDependencyCount++;

                    AssetEntry dependencyEntry = GetOrCreateAssetEntry(dependencyInfo);
                    if (dependencyEntry.Loaded)
                    {
                        continue;
                    }

                    LoadRequest dependencyRequest = GetOrCreateRequest(dependencyInfo);
                    if (dependencyRequest == null)
                    {
                        dependencyError = true;
                        break;
                    }

                    request.PendingDependencyCount++;
                    if (!dependencyRequest.Dependents.Contains(request))
                    {
                        dependencyRequest.Dependents.Add(request);
                    }
                }

                if (dependencyError)
                {
                    request.Failed = true;
                    request.FailStatus = LoadResourceStatus.DependencyError;
                    request.FailMessage = string.Format("资源 '{0}' 的依赖缺失或存在循环依赖。", info.Name);
                }

                m_WaitingRequests.Add(request);
                return request;
            }
            finally
            {
                m_CreatingRequests.Remove(info.Name);
            }
        }

        private void StartLoadRequest(LoadRequest request)
        {
            ResourceAgent agent = GetFreeAgent();
            if (agent == null)
            {
                m_WaitingRequests.Add(request);
                return;
            }

            request.Status = TaskStatus.Doing;
            request.StartTime = (float)NowSeconds();
            request.Agent = agent;
            agent.Request = request;

            agent.Helper.ReadFile(request.Path);
        }

        private void ReleaseAgent(ResourceAgent agent)
        {
            if (agent == null)
            {
                return;
            }

            agent.Request = null;
            agent.Helper.Reset();
        }

        private void OnAgentHelperUpdate(object sender, LoadResourceAgentHelperUpdateEventArgs e)
        {
            ResourceAgent agent = FindAgentByHelper(sender);
            if (agent == null || agent.Request == null)
            {
                return;
            }

            LoadRequest request = agent.Request;
            for (int i = 0; i < request.Waiters.Count; i++)
            {
                LoadTask task = request.Waiters[i];
                if (task.IsScene)
                {
                    if (task.SceneCallbacks != null && task.SceneCallbacks.LoadSceneUpdateCallback != null)
                    {
                        task.SceneCallbacks.LoadSceneUpdateCallback(task.AssetName, e.Progress, task.UserData);
                    }
                }
                else if (task.AssetCallbacks != null && task.AssetCallbacks.LoadAssetUpdateCallback != null)
                {
                    task.AssetCallbacks.LoadAssetUpdateCallback(task.AssetName, e.Progress, task.UserData);
                }
            }
        }

        private void OnAgentHelperReadFileComplete(object sender, LoadResourceAgentHelperReadFileCompleteEventArgs e)
        {
            ResourceAgent agent = FindAgentByHelper(sender);
            if (agent == null || agent.Request == null)
            {
                return;
            }

            LoadRequest request = agent.Request;
            LoadTask firstTask = request.Waiters.Count > 0 ? request.Waiters[0] : null;
            Type assetType = firstTask == null ? null : firstTask.AssetType;
            bool isScene = firstTask != null && firstTask.IsScene;

            agent.Helper.LoadAsset(e.Resource, request.AssetName, assetType, isScene);
        }

        private void OnAgentHelperLoadComplete(object sender, LoadResourceAgentHelperLoadCompleteEventArgs e)
        {
            ResourceAgent agent = FindAgentByHelper(sender);
            if (agent == null || agent.Request == null)
            {
                return;
            }

            LoadRequest request = agent.Request;
            CompleteLoadRequest(request, e.Asset);
            ReleaseAgent(agent);
        }

        private void OnAgentHelperError(object sender, LoadResourceAgentHelperErrorEventArgs e)
        {
            ResourceAgent agent = FindAgentByHelper(sender);
            if (agent == null)
            {
                Log.Warning("收到未知加载资源代理的错误事件：{0}", e.ErrorMessage);
                return;
            }

            LoadRequest request = agent.Request;
            if (request != null)
            {
                FailLoadRequest(request, e.Status, e.ErrorMessage);
            }

            ReleaseAgent(agent);
        }

        private void CompleteLoadRequest(LoadRequest request, object asset)
        {
            if (request.Status == TaskStatus.Done)
            {
                return;
            }

            request.Status = TaskStatus.Done;
            m_LoadRequests.Remove(request.AssetName);

            AssetEntry entry;
            if (m_AssetEntries.TryGetValue(request.AssetName, out entry))
            {
                entry.Pending = false;
                entry.Failed = false;

                ResourceInfo resourceInfo = GetOrCreateResourceInfo(request.Path, request.Info.Type);
                resourceInfo.Resource = asset as Resource;
                resourceInfo.RefCount++;
                resourceInfo.LastUseTime = (float)NowSeconds();
                resourceInfo.Priority = request.Priority;
                entry.ResourceInfo = resourceInfo;

                // 父资源持有直接依赖的引用，卸载时一起释放。
                entry.DependencyNames.Clear();
                for (int i = 0; i < request.DirectDependencies.Count; i++)
                {
                    AssetEntry dependencyEntry;
                    if (m_AssetEntries.TryGetValue(request.DirectDependencies[i], out dependencyEntry) && dependencyEntry.Loaded)
                    {
                        dependencyEntry.RefCount++;
                        dependencyEntry.LastUseTime = (float)NowSeconds();
                        entry.DependencyNames.Add(request.DirectDependencies[i]);
                    }
                    else
                    {
                        Log.Warning("资源 '{0}' 的依赖 '{1}' 尚未加载完成，依赖引用未建立。", request.AssetName, request.DirectDependencies[i]);
                    }
                }
            }

            LoadTask[] waiters = request.Waiters.ToArray();
            request.Waiters.Clear();
            for (int i = 0; i < waiters.Length; i++)
            {
                CompleteTask(waiters[i], asset);
            }

            LoadRequest[] dependents = request.Dependents.ToArray();
            request.Dependents.Clear();
            for (int i = 0; i < dependents.Length; i++)
            {
                LoadRequest dependent = dependents[i];
                if (dependent.PendingDependencyCount > 0)
                {
                    dependent.PendingDependencyCount--;
                }

                dependent.LoadedDependencyCount++;
                NotifyDependencyLoaded(dependent, request.AssetName);
            }
        }

        private void FailLoadRequest(LoadRequest request, LoadResourceStatus status, string errorMessage)
        {
            if (request == null || request.Status == TaskStatus.Done)
            {
                return;
            }

            request.Status = TaskStatus.Done;
            m_LoadRequests.Remove(request.AssetName);

            AssetEntry entry;
            if (m_AssetEntries.TryGetValue(request.AssetName, out entry))
            {
                entry.Pending = false;
                entry.Failed = true;
            }

            LoadTask[] waiters = request.Waiters.ToArray();
            request.Waiters.Clear();
            for (int i = 0; i < waiters.Length; i++)
            {
                if (entry != null && entry.RefCount > 0)
                {
                    entry.RefCount--;
                }

                FailTaskDirect(waiters[i], status, errorMessage);
            }

            LoadRequest[] dependents = request.Dependents.ToArray();
            request.Dependents.Clear();
            for (int i = 0; i < dependents.Length; i++)
            {
                FailLoadRequest(dependents[i], LoadResourceStatus.DependencyError,
                    string.Format("依赖资源 '{0}' 加载失败：{1}", request.AssetName, errorMessage));
            }
        }

        private void CompleteTask(LoadTask task, object asset)
        {
            float duration = (float)NowSeconds() - task.StartTime;

            if (task.IsScene)
            {
                PackedScene scene = asset as PackedScene;
                if (scene == null)
                {
                    FailTaskWithRefund(task, LoadResourceStatus.TypeError, string.Format("资源 '{0}' 不是场景（PackedScene）。", task.AssetName));
                    return;
                }

                if (task.SceneCallbacks != null && task.SceneCallbacks.LoadSceneSuccessCallback != null)
                {
                    task.SceneCallbacks.LoadSceneSuccessCallback(task.AssetName, duration, task.UserData);
                }

                return;
            }

            if (task.AssetType != null && !task.AssetType.IsInstanceOfType(asset))
            {
                FailTaskWithRefund(task, LoadResourceStatus.TypeError,
                    string.Format("资源 '{0}' 的实际类型 '{1}' 与期望类型 '{2}' 不一致。", task.AssetName, asset == null ? "null" : asset.GetType().Name, task.AssetType.Name));
                return;
            }

            if (task.AssetCallbacks != null && task.AssetCallbacks.LoadAssetSuccessCallback != null)
            {
                task.AssetCallbacks.LoadAssetSuccessCallback(task.AssetName, asset, duration, task.UserData);
            }
        }

        private void NotifyDependencyLoaded(LoadRequest dependent, string dependencyAssetName)
        {
            for (int i = 0; i < dependent.Waiters.Count; i++)
            {
                LoadTask task = dependent.Waiters[i];
                if (task.IsScene)
                {
                    if (task.SceneCallbacks != null && task.SceneCallbacks.LoadSceneDependencyAssetCallback != null)
                    {
                        task.SceneCallbacks.LoadSceneDependencyAssetCallback(dependent.AssetName, dependencyAssetName, dependent.LoadedDependencyCount, dependent.TotalDependencyCount, task.UserData);
                    }
                }
                else if (task.AssetCallbacks != null && task.AssetCallbacks.LoadAssetDependencyAssetCallback != null)
                {
                    task.AssetCallbacks.LoadAssetDependencyAssetCallback(dependent.AssetName, dependencyAssetName, dependent.LoadedDependencyCount, dependent.TotalDependencyCount, task.UserData);
                }
            }
        }

        private void FailTaskWithRefund(LoadTask task, LoadResourceStatus status, string errorMessage)
        {
            AssetEntry entry;
            if (m_AssetEntries.TryGetValue(task.AssetName, out entry) && entry.RefCount > 0)
            {
                entry.RefCount--;
            }

            FailTaskDirect(task, status, errorMessage);
        }

        private void FailTaskDirect(LoadTask task, LoadResourceStatus status, string errorMessage)
        {
            if (task.IsScene)
            {
                if (task.SceneCallbacks != null && task.SceneCallbacks.LoadSceneFailureCallback != null)
                {
                    task.SceneCallbacks.LoadSceneFailureCallback(task.AssetName, status, errorMessage, task.UserData);
                }

                return;
            }

            if (task.AssetCallbacks != null && task.AssetCallbacks.LoadAssetFailureCallback != null)
            {
                task.AssetCallbacks.LoadAssetFailureCallback(task.AssetName, status, errorMessage, task.UserData);
            }
        }

        private ManifestAsset GetBinaryInfo(string binaryAssetName)
        {
            if (string.IsNullOrEmpty(binaryAssetName) || m_Manifest == null)
            {
                return null;
            }

            return ResolveAssetInfo(binaryAssetName, isBinary: true);
        }

        private byte[] ReadBinaryAll(string binaryAssetName)
        {
            ManifestAsset info = GetBinaryInfo(binaryAssetName);
            if (info == null)
            {
                Log.Warning("二进制资源 '{0}' 不在资源清单中。", binaryAssetName);
                return null;
            }

            byte[] bytes = GodotResourceFile.ReadAllBytes(ResolveAssetPath(info.Path));
            if (bytes == null)
            {
                Log.Warning("二进制资源 '{0}' 读取失败。", binaryAssetName);
            }

            return bytes;
        }

        private int CopyBinary(string binaryAssetName, int offset, byte[] buffer, int startIndex, int length)
        {
            if (buffer == null)
            {
                throw new GameFrameworkException("Buffer is invalid.");
            }

            byte[] bytes = ReadBinaryAll(binaryAssetName);
            if (bytes == null)
            {
                return 0;
            }

            int sourceStart = Math.Max(0, Math.Min(offset, bytes.Length));
            int count = Math.Min(bytes.Length - sourceStart, length);
            if (count > buffer.Length - startIndex)
            {
                count = buffer.Length - startIndex;
            }

            if (count <= 0)
            {
                return 0;
            }

            Array.Copy(bytes, sourceStart, buffer, startIndex, count);
            return count;
        }

        private void FailBinary(string binaryAssetName, LoadResourceStatus status, string errorMessage, LoadBinaryCallbacks loadBinaryCallbacks, object userData)
        {
            if (loadBinaryCallbacks.LoadBinaryFailureCallback != null)
            {
                loadBinaryCallbacks.LoadBinaryFailureCallback(binaryAssetName, status, errorMessage, userData);
            }
        }

        private void ReadBytesAsync(string path, Action<byte[], string> onCompleted)
        {
            string absolutePath = GodotResourceFile.GetAbsolutePath(path);
            bool isRealFile = !string.IsNullOrEmpty(absolutePath) && System.IO.File.Exists(absolutePath);
            if (isRealFile)
            {
                System.Threading.Tasks.Task.Run(() =>
                {
                    byte[] bytes = null;
                    string errorMessage = null;
                    try
                    {
                        bytes = System.IO.File.ReadAllBytes(absolutePath);
                    }
                    catch (Exception exception)
                    {
                        errorMessage = exception.Message;
                    }

                    MainThreadDispatcher.Enqueue(() => onCompleted(bytes, errorMessage));
                });

                return;
            }

            // pck 内的文件只能主线程读，但完成回调仍统一经主线程派发，保持调用时序一致。
            byte[] content = GodotResourceFile.ReadAllBytes(path);
            MainThreadDispatcher.Enqueue(() => onCompleted(content, content == null ? "读取文件失败。" : null));
        }

        #endregion
    }
}
