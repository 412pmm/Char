using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Char.Rendering.Editor
{
    internal sealed class ExpressionWindow : EditorWindow
    {
        const string Title = "表情控制";
        const string LiNuo = "Assets/Char/LiNuo/LiNuoStudio.unity";
        const string Ada = "Assets/Char/Ada/AdaStudio.unity";
        static readonly string[] Filters = {"全部","眼睛","眉毛","嘴部","其他","已调"};
        [SerializeField] GameObject actor;
        [SerializeField] bool follow = true, showFace = true, originals;
        [SerializeField] string search = "", poseName = "";
        [SerializeField] int tab;
        [SerializeField] Vector2 scroll, leftScroll;
        ExpressionTarget target;
        ExpressionLibrary library;
        ExpressionPortrait portrait;
        readonly Dictionary<Animator,bool> paused = new Dictionary<Animator,bool>();
        readonly List<ExpressionTarget.Channel> visible = new List<ExpressionTarget.Channel>();
        readonly HashSet<string> supported = new HashSet<string>();
        bool reload;
        GUIStyle heading, label, sub;
        double next;
        float lastWidth;
        bool dark;

        [MenuItem("Tools/角色表情控制面板",false,101)]
        [MenuItem("Window/Animation/角色表情控制面板",false,200)]
        internal static void Open()
        {
            var windows = Resources.FindObjectsOfTypeAll<ExpressionWindow>();
            var w = GetWindow<ExpressionWindow>(false,Title,true);
            if (windows.Length == 0 && !w.docked)
            {
                var r = w.position;
                r.size = new Vector2(505,Mathf.Clamp(Screen.currentResolution.height*.71f,570,810));
                w.position = r;
                w.CenterOnMainWin();
            }
            w.OnSelectionChange();
            w.Show();
            w.Focus();
        }

        void CenterOnMainWin()
        {
            Rect host = EditorGUIUtility.GetMainWindowPosition(), r=position;
            r.center = host.center;
            position = r;
        }

        [MenuItem("CONTEXT/SkinnedMeshRenderer/打开表情控制面板")]
        static void Context(MenuCommand command)
        {
            Open();
            var go = ExpressionTarget.Resolve(((SkinnedMeshRenderer)command.context).gameObject);
            if (go) GetWindow<ExpressionWindow>().SelectActor(go);
        }

        void OnEnable()
        {
            titleContent = new GUIContent(Title);
            minSize = new Vector2(372,435);
            Undo.undoRedoPerformed += UndoRedo;
            EditorApplication.playModeStateChanged += ModeChange;
            reload = true;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= UndoRedo;
            EditorApplication.playModeStateChanged -= ModeChange;
            Resume();
            ReleasePortrait();
        }

        void ModeChange(PlayModeStateChange state)
        {
            Resume();
            ReleasePortrait();
            reload = true;
        }

        void ReleasePortrait()
        {
            portrait?.Dispose();
            portrait = null;
        }

        void UndoRedo()
        {
            if (library) AssetDatabase.SaveAssetIfDirty(library);
            if (target != null && target.blushRig) target.blushRig.Apply();
            reload = true;
            Changed();
        }

        void OnProjectChange() { reload = true; Repaint(); }
        void OnSelectionChange()
        {
            if (!follow) return;
            var go = ExpressionTarget.Resolve(Selection.activeGameObject);
            if (go && go != actor) SelectActor(go);
        }

        void OnInspectorUpdate()
        {
            if (actor && (target == null || !target.Valid)) reload = true;
            if (!actor && target != null) SelectActor(null);
            if (reload || actor) Repaint();
        }

        // 仅播放期间显式接管动画。换人、关闭面板和脚本重载时恢复原先启用的 Animator。
        void Resume()
        {
            foreach (var item in paused)
            {
                var anim=item.Key;
                if (!anim) continue;
                anim.enabled = true;
                anim.keepAnimatorStateOnDisable = item.Value;
            }
            paused.Clear();
        }

        void Pause()
        {
            var pose = target.Capture("预览");
            foreach (var a in target.animators)
            {
                if (!a || !a.isActiveAndEnabled || !a.runtimeAnimatorController) continue;
                paused[a] = a.keepAnimatorStateOnDisable;
                a.keepAnimatorStateOnDisable = true;
                a.enabled = false;
            }
            target.Restore(pose);
            Changed();
        }

        internal void SelectActor(GameObject go)
        {
            Resume();
            ReleasePortrait();
            actor = go;
            target = null;
            visible.Clear();
            search = poseName = "";
            tab = 0;
            scroll = leftScroll = Vector2.zero;
            reload = true;
            Repaint();
        }

        static IEnumerable<GameObject> SceneActors()
        {
            var stage = StageUtility.GetCurrentStageHandle();
            return Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>()
                .Where(s => ExpressionTarget.HasShapes(s) && !EditorUtility.IsPersistent(s) &&
                    s.gameObject.scene.isLoaded && stage.Contains(s.gameObject) &&
                    (s.gameObject.hideFlags & HideFlags.HideInHierarchy) == 0)
                .Select(s => ExpressionTarget.Resolve(s.gameObject)).Where(g => g)
                .Distinct().OrderBy(g => g.name).ToArray();
        }

        void Refresh()
        {
            reload = false;
            library = ExpressionLibrary.Load();
            if (!actor && follow)
            {
                actor = ExpressionTarget.Resolve(Selection.activeGameObject);
                if (!actor)
                {
                    var list = SceneActors().Take(2).ToArray();
                    if (list.Length==1) actor = list[0];
                }
            }
            target = actor ? new ExpressionTarget(actor,library) : null;
            visible.Clear();
            supported.Clear();
            if (target != null)
                foreach (string name in ExpressionVocabulary.Presets)
                    if (target.Supports(name)) supported.Add(name);
            portrait?.Invalidate();
        }

        void Changed()
        {
            portrait?.Invalidate();
            Repaint();
        }

        void Commit(Action edit)
        {
            try { edit(); Changed(); }
            catch (Exception ex)
            {
                ShowNotification(new GUIContent(ex.Message));
                Debug.LogException(ex);
            }
        }

        // 明确点击后才切场景。通用表情逻辑从不依赖这些演示路径。
        void OpenScene(string path)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ReleasePortrait();
            var scene = EditorSceneManager.OpenScene(path);
            var go = scene.GetRootGameObjects().FirstOrDefault(g=>g.GetComponent<FieldCharacterRig>()) ??
                     scene.GetRootGameObjects().FirstOrDefault(g=>ExpressionTarget.Resolve(g));
            SelectActor(go);
            Selection.activeGameObject = go;
        }

        void Pick()
        {
            var menu = new GenericMenu { allowDuplicateNames=true };
            int count=0;
            foreach (var g in SceneActors())
            {
                var go = g;
                string name = go.name.Replace('/','／');
                menu.AddItem(new GUIContent($"{++count}    {name}    ·    {go.scene.name}"),go == actor,()=>SelectActor(go));
            }
            if (count==0) menu.AddDisabledItem(new GUIContent("场景中没有可调角色"));
            if (!Application.isPlaying)
            {
                menu.AddSeparator("");
                if (File.Exists(LiNuo)) menu.AddItem(new GUIContent("打开梨诺棚拍场景"),false,()=>OpenScene(LiNuo));
                if (File.Exists(Ada)) menu.AddItem(new GUIContent("打开阿达希尔棚拍场景"),false,()=>OpenScene(Ada));
            }
            menu.ShowAsContext();
        }

        void Styles()
        {
            if (heading != null && dark == EditorGUIUtility.isProSkin) return;
            dark = EditorGUIUtility.isProSkin;
            heading = new GUIStyle(EditorStyles.boldLabel) {fontSize=13,alignment=TextAnchor.MiddleLeft};
            label = new GUIStyle(EditorStyles.label) {alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
            sub = new GUIStyle(EditorStyles.miniLabel) {alignment=TextAnchor.MiddleLeft,fontSize=11};
            sub.normal.textColor = dark ? new Color(.74f,.78f,.81f) : new Color(.29f,.32f,.35f);
        }

        void Toolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("选择角色 ▾",EditorStyles.toolbarDropDown,GUILayout.Width(88))) Pick();
                EditorGUI.BeginChangeCheck();
                var g = (GameObject)EditorGUILayout.ObjectField(actor,typeof(GameObject),true,GUILayout.MinWidth(60));
                if (EditorGUI.EndChangeCheck())
                {
                    var picked = ExpressionTarget.Resolve(g);
                    if (!g || picked) { follow=false; SelectActor(picked); }
                    else ShowNotification(new GUIContent("请拖入层级中的角色或面部网格"));
                }
                bool f = GUILayout.Toggle(follow,new GUIContent("跟随","自动切换到层级面板选中的角色"),EditorStyles.toolbarButton,GUILayout.Width(45));
                if (f != follow) { follow=f; OnSelectionChange(); }
                bool face=GUILayout.Toggle(showFace,"特写",EditorStyles.toolbarButton,GUILayout.Width(45));
                if (face!=showFace) { showFace=face; if (!face) ReleasePortrait(); }
                if (GUILayout.Button(new GUIContent("刷新","重新查找网格、材质和形态键"),EditorStyles.toolbarButton,GUILayout.Width(46)))
                { ReleasePortrait(); reload=true; }
            }
        }

        void Empty()
        {
            GUILayout.Space(18);
            GUILayout.Label("选择要调整表情的角色",heading);
            EditorGUILayout.HelpBox("选中层级中的角色，或将它拖到顶部对象框。模型需要带有形态键的蒙皮网格。",MessageType.None);
            foreach(var go in SceneActors())
                if(GUILayout.Button("使用   " + go.name,GUILayout.Height(28))) SelectActor(go);
            if (!Application.isPlaying)
            {
                GUILayout.Space(12);
                GUILayout.Label("也可以打开棚拍场景",sub);
                using(new EditorGUILayout.HorizontalScope())
                {
                    if (File.Exists(LiNuo) && GUILayout.Button("梨诺",GUILayout.Height(30))) { OpenScene(LiNuo); GUIUtility.ExitGUI(); }
                    if (File.Exists(Ada) && GUILayout.Button("阿达希尔",GUILayout.Height(30))) { OpenScene(Ada); GUIUtility.ExitGUI(); }
                }
            }
        }

        void OnGUI()
        {
            Styles();
            if (Event.current.type==EventType.Layout)
            {
                lastWidth=position.width;
                if (reload) Refresh();
                if (target != null && target.Valid) Filter();
            }
            Toolbar();
            if (target == null || !target.Valid)
            {
                using (var s = new EditorGUILayout.ScrollViewScope(scroll))
                {
                    scroll = s.scrollPosition;
                    using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true))) Empty();
                }
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(7);
                GUILayout.Label($"{target.channels.Count} 个形态键  ·  {target.skins.Length} 个网格",sub,GUILayout.Height(28));
                GUILayout.FlexibleSpace();
                if (Application.isPlaying) GUILayout.Label("运行中",sub,GUILayout.Width(46));
                using(new EditorGUI.DisabledScope(Locked))
                if (GUILayout.Button(new GUIContent("一键重置","全部形态键和可用的脸红归零，编辑模式可用 Ctrl+Z 撤销"),GUILayout.Width(87),GUILayout.Height(24)))
                    Commit(target.Reset);
                GUILayout.Space(7);
            }

            if (AnimationMode.InAnimationMode())
                EditorGUILayout.HelpBox("Animation 正在预览。先关闭它的 Preview 或录制，再手动调整。",MessageType.Info);
            if (Application.isPlaying && (HasAnimation || paused.Count > 0))
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label(paused.Count>0 ? "已暂停角色动画，切换角色后恢复" : "动画正在驱动角色",sub);
                    if (GUILayout.Button(paused.Count>0 ? "恢复动画" : "暂停角色动画",GUILayout.Width(105)))
                    {
                        if (paused.Count>0) Resume(); else Pause();
                    }
                }
            }
            bool wide = lastWidth>=815;
            if (!wide && showFace) Portrait(lastWidth-8);
            if (wide)
            {
                float side = Mathf.Clamp(lastWidth*.44f,352,540);
                using(new EditorGUILayout.HorizontalScope())
                {
                    using(var s = new EditorGUILayout.ScrollViewScope(leftScroll,GUILayout.Width(side)))
                    {
                        leftScroll = s.scrollPosition;
                        if (showFace) Portrait(side-28);
                        Overview();
                    }
                    using(new EditorGUILayout.VerticalScope())
                    {
                        Search();
                        using (var s = new EditorGUILayout.ScrollViewScope(scroll))
                        {
                            scroll=s.scrollPosition; Sliders(lastWidth-side-24);
                        }
                    }
                }
            }
            else
            {
                using (var s = new EditorGUILayout.ScrollViewScope(scroll))
                {
                    scroll = s.scrollPosition;
                    Overview();
                    Search();
                    Sliders(lastWidth-28);
                }
            }
        }

        bool HasAnimation => target.animators.Any(a=>a && a.isActiveAndEnabled && a.runtimeAnimatorController);
        bool Locked => AnimationMode.InAnimationMode() || (Application.isPlaying && HasAnimation);

        void Portrait(float width)
        {
            if (showFace)
            {
                if (portrait==null) portrait = new ExpressionPortrait();
                float h = Mathf.Clamp(Mathf.Min(position.height*.32f,width*.56f),135,270);
                var rect = GUILayoutUtility.GetRect(1,h,GUILayout.ExpandWidth(true));
                if (Application.isPlaying && EditorApplication.timeSinceStartup>=next)
                {
                    next=EditorApplication.timeSinceStartup+.067;
                    portrait.Invalidate();
                }
                portrait.Draw(rect,actor);
            }
        }

        void Overview()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("预设表情",heading,GUILayout.Height(22));
                    GUILayout.FlexibleSpace();
                    GUILayout.Label("点击应用，再用滑块微调",sub);
                }
                using(new EditorGUI.DisabledScope(Locked))
                {
                    var presets = ExpressionVocabulary.Presets;
                    for(int i=0;i<presets.Length;i+=3)
                        using(new EditorGUILayout.HorizontalScope())
                        for(int j=i;j<Math.Min(i+3,presets.Length);++j)
                        {
                            string p=presets[j];
                            bool ok=supported.Contains(p);
                            using(new EditorGUI.DisabledScope(!ok))
                            if (GUILayout.Button(new GUIContent(p,ok ? "应用"+p : "未识别对应动作，可在滑块旁指定用途"),
                                    GUILayout.MinWidth(60),GUILayout.ExpandWidth(true),GUILayout.Height(25))) Commit(()=>target.Preset(p));
                        }
                    if (target.blushRig)
                    {
                        GUILayout.Space(3);
                        var r=EditorGUILayout.GetControlRect(false,22);
                        GUI.Label(new Rect(r.x,r.y,94,r.height),new GUIContent("脸红强度","按实例传给面部着色器"),label);
                        EditorGUI.BeginChangeCheck();
                        var v=EditorGUI.Slider(new Rect(r.x+94,r.y,r.width-94,r.height),target.blushRig.blush,0,1);
                        if(EditorGUI.EndChangeCheck()) Commit(()=>target.Blush(v));
                    }
                }
            }
            UserPoses();
        }

        void UserPoses()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("我的表情",heading,GUILayout.Width(74),GUILayout.Height(22));
                    poseName = EditorGUILayout.TextField(poseName,GUILayout.MinWidth(65));
                    using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(poseName)))
                    if (GUILayout.Button(new GUIContent("保存当前","输入名称，保存这个模型的全部权重和脸红"),GUILayout.Width(80)))
                    {
                        var pose = target.Capture(poseName.Trim());
                        if (!library || library.Find(pose.model,pose.title)==null ||
                            EditorUtility.DisplayDialog("覆盖已有表情？","将更新「"+pose.title+"」的全部形态键权重。","覆盖","取消"))
                            Commit(()=>
                            {
                                library=ExpressionLibrary.Load(true);
                                library.Store(pose);
                                poseName="";
                                GUI.FocusControl(null);
                                ShowNotification(new GUIContent("已保存 · "+pose.title),1);
                            });
                    }
                }
                bool any=false;
                if (library)
                foreach(var entry in library.ListFor(target.model))
                {
                    any=true;
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        using(new EditorGUI.DisabledScope(Locked))
                        if(GUILayout.Button(new GUIContent(entry.title,"应用此表情"),GUILayout.Height(23)))
                            Commit(()=>target.Restore(entry));
                        if(GUILayout.Button("管理 ▾",GUILayout.Width(64),GUILayout.Height(23))) Manage(entry);
                    }
                }
                if(!any) GUILayout.Label("输入名称保存。相同模型的其他实例也能使用。",sub);
            }
        }

        void Manage(ExpressionLibrary.Pose pose)
        {
            var menu=new GenericMenu();
            var selected=actor;
            menu.AddItem(new GUIContent("用当前表情覆盖"),false,()=>
            {
                if (actor!=selected || target==null || !target.Valid || target.model!=pose.model) return;
                if (EditorUtility.DisplayDialog("覆盖表情？","用当前权重覆盖「"+pose.title+"」。","覆盖","取消"))
                    Commit(()=>library.Store(target.Capture(pose.title)));
            });
            menu.AddItem(new GUIContent("在项目中定位表情库"),false,()=>EditorGUIUtility.PingObject(library));
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("删除"),false,()=>
            {
                if (EditorUtility.DisplayDialog("删除表情？","从这个模型的表情库中删除「"+pose.title+"」。","删除","取消"))
                    Commit(()=>library.Remove(pose));
            });
            menu.ShowAsContext();
        }

        void Search()
        {
            GUILayout.Space(3);
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("形态键",heading,GUILayout.Width(59));
                search = EditorGUILayout.TextField(search,EditorStyles.toolbarSearchField,GUILayout.MinWidth(60));
                if (GUILayout.Button("清空",EditorStyles.miniButton,GUILayout.Width(43))) {search=""; GUI.FocusControl(null);}
                originals = GUILayout.Toggle(originals,new GUIContent("原名","在中文名下显示模型原始名称"),GUILayout.Width(55));
            }
            int selected = GUILayout.Toolbar(tab,Filters,GUILayout.Height(22));
            if (selected!=tab)
            {
                tab=selected;
                if (lastWidth>=815) scroll=Vector2.zero;
            }
            GUILayout.Space(3);
        }

        // 只在 Layout 重新筛选，防止拖动已调行至 0 时打断当前滑块的控制 ID。
        void Filter()
        {
            if (GUIUtility.hotControl!=0 && visible.Count>0 && target.channels.Contains(visible[0])) return;
            visible.Clear();
            string q = search.Trim();
            foreach (var c in target.channels)
            {
                if (tab>0 && tab<5 && c.group!=Filters[tab]) continue;
                if (tab==5 && !c.Active) continue;
                if (q.Length>0 && c.label.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0 &&
                    c.raw.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0 &&
                    c.key.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0) continue;
                visible.Add(c);
            }
        }

        void Sliders(float width)
        {
            if(visible.Count==0) GUILayout.Label(tab==5 ? "当前没有符合条件的非零形态键。" : "没有匹配的形态键。",sub);
            int index=0;
            bool locked=Locked;
            foreach (var row in visible)
            {
                float h = originals ? 39 : 27;
                var rect = EditorGUILayout.GetControlRect(false,h);
                if ((index++&1)==0)
                    EditorGUI.DrawRect(rect,dark ? new Color(1,1,1,.035f) : new Color(0,0,0,.037f));
                if (row.Active) EditorGUI.DrawRect(new Rect(rect.x,rect.y+4,3,rect.height-8),new Color(.22f,.69f,.79f));
                float lw=Mathf.Clamp(width*.31f,109,169);
                var textRect=new Rect(rect.x+7,rect.y+(originals ? 0 : 3),lw-6,21);
                var caption=row.label + (row.slots.Count>1 ? " ×"+row.slots.Count : "");
                GUI.Label(textRect,new GUIContent(caption,row.tooltip),label);
                if(originals) GUI.Label(new Rect(textRect.x,rect.y+19,lw-4,18),new GUIContent(row.raw,row.tooltip),sub);
                float y=rect.center.y-10;
                using(new EditorGUI.DisabledScope(locked))
                {
                    var slider=new Rect(rect.x+lw+5,y,rect.width-lw-64,20);
                    EditorGUI.showMixedValue=row.Mixed;
                    EditorGUI.BeginChangeCheck();
                    var v=EditorGUI.Slider(slider,row.Percent,row.min,100f);
                    if(EditorGUI.EndChangeCheck()) Commit(()=>target.Set(row,v));
                    EditorGUI.showMixedValue=false;
                    if(GUI.Button(new Rect(rect.xMax-54,y,25,20),new GUIContent("0","本项归零"),EditorStyles.miniButton))
                        Commit(()=>target.Set(row,0));
                }
                var more=new Rect(rect.xMax-27,y,25,20);
                if(GUI.Button(more,new GUIContent("…","设置中文名称与预设用途"),EditorStyles.miniButton))
                    PopupWindow.Show(more,new BindingPopup(this,target.model,row));
            }
            GUILayout.Space(3);
            GUILayout.Label("点击 … 设置中文名称和预设用途。数字表示权重百分比。",sub);
            GUILayout.Space(7);
        }

        sealed class BindingPopup : PopupWindowContent
        {
            readonly ExpressionWindow window;
            readonly string model,raw;
            readonly string[] names;
            int choice;
            string alias;

            internal BindingPopup(ExpressionWindow owner, string model,ExpressionTarget.Channel row)
            {
                window=owner;
                this.model=model;
                raw=row.raw;
                var binding=owner.library ? owner.library.FindBinding(model,raw) : null;
                alias=binding?.alias ?? "";
                var list=new List<string>{"自动识别","仅手动调节"};
                foreach(var example in ExpressionVocabulary.BindingExamples)
                {
                    var info=ExpressionVocabulary.Describe(example);
                    list.Add(info.group+"/"+info.label);
                }
                names=list.ToArray();
                int i=Array.IndexOf(ExpressionVocabulary.BindingExamples,binding?.example);
                choice=binding?.example=="~manual" ? 1 : i<0 ? 0 : i+2;
            }

            public override Vector2 GetWindowSize()=>new Vector2(315,179);

            public override void OnGUI(Rect rect)
            {
                GUILayout.Label("名称与预设用途",EditorStyles.boldLabel);
                EditorGUILayout.SelectableLabel(raw,EditorStyles.textField,GUILayout.Height(21));
                GUILayout.Label("中文名称（留空使用默认名称）",EditorStyles.miniLabel);
                alias=EditorGUILayout.TextField(alias);
                GUILayout.Label("选择这个形态键在预设中的动作",EditorStyles.miniLabel);
                choice=EditorGUILayout.Popup(choice,names);
                GUILayout.FlexibleSpace();
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("恢复默认")) Save("","");
                    if(GUILayout.Button("保存设置"))
                        Save(alias,choice==0 ? "" : choice==1 ? "~manual" : ExpressionVocabulary.BindingExamples[choice-2]);
                }
                GUILayout.Space(6);
            }

            void Save(string text,string example)
            {
                if(window) window.Commit(()=>
                {
                    window.library=ExpressionLibrary.Load(true);
                    window.library.Bind(model,raw,text,example);
                    window.reload=true;
                });
                editorWindow.Close();
                GUIUtility.ExitGUI();
            }
        }
    }
}
