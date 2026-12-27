using UnityEngine;

namespace Char.Rendering
{
    public enum FieldSurfaceKind { Cloth, Skin, Face, Hair, Iris, Ink, Glint, Sclera }

    /// <summary>每个实例单独保存头部坐标系。绑定姿势与骨轴无关，动画之后再写入。</summary>
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class FieldCharacterRig : MonoBehaviour
    {
        [Tooltip("表情动画驱动的额外脸红量，和面部材质的 Manual blush 相加")]
        [Range(0f,1f)] public float blush;
        public Transform head;
        public Renderer[] targets;
        [Tooltip("模型根节点空间的面朝方向及眼睛中点，单位与导入模型一致")]
        public Vector3 modelForward = Vector3.back;
        public Vector3 eyeCenter = new Vector3(0, 1.508f, -.057f);
        [Min(.001f)] public float eyeSeparation = .07f;
        public Vector2 eyeRadius = new Vector2(.034f, .029f);
        [SerializeField, HideInInspector] Vector3 localForward, localUp, localEyes;
        [SerializeField, HideInInspector] float bindScale = 1;
        MaterialPropertyBlock block;

        static readonly int Blush = Shader.PropertyToID("_ExpressionBlush");
        static readonly int Forward = Shader.PropertyToID("_HeadForward");
        static readonly int Up = Shader.PropertyToID("_HeadUp");
        static readonly int Eyes = Shader.PropertyToID("_EyesWS");
        static readonly int Window = Shader.PropertyToID("_EyeWindow");

        [ContextMenu("Bind head in rest pose")]
        public void Bind()
        {
            if (!head) head = transform;
            if (targets == null || targets.Length == 0)
                targets = GetComponentsInChildren<Renderer>(true);
            localForward = head.InverseTransformDirection(transform.TransformDirection(modelForward.normalized));
            localUp = head.InverseTransformDirection(transform.up);
            localEyes = head.InverseTransformPoint(transform.TransformPoint(eyeCenter));
            bindScale = Mathf.Max(.0001f, Mathf.Abs(head.lossyScale.y)) /
                        Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.y));
            Apply();
        }

        void OnEnable() => Apply();
        void LateUpdate() => Apply();
        public void Apply()
        {
            if (!head || targets == null || localForward.sqrMagnitude < .5f) return;
            if (block == null) block = new MaterialPropertyBlock();
            var scale = Mathf.Abs(head.lossyScale.y) / Mathf.Max(.0001f, bindScale);
            var f = head.TransformDirection(localForward);
            var u = head.TransformDirection(localUp);
            var eyes = head.TransformPoint(localEyes);
            var gate = new Vector4(eyeSeparation * .5f, eyeRadius.x, eyeRadius.y, 1) * scale;
            foreach (var target in targets)
            {
                if (!target) continue;
                target.GetPropertyBlock(block);
                block.SetFloat(Blush,blush);
                block.SetVector(Forward, f);
                block.SetVector(Up, u);
                block.SetVector(Eyes, eyes);
                block.SetVector(Window, gate);
                target.SetPropertyBlock(block);
            }
        }
    }
}