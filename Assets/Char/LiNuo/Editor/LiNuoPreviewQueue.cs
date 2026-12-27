using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Char.Rendering.Editor
{
    /// <summary>
    /// 接收 Tools/LiNuo/RequestPreview.ps1 发来的本地复拍请求。
    /// 只接受随机编号，不接受代码、路径或方法名。没有请求时不刷新、不抓图。
    /// </summary>
    [InitializeOnLoad]
    static class LiNuoPreviewQueue
    {
        const string Folder = "Library/LiNuoPreview/";
        const string Request = Folder + "request";
        const string State = Folder + "status";
        const string Refreshed = "Char.LiNuoPreview.Refreshed";
        static double next;
        static bool running;

        static LiNuoPreviewQueue()
        {
            if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            next = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (running || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1;
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;

            running = true;
            string id = "";
            try
            {
                id = File.ReadAllText(Request).Trim();
                if (!Guid.TryParseExact(id, "N", out _)) { Finish("invalid", "ERROR Invalid request"); return; }
                if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(Request)).TotalMinutes > 10)
                {
                    Finish(id, "ERROR Request expired");
                    return;
                }

                // 先记录编号。脚本编译导致域重载后，会在同一编辑器会话继续等待导入完成。
                if (SessionState.GetString(Refreshed, "") != id)
                {
                    File.WriteAllText(State, id+" REFRESH");
                    SessionState.SetString(Refreshed, id);
                    next = EditorApplication.timeSinceStartup + 2;
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    next = EditorApplication.timeSinceStartup + 2;
                    return;
                }
                if (EditorUtility.scriptCompilationFailed)
                {
                    Finish(id, "ERROR Fix script compilation errors before capturing");
                    return;
                }
                File.WriteAllText(State, id+" RENDER");
                // 只允许白名单内的录制和检查，额外标记必须对应当前请求。
                string motion=File.Exists(Folder+"motion") ? File.ReadAllText(Folder+"motion").Trim() : "";
                if (motion==id+" Eyes") LiNuoBuilder.RecordEyes();
                else if (motion==id+" Studio") LiNuoBuilder.RecordStudio();
                else if (motion==id+" ExpressionDraft") LiNuoBuilder.ExpressionDraft();
                else if (motion==id+" Expressions") LiNuoBuilder.RecordExpressions();
                else if (motion==id+" SideLights") LiNuoBuilder.RecordSideLights();
                else if (motion==id+" Ada") AdaBuilder.Preview();
                else if (motion==id+" AdaChecks") AdaBuilder.Checks();
                else if (motion==id+" AdaFilm") AdaBuilder.Film();
                else if (motion==id+" HairChecks") LiNuoBuilder.HairChecks();
                else if (motion==id+" HairFilm") LiNuoBuilder.HairFilm();
                else if (motion==id+" AdaExpressionChecks") AdaBuilder.ExpressionChecks();
                else if (motion==id+" AdaExpressions") AdaBuilder.Expressions();
                else if (motion==id+" AdaBlueRed") AdaBuilder.BlueRed();
                else if (motion==id+" FaceShadows") { LiNuoBuilder.FaceChecks(); AdaBuilder.FaceChecks(); }
                else if (motion==id+" ExpressionPanel") ExpressionWindow.Open();
                else LiNuoBuilder.RenderPreviews();
                Finish(id, "DONE");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                try { Finish(id, "ERROR "+ex.Message); }
                catch (IOException) { next = EditorApplication.timeSinceStartup + 30; }
                catch (UnauthorizedAccessException) { next = EditorApplication.timeSinceStartup + 30; }
            }
            finally { running = false; }
        }

        static void Finish(string id, string result)
        {
            SessionState.EraseString(Refreshed);
            File.WriteAllText(State, id+" "+result);
            File.Delete(Request);
            if (File.Exists(Folder+"motion") && File.ReadAllText(Folder+"motion").StartsWith(id+" "))
                File.Delete(Folder+"motion");
        }
    }
}