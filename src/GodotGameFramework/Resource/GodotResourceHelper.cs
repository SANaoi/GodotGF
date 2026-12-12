//------------------------------------------------------------
// Game Framework - Godot port
// Copyright © 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework.Resource;
using Godot;
using System;
using System.Threading.Tasks;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 资源辅助器（Godot 实现）。
    /// </summary>
    /// <remarks>
    /// 对应上游 <c>DefaultResourceHelper</c>，但语义按 Godot 改写：
    /// <list type="bullet">
    /// <item><see cref="LoadBytes"/>：读文件字节。<c>user://</c> / 磁盘文件走线程池（不阻塞主线程），
    ///       <c>res://</c>（导出后位于 pck 内）走主线程的 Godot <see cref="Godot.FileAccess"/>，
    ///       结果统一经 <see cref="MainThreadDispatcher"/> 回到主线程再回调；</item>
    /// <item><see cref="UnloadScene"/>：Godot 没有“场景包”概念，这里只通知成功，节点释放由调用方负责；</item>
    /// <item><see cref="Release"/>：Godot 的 <c>RefCounted</c> 由引用计数 + GC 管理，这里只做空实现并记录日志。</item>
    /// </list>
    /// </remarks>
    public sealed partial class GodotResourceHelper : IResourceHelper
    {
        /// <summary>
        /// 直接从指定文件路径加载数据流。
        /// </summary>
        /// <param name="fileUri">文件路径。</param>
        /// <param name="loadBytesCallbacks">加载数据流回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void LoadBytes(string fileUri, LoadBytesCallbacks loadBytesCallbacks, object userData)
        {
            if (loadBytesCallbacks == null)
            {
                Log.Error("加载数据流回调函数集为空，文件 '{0}'。", fileUri);
                return;
            }

            float startTime = (float)(TimeSeconds());
            if (string.IsNullOrEmpty(fileUri))
            {
                DispatchFailure(fileUri, "文件路径为空。", loadBytesCallbacks, userData);
                return;
            }

            if (!GodotResourceFile.Exists(fileUri))
            {
                DispatchFailure(fileUri, string.Format("文件 '{0}' 不存在。", fileUri), loadBytesCallbacks, userData);
                return;
            }

            string absolutePath = GodotResourceFile.GetAbsolutePath(fileUri);
            bool isRealFile = !string.IsNullOrEmpty(absolutePath) && System.IO.File.Exists(absolutePath);

            if (isRealFile)
            {
                // 真实文件：后台线程读取，避免大文件卡住主线程。
                Task.Run(() =>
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

                    MainThreadDispatcher.Enqueue(() =>
                    {
                        if (bytes == null)
                        {
                            loadBytesCallbacks.LoadBytesFailureCallback(fileUri, errorMessage ?? "读取文件失败。", userData);
                            return;
                        }

                        float duration = (float)(TimeSeconds()) - startTime;
                        loadBytesCallbacks.LoadBytesSuccessCallback(fileUri, bytes, duration, userData);
                    });
                });

                return;
            }

            // pck 内的文件：Godot 的资源系统不是线程安全的，只能主线程读，再派发回主线程（保持回调时序一致）。
            byte[] content = GodotResourceFile.ReadAllBytes(fileUri);
            if (content == null)
            {
                DispatchFailure(fileUri, string.Format("读取文件 '{0}' 失败。", fileUri), loadBytesCallbacks, userData);
                return;
            }

            MainThreadDispatcher.Enqueue(() =>
            {
                float duration = (float)(TimeSeconds()) - startTime;
                loadBytesCallbacks.LoadBytesSuccessCallback(fileUri, content, duration, userData);
            });
        }

        /// <summary>
        /// 卸载场景。
        /// </summary>
        /// <param name="sceneAssetName">场景资源名称。</param>
        /// <param name="unloadSceneCallbacks">卸载场景回调函数集。</param>
        /// <param name="userData">用户自定义数据。</param>
        public void UnloadScene(string sceneAssetName, UnloadSceneCallbacks unloadSceneCallbacks, object userData)
        {
            // Godot 的场景在 ChangeSceneToPacked / QueueFree 时由引擎释放；这里只回掉成功，
            // 真正的节点释放交给调用方（见 ResourceLimitations.SceneUnloadPartial）。
            if (unloadSceneCallbacks != null && unloadSceneCallbacks.UnloadSceneSuccessCallback != null)
            {
                unloadSceneCallbacks.UnloadSceneSuccessCallback(sceneAssetName, userData);
            }
        }

        /// <summary>
        /// 释放资源。
        /// </summary>
        /// <param name="objectToRelease">要释放的资源。</param>
        public void Release(object objectToRelease)
        {
            if (objectToRelease == null)
            {
                return;
            }

            // Godot 的 RefCounted 由引用计数管理，Node 由场景树管理；强行 Dispose 会破坏引擎的引用计数。
            // 本模块只把缓存里的强引用去掉（见 GodotResourceManager 的对象池），由 GC 完成回收。
            Log.Debug("释放资源 '{0}'（Godot 由引用计数回收，无需显式释放）。", objectToRelease.GetType().Name);
        }

        private static void DispatchFailure(string fileUri, string errorMessage, LoadBytesCallbacks loadBytesCallbacks, object userData)
        {
            MainThreadDispatcher.Enqueue(() =>
            {
                if (loadBytesCallbacks.LoadBytesFailureCallback != null)
                {
                    loadBytesCallbacks.LoadBytesFailureCallback(fileUri, errorMessage, userData);
                }
            });
        }

        private static double TimeSeconds()
        {
            return Time.GetTicksUsec() / 1000000.0;
        }
    }
}
