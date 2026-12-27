using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Char.Rendering.Editor
{
    // 一个角色可有多个蒙皮网格。相同原名的滑块联动，存档仍逐网格记录实际权重。
    internal sealed class ExpressionTarget
    {
        internal sealed class Slot
        {
            internal SkinnedMeshRenderer skin;
            internal int index;
            internal string id;
            internal float full;
            internal float Raw => skin.GetBlendShapeWeight(index);
            internal float Percent => Raw * 100f / full;
        }

        internal sealed class Channel
        {
            internal readonly List<Slot> slots = new List<Slot>();
            internal string raw, label, group, key, tooltip;
            internal float min;
            internal float Percent => slots[0].Percent;
            internal bool Mixed
            {
                get
                {
                    float x = Percent;
                    for (int i = 1; i < slots.Count; ++i)
                        if (Math.Abs(slots[i].Percent - x) > .01f) return true;
                    return false;
                }
            }
            internal bool Active => Mathf.Abs(Percent) > .001f || Mixed;
        }

        internal readonly GameObject actor;
        internal readonly List<Channel> channels = new List<Channel>();
        internal readonly string model;
        internal readonly FieldCharacterRig blushRig;
        internal readonly Animator[] animators;
        internal readonly SkinnedMeshRenderer[] skins;
        readonly Mesh[] meshes;
        readonly int[] counts;
        readonly HashSet<string> available = new HashSet<string>();
        internal bool Valid
        {
            get
            {
                if (!actor || skins.Length == 0) return false;
                for (int i = 0; i < skins.Length; ++i)
                    if (!skins[i] || !meshes[i] || skins[i].sharedMesh != meshes[i] ||
                        meshes[i].blendShapeCount != counts[i]) return false;
                return true;
            }
        }

        internal static bool HasShapes(SkinnedMeshRenderer skin) =>
            skin && skin.sharedMesh && skin.sharedMesh.blendShapeCount > 0;

        internal static GameObject Resolve(GameObject picked)
        {
            if (!picked || EditorUtility.IsPersistent(picked) || !picked.scene.IsValid() ||
                !picked.scene.isLoaded) return null;
            var rig = picked.GetComponentInParent<FieldCharacterRig>(true);
            var animator = picked.GetComponentInParent<Animator>(true);
            var root = rig ? rig.gameObject : animator ? animator.gameObject :
                PrefabUtility.GetNearestPrefabInstanceRoot(picked);
            if (!root) root=picked;
            // 选到一组角色的共同父节点时不把几张脸合成一套控制器。
            GameObject owner=null;
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!HasShapes(skin)) continue;
                var r=skin.GetComponentInParent<FieldCharacterRig>(true);
                var a=skin.GetComponentInParent<Animator>(true);
                var candidate=r ? r.gameObject : a ? a.gameObject : PrefabUtility.GetNearestPrefabInstanceRoot(skin);
                if (!candidate) candidate=root;
                if (owner && candidate!=owner) return null;
                owner=candidate;
            }
            return owner;
        }

        static bool CanBlush(FieldCharacterRig rig)
        {
            if (!rig || !rig.enabled || rig.targets == null) return false;
            foreach (var r in rig.targets)
                if (r) foreach (var mat in r.sharedMaterials)
                    if (mat && mat.HasProperty("_Part") && Mathf.Approximately(mat.GetFloat("_Part"), 2) &&
                        mat.HasProperty("_BlushGain") && mat.GetFloat("_BlushGain") > 0 &&
                        mat.HasProperty("_BlushMap") && mat.GetTexture("_BlushMap")) return true;
            return false;
        }

        // 资产 GUID + 网格本地编号不依赖角色实例名，场景间可复用。临时网格回退到名称和键名。
        static string MeshId(Mesh mesh)
        {
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long id)
                && !string.IsNullOrEmpty(guid)) return guid + "/" + id;
            var names = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).OrderBy(n=>n,StringComparer.Ordinal);
            return mesh.name + "/" + Hash128.Compute(string.Join("\n",names));
        }

        internal ExpressionTarget(GameObject root, ExpressionLibrary library)
        {
            actor = root;
            var rig = actor.GetComponent<FieldCharacterRig>();
            if (CanBlush(rig)) blushRig = rig;
            animators = root.GetComponentsInChildren<Animator>(true);
            skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(HasShapes).ToArray();
            meshes = skins.Select(s => s.sharedMesh).ToArray();
            counts = meshes.Select(m => m.blendShapeCount).ToArray();
            var ids = meshes.Select(MeshId).ToArray();
            model = Hash128.Compute(string.Join("\n",ids.OrderBy(s=>s,StringComparer.Ordinal))).ToString();
            var rows = new Dictionary<string,Channel>(StringComparer.Ordinal);
            var duplicateIds = new Dictionary<string,int>();
            for (int i = 0; i < skins.Length; ++i)
            {
                var mesh = meshes[i];
                string prefix = ids[i];
                if (Array.IndexOf(ids,prefix) != Array.LastIndexOf(ids,prefix))
                    prefix += "/" + AnimationUtility.CalculateTransformPath(skins[i].transform,root.transform);
                duplicateIds.TryGetValue(prefix,out int occurrence);
                duplicateIds[prefix] = occurrence+1;
                prefix += "#" + occurrence + "/";
                for (int j = 0; j < counts[i]; ++j)
                {
                    string raw = mesh.GetBlendShapeName(j);
                    if (!rows.TryGetValue(raw, out var row))
                    {
                        row = new Channel {raw = raw};
                        rows.Add(raw,row);
                        channels.Add(row);
                    }
                    float lo = 0, hi = 0;
                    for (int k=0; k<mesh.GetBlendShapeFrameCount(j); ++k)
                    {
                        float w = mesh.GetBlendShapeFrameWeight(j,k);
                        lo = Mathf.Min(lo,w);
                        hi = Mathf.Max(hi,w);
                    }
                    if (hi < .0001f) hi = lo < 0 ? -lo : 100;
                    row.min = Mathf.Min(row.min,lo * 100 / hi);
                    row.slots.Add(new Slot {skin=skins[i],index=j,full=hi,id=prefix+raw});
                }
            }
            Relabel(library);
        }

        internal void Relabel(ExpressionLibrary library)
        {
            available.Clear();
            int unknown = 0;
            var labels = new Dictionary<string,int>();
            foreach (var row in channels)
            {
                var binding = library ? library.FindBinding(model,row.raw) : null;
                var info = ExpressionVocabulary.Describe(string.IsNullOrEmpty(binding?.example) ? row.raw : binding.example);
                row.label = !string.IsNullOrWhiteSpace(binding?.alias) ? binding.alias : info.label;
                if (string.IsNullOrEmpty(row.label)) row.label = "自定义形态键 " + (++unknown).ToString("00");
                labels.TryGetValue(row.label, out int index);
                labels[row.label] = index + 1;
                if (index > 0) row.label += " " + (index+1);
                row.group = info.group;
                row.key = info.key ?? "";
                if (row.key.Length != 0) available.Add(row.key);
                row.tooltip = row.raw + "\n" + string.Join("、",row.slots.Select(s => s.skin.name));
            }
        }

        float PresetValue(string preset, Channel row)
        {
            if (string.IsNullOrEmpty(row.key) || ExpressionVocabulary.SkipRedundant(preset,row.key,available)) return 0;
            return ExpressionVocabulary.Weight(preset,row.key,available.Contains("wide"));
        }

        internal bool Supports(string preset) =>
            (blushRig && ExpressionVocabulary.Blush(preset)>0) || channels.Any(c=>PresetValue(preset,c)>0);

        // 所有改动限制在实例的权重与脸红，不触碰共享 Mesh、材质、骨骼、原有动画文件。
        void Edit(string action, IEnumerable<Channel> rows, Func<Channel,Slot,float> next, float? blush)
        {
            if (!Valid) throw new InvalidOperationException("角色网格已变化，请刷新面板。");
            var changes = new List<(Slot slot, float weight)>();
            var touched = new HashSet<Object>();
            foreach (var row in rows)
                foreach (var slot in row.slots)
                {
                    float w = next(row,slot);
                    if (float.IsNaN(w) || float.IsInfinity(w) || Mathf.Approximately(w,slot.Raw)) continue;
                    changes.Add((slot,w));
                    touched.Add(slot.skin);
                }
            bool color = blush.HasValue && blushRig && !Mathf.Approximately(blushRig.blush,blush.Value);
            if (color) touched.Add(blushRig);
            if (touched.Count == 0) return;
            if (!Application.isPlaying) Undo.RecordObjects(touched.ToArray(),action);
            foreach (var edit in changes) edit.slot.skin.SetBlendShapeWeight(edit.slot.index,edit.weight);
            if (color) { blushRig.blush = Mathf.Clamp01(blush.Value); blushRig.Apply(); }
            if (!Application.isPlaying)
            {
                foreach (var obj in touched)
                    if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            }
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        internal void Set(Channel row, float percent) =>
            Edit("调整 " + row.label, new[]{row}, (_,s)=>Mathf.Clamp(percent,row.min,100)*s.full/100, null);

        internal void Blush(float amount) => Edit("调整脸红", Array.Empty<Channel>(),null,amount);

        internal void Reset() => Edit("重置表情",channels,(_,__)=>0,0);

        internal void Preset(string preset)
        {
            if (!Supports(preset)) return;
            Edit("切换表情 · " + preset,channels.Where(c=>c.key.Length>0),
                (row,s)=>PresetValue(preset,row)*s.full/100,ExpressionVocabulary.Blush(preset));
        }

        internal ExpressionLibrary.Pose Capture(string title)
        {
            var pose = new ExpressionLibrary.Pose { title=title, model=model, hasBlush=blushRig!=null,
                blush=blushRig ? blushRig.blush : 0 };
            foreach(var row in channels)
                foreach(var s in row.slots)
                    pose.values.Add(new ExpressionLibrary.Value {id=s.id,weight=s.Raw});
            return pose;
        }

        internal void Restore(ExpressionLibrary.Pose pose)
        {
            if (pose.model != model) throw new InvalidOperationException("预设与当前角色不匹配。");
            var values = pose.values.ToDictionary(v=>v.id,v=>v.weight);
            if (values.Count!=channels.Sum(c=>c.slots.Count) ||
                channels.Any(c=>c.slots.Any(s=>!values.ContainsKey(s.id))))
                throw new InvalidOperationException("形态键或网格层级已改变，已保留当前表情。");
            Edit("应用表情 · " + pose.title,channels,(_,s)=>values[s.id],
                pose.hasBlush ? (float?)pose.blush : null);
        }
    }
}
