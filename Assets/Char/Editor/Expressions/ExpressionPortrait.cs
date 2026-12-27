using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Char.Rendering.Editor
{
    /// <summary>独立取景，只复制网格、材质和光照。不会实例化角色脚本或改动当前场景的相机、图层与灯光。</summary>
    internal sealed class ExpressionPortrait : IDisposable
    {
        sealed class Part
        {
            public Renderer source;
            public MeshRenderer view;
            public MeshFilter filter;
            public Mesh baked;
        }

        readonly List<Part> parts = new List<Part>();
        readonly List<Light> lamps = new List<Light>();
        readonly List<Light> originals = new List<Light>();
        readonly List<Material> materials = new List<Material>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly GUIContent hint = new GUIContent("", "左键旋转，右键平移，滚轮缩放，双击复位");
        static readonly int Eyes = Shader.PropertyToID("_EyesWS");
        static readonly int Forward = Shader.PropertyToID("_HeadForward");
        static readonly int Up = Shader.PropertyToID("_HeadUp");
        static readonly int Blush = Shader.PropertyToID("_ExpressionBlush");
        Scene stage;
        Camera camera;
        RenderTexture image;
        GameObject current;
        FieldCharacterRig rig, shadowRig;
        FieldHairShadow shadow, copy;
        Renderer[] targets;
        Transform head, leftEye, rightEye;
        bool mmd, dirty = true, drawing;
        int layer, sourceLayers;
        float yaw, pitch, zoom = 1;
        Vector2 pan;
        double next;

        internal void Invalidate() => dirty = true;

        internal void Draw(Rect rect, GameObject actor)
        {
            if (!actor || rect.width < 8 || rect.height < 8 || drawing) return;
            var e = Event.current;
            int id = GUIUtility.GetControlID("ExpressionPortrait".GetHashCode(), FocusType.Passive, rect);
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.Pan);
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition) && (e.button == 0 || e.button == 1))
            {
                GUIUtility.hotControl = id;
                if (e.clickCount >= 2) ResetView();
            }
            else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id)
            {
                if (e.button == 1 || e.shift)
                    pan += new Vector2(-e.delta.x, e.delta.y) * (zoom / rect.height);
                else
                {
                    yaw += e.delta.x * .55f;
                    pitch = Mathf.Clamp(pitch + e.delta.y * .4f, -75, 75);
                }
            }
            else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
            else if (e.type == EventType.ScrollWheel && rect.Contains(e.mousePosition))
                zoom = Mathf.Clamp(zoom * Mathf.Exp(e.delta.y * .047f), .45f, 3f);
            else
            {
                if (e.type != EventType.Repaint) return;
                float density = Mathf.Min(Mathf.Max(EditorGUIUtility.pixelsPerPoint, 1.5f), 960f / Mathf.Max(rect.width, rect.height));
                int w = Mathf.Max(16, Mathf.RoundToInt(rect.width * density));
                int h = Mathf.Max(16, Mathf.RoundToInt(rect.height * density));
                // 滑块和撤销立即刷新。其余重绘低频更新，兼顾运行中的动画与外部改灯。
                if (dirty || current != actor || !image || image.width != w || image.height != h ||
                    EditorApplication.timeSinceStartup >= next)
                    Render(actor, w, h);
                if (image) GUI.DrawTexture(rect, image, ScaleMode.StretchToFill, false);
                GUI.Label(rect, hint, GUIStyle.none);
                return;
            }
            dirty = true;
            e.Use();
            if (EditorWindow.mouseOverWindow) EditorWindow.mouseOverWindow.Repaint();
        }

        void ResetView() { yaw = pitch = 0; pan = Vector2.zero; zoom = 1; dirty = true; }

        GameObject NewObject(string name)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave);
            SceneManager.MoveGameObjectToScene(go, stage);
            go.layer = layer;
            return go;
        }

        // 只在切换对象时建立临时场景。不改源 Renderer 的 enabled、材质或 BlendShape。
        void Prepare(GameObject actor)
        {
            Dispose();
            ResetView();
            stage = EditorSceneManager.NewPreviewScene();
            current = actor;
            sourceLayers = 0;
            var renderers = actor.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers) sourceLayers |= 1 << r.gameObject.layer;
            for (layer = 30; layer > 8 && (sourceLayers & (1 << layer)) != 0; --layer) { }
            camera = NewObject("表情特写").AddComponent<Camera>();
            camera.enabled = false;
            camera.scene = stage;
            camera.cullingMask = 1 << layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.21f, .24f, .29f);
            camera.allowMSAA = true;
            camera.useOcclusionCulling = false;
            camera.GetUniversalAdditionalCameraData().renderShadows = true;

            rig = actor.GetComponentInChildren<FieldCharacterRig>(true);
            shadow = rig ? rig.GetComponent<FieldHairShadow>() : null;
            head = rig ? rig.head : null;
            mmd = false;
            if (!head)
            {
                var animator = actor.GetComponentInChildren<Animator>();
                if (animator && animator.avatar && animator.avatar.isValid && animator.isHuman)
                {
                    head = animator.GetBoneTransform(HumanBodyBones.Head);
                    leftEye = animator.GetBoneTransform(HumanBodyBones.LeftEye);
                    rightEye = animator.GetBoneTransform(HumanBodyBones.RightEye);
                }
                if (!head)
                    foreach (var bone in actor.GetComponentsInChildren<Transform>(true))
                    {
                        string n = bone.name;
                        if (n == "頭" || n == "头") { head = bone; mmd = true; break; }
                        if (string.Equals(n, "head", StringComparison.OrdinalIgnoreCase) ||
                            n.EndsWith(":Head") || n.EndsWith("_Head")) head = bone;
                    }
            }
            foreach (var r in renderers)
            {
                if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer && r.GetComponent<MeshFilter>())) continue;
                var go = NewObject("表情网格");
                var part = new Part { source = r, filter = go.AddComponent<MeshFilter>(), view = go.AddComponent<MeshRenderer>() };
                parts.Add(part);
                if (r is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    part.baked = new Mesh { name = "表情临时网格", hideFlags = HideFlags.HideAndDontSave, indexFormat = skin.sharedMesh.indexFormat };
                    part.baked.MarkDynamic();
                }
                if (!shadow || shadow.source != r || !head) continue;
                var origin = NewObject("表情局部发影");
                shadowRig = origin.AddComponent<FieldCharacterRig>();
                shadowRig.enabled = false;
                shadowRig.head = NewObject("表情头部定位").transform;
                copy = origin.AddComponent<FieldHairShadow>();
                copy.source = part.view;
            }
            targets = parts.ConvertAll<Renderer>(p => p.view).ToArray();
            // 只取所选角色所在场景的直射光。临时灯仅在本次相机渲染期间启用。
            if (actor.scene.IsValid() && actor.scene.isLoaded)
                foreach (var go in actor.scene.GetRootGameObjects())
                    originals.AddRange(go.GetComponentsInChildren<Light>(true));
            for (int i = 0; i <= originals.Count; ++i)
            {
                var light = NewObject("表情预览灯").AddComponent<Light>();
                light.enabled = false;
                light.cullingMask = 1 << layer;
                lamps.Add(light);
            }
        }

        void Lighting(Vector3 front, Vector3 up)
        {
            Light key = null;
            var sun = shadow && shadow.key ? shadow.key : RenderSettings.sun;
            bool hasSun = false;
            for (int i = 0; i < originals.Count; ++i)
            {
                var src = originals[i];
                if (!src || !src.isActiveAndEnabled || (src.cullingMask & sourceLayers) == 0 ||
                    (src.type != LightType.Directional && src.type != LightType.Point && src.type != LightType.Spot)) continue;
                var dst = lamps[i];
                dst.type = src.type;
                dst.color = src.color;
                dst.intensity = src.intensity;
                dst.useColorTemperature = src.useColorTemperature;
                dst.colorTemperature = src.colorTemperature;
                dst.range = src.range;
                if (src.type == LightType.Spot) { dst.spotAngle = src.spotAngle; dst.innerSpotAngle = src.innerSpotAngle; }
                dst.shadows = src.shadows;
                dst.shadowBias = src.shadowBias;
                dst.shadowNormalBias = src.shadowNormalBias;
                dst.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
                dst.enabled = true;
                if (src.type != LightType.Directional) continue;
                if (src == sun) { key = dst; hasSun = true; }
                else if (!hasSun && (!key || key.intensity < dst.intensity)) key = dst;
            }
            if (!key)
            {
                key = lamps[originals.Count];
                key.type = LightType.Directional;
                key.transform.rotation = Quaternion.LookRotation(-front - .45f * up, up);
                key.intensity = 1.1f;
                key.enabled = true;
            }
            if (copy) copy.key = key;
        }

        static void Follow(Transform destination, Transform source)
        {
            destination.SetPositionAndRotation(source.position, source.rotation);
            destination.localScale = source.lossyScale;
        }

        void Pose()
        {
            var root = current.transform;
            Vector3 center = root.position, front = root.forward * (mmd ? -1 : 1), up = root.up;
            float size = 0;
            var bounds = new Bounds();
            bool valid = false;
            foreach (var p in parts)
            {
                var src = p.source;
                var dst = p.view;
                dst.enabled = src && src.enabled && src.gameObject.activeInHierarchy && !src.forceRenderingOff;
                if (!dst.enabled) continue;
                Follow(dst.transform, src.transform);
                if (src is SkinnedMeshRenderer skin)
                {
                    if (!skin.sharedMesh || !p.baked) { dst.enabled = false; continue; }
                    // 保留烘焙网格的局部单位。下游 MeshRenderer 已跟随源变换，
                    // 对带 100 倍 FBX 缩放的模型不能再次把缩放烘进顶点。
                    skin.BakeMesh(p.baked, true);
                    p.filter.sharedMesh = p.baked;
                    dst.localBounds = p.baked.bounds;
                }
                else
                {
                    var filter = src.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh) { dst.enabled = false; continue; }
                    p.filter.sharedMesh = filter.sharedMesh;
                }
                if (!valid) bounds = dst.bounds; else bounds.Encapsulate(dst.bounds);
                valid = true;
                src.GetSharedMaterials(materials);
                dst.SetSharedMaterials(materials);
                dst.receiveShadows = src.receiveShadows;
                dst.shadowCastingMode = src.shadowCastingMode;
                dst.renderingLayerMask = src.renderingLayerMask;
                src.GetPropertyBlock(block);
                if (rig)
                {
                    block.SetFloat(Blush, rig.blush);
                    if (block.GetVector(Forward).sqrMagnitude > .5f)
                    {
                        center = block.GetVector(Eyes);
                        front = block.GetVector(Forward);
                        up = block.GetVector(Up);
                        size = rig.eyeSeparation * Mathf.Abs(rig.transform.lossyScale.y) * 3.95f;
                    }
                }
                dst.SetPropertyBlock(block);
            }
            if (rig && size <= 0)
            {
                center = rig.transform.TransformPoint(rig.eyeCenter);
                front = rig.transform.TransformDirection(rig.modelForward);
                up = rig.transform.up;
                size = rig.eyeSeparation * Mathf.Abs(rig.transform.lossyScale.y) * 3.95f;
            }
            if (size <= 0)
            {
                float height = Mathf.Max(bounds.size.y, .01f);
                bool close = !head && bounds.size.y < bounds.size.x * .9f;
                size = close ? height * 1.12f : height * .19f;
                center = head ? head.position + up * (size * .13f) : bounds.center + up * (close ? 0 : height * .405f);
                if (leftEye && rightEye)
                {
                    center = (leftEye.position + rightEye.position) * .5f;
                    size = Mathf.Max(Vector3.Distance(leftEye.position, rightEye.position) * 4.2f, size * .55f);
                }
            }
            if (copy && shadow && shadowRig && head)
            {
                Follow(shadowRig.transform, shadow.transform);
                Follow(shadowRig.head, head);
                copy.slots = shadow.slots;
                copy.span = shadow.span;
                copy.centerOffset = shadow.centerOffset;
                copy.resolution = shadow.resolution;
                shadowRig.targets = shadow.isActiveAndEnabled ? targets : null;
            }
            Lighting(front, up);
            float span = Mathf.Max(size, .001f);
            float distance = span * 5.3f;
            Quaternion rotation = Quaternion.LookRotation(-front, up) * Quaternion.Euler(pitch, -yaw, 0);
            center += rotation * new Vector3(pan.x,pan.y,0) * span;
            camera.transform.SetPositionAndRotation(center - up * (span * .046f) - rotation * Vector3.forward * distance, rotation);
            camera.nearClipPlane = span * .07f;
            camera.farClipPlane = distance + span * 4;
            camera.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(.5f * zoom * Mathf.Max(1, 1.04f / camera.aspect) * span / distance);
        }

        // 返回值随窗口复用，调用方不释放纹理。
        internal RenderTexture Render(GameObject actor, int w, int h)
        {
            if (drawing || !actor || w <= 0 || h <= 0) return image;
            drawing = true;
            var previous = RenderTexture.active;
            try
            {
                if (current != actor || !camera || !stage.IsValid()) Prepare(actor);
                if (!image || image.width != w || image.height != h)
                {
                    FreeImage();
                    image = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                    { name = "表情实时预览", hideFlags = HideFlags.HideAndDontSave, antiAliasing = 2 };
                }
                camera.targetTexture = image;
                camera.aspect = (float)w / h;
                Pose();
                camera.Render();
                dirty = false;
                next = EditorApplication.timeSinceStartup + (EditorApplication.isPlaying || AnimationMode.InAnimationMode() ? 1d / 30 : .25d);
                return image;
            }
            finally
            {
                // 对其他场景的相机停用本预览的全局发影回调。
                if (shadowRig) shadowRig.targets = null;
                foreach (var light in lamps) if (light) light.enabled = false;
                if (camera) camera.targetTexture = null;
                RenderTexture.active = previous;
                drawing = false;
            }
        }

        void FreeImage()
        {
            if (!image) return;
            image.Release();
            Object.DestroyImmediate(image);
            image = null;
        }

        public void Dispose()
        {
            FreeImage();
            if (stage.IsValid()) EditorSceneManager.ClosePreviewScene(stage);
            stage = default;
            foreach (var p in parts) if (p.baked) Object.DestroyImmediate(p.baked);
            parts.Clear();
            originals.Clear();
            lamps.Clear();
            materials.Clear();
            head = leftEye = rightEye = null;
            shadow = copy = null;
            rig = shadowRig = null;
            current = null;
            camera = null;
            targets = null;
            dirty = true;
        }
    }
}
