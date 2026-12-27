using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Char.Rendering.Editor
{
    // 首次保存时才建立资产。面板只写用户明确保存的预设和名称，不持有场景对象引用。
    internal sealed class ExpressionLibrary : ScriptableObject
    {
        internal const string Path = "Assets/Char/Editor/Expressions/ExpressionLibrary.asset";

        [Serializable]
        internal sealed class Binding
        {
            public string mesh, raw, alias, example;
        }

        [Serializable]
        internal sealed class Value
        {
            public string id;
            public float weight;
        }

        [Serializable]
        internal sealed class Pose
        {
            public string model, title;
            public List<Value> values = new List<Value>();
            public bool hasBlush;
            public float blush;
        }

        [SerializeField, HideInInspector] List<Binding> bindings = new List<Binding>();
        [SerializeField, HideInInspector] List<Pose> poses = new List<Pose>();

        internal static ExpressionLibrary Load(bool create = false)
        {
            var data = AssetDatabase.LoadAssetAtPath<ExpressionLibrary>(Path);
            if (data || !create) return data;
            if (System.IO.File.Exists(Path))
                throw new InvalidOperationException("表情库无法读取，已保留原文件。");
            data = CreateInstance<ExpressionLibrary>();
            AssetDatabase.CreateAsset(data, Path);
            if (!AssetDatabase.Contains(data)) throw new InvalidOperationException("无法创建表情库。");
            return data;
        }

        internal Binding FindBinding(string mesh, string raw) =>
            bindings.Find(b => b.mesh == mesh && b.raw == raw);

        internal IEnumerable<Pose> ListFor(string model) => poses.FindAll(p => p.model == model);
        internal Pose Find(string model, string title) => poses.Find(p => p.model == model &&
            string.Equals(p.title, title, StringComparison.OrdinalIgnoreCase));

        // 只为实际的项目资产登记撤销和写盘。
        void Change(string action, Action edit)
        {
            bool asset = AssetDatabase.Contains(this);
            if (asset)
            {
                if (!AssetDatabase.IsOpenForEdit(this)) throw new InvalidOperationException("表情库为只读，无法保存。");
                Undo.RegisterCompleteObjectUndo(this, action);
            }
            edit();
            if (!asset) return;
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssetIfDirty(this);
        }

        internal void Bind(string mesh, string raw, string alias, string example)
        {
            Change("设置形态键名称和用途", () =>
            {
                bindings.RemoveAll(b => b.mesh == mesh && b.raw == raw);
                if (!string.IsNullOrWhiteSpace(alias) || !string.IsNullOrEmpty(example))
                    bindings.Add(new Binding { mesh = mesh, raw = raw, alias = alias.Trim(), example = example });
            });
        }

        internal void Store(Pose pose)
        {
            if (string.IsNullOrWhiteSpace(pose.title)) throw new ArgumentException("请填写表情名称。");
            pose.title = pose.title.Trim();
            var previous = Find(pose.model, pose.title);
            Change("保存表情", () =>
            {
                if (previous == null) poses.Add(pose);
                else poses[poses.IndexOf(previous)] = pose;
            });
        }

        internal void Remove(Pose pose) => Change("删除表情", () => poses.Remove(pose));
    }
}
