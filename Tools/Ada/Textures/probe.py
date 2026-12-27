"""阿达希尔两版 PMX 的纹理兼容性实验。需 NumPy、Pillow，仅统计，不改原文件。

用法：python Tools/Ada/Textures/probe.py
可选 --first、--second 分别指定两个包含「阿达希尔.pmx」的目录。
"""
import argparse
from collections import Counter
from pathlib import Path
import sys

import numpy as np
from PIL import Image

sys.dont_write_bytecode = True
from prepare import FIRST, SECOND, PROJECT, ROOT
sys.path.insert(0, str(PROJECT / "Tools/LiNuo/Model"))
from pmx import Pmx


def tri_uv(folder):
    """以原始浮点数提取每个 PMX 材质的三角形 UV，保留重复项。"""
    m = Pmx(folder / "阿达希尔.pmx")
    uv = np.array([v[2] for v in m.vertices])
    triangles = uv[np.asarray(m.indices).reshape(-1,3)]
    return [triangles[s[5]//3:(s[5]+s[6])//3] for s in m.slots]


def uv_set(triangles):
    # 材质和顶点编号、绕序都可以不同。每个三角形的三个 UV 坐标须相同。
    return Counter(tuple(sorted(tuple(uv) for uv in t)) for t in triangles)


def texture(name):
    with Image.open(ROOT / (name + ".png")) as image:
        return np.array(image)


def at_center(img, triangles):
    """PMX UV 的原点在左上角，对应 Pillow 的像素顺序。每个三角形只投一票。"""
    u, v = triangles.mean(axis=1).T
    h, w = img.shape[:2]
    x = np.clip((u*w).astype(int), 0, w-1)
    y = np.clip((v*h).astype(int), 0, h-1)
    return img[y, x]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--first", type=Path, default=FIRST)
    parser.add_argument("--second", type=Path, default=SECOND)
    args = parser.parse_args()
    first, second = tri_uv(args.first), tri_uv(args.second)
    groups = [
        ("脸与眼白", (0,2), (1,11,12,14,17)), ("虹膜", (1,), (9,)),
        ("目光", (3,), (10,)), ("目影", (4,), (19,)), ("眉睫", (5,), (8,13)),
        ("口内", (6,), (15,16,18)), ("身体", (7,), (0,)), ("服装1", (8,), (2,3,6,7)),
        ("服装2", (9,), (4,)), ("发", (10,), (5,)), ("发影", (11,), (20,)),
    ]
    total = 0
    for name, i, j in groups:
        a = uv_set(np.concatenate([first[k] for k in i]))
        b = uv_set(np.concatenate([second[k] for k in j]))
        if a != b:
            raise ValueError(f"{name} UV 不匹配，第一版多 {sum((a-b).values())}，第二版多 {sum((b-a).values())}")
        count = sum(a.values())
        total += count
        print(f"{name} UV 完全相同，共 {count:,} 三角形")
    for i, j in zip(range(22,28), [6,7,2,3,4,5]):
        if uv_set(second[i]) != uv_set(second[j]):
            raise ValueError(f"附加图层 {i} 与基础层 {j} UV 不相同")
    print(f"基础层合计 {total:,}，表情面片 {len(second[21]):,}，高光附加层 {sum(map(len,second[22:])):,}")
    # _BrowUVRect 的 Unity V 方向与 PMX 相反。检查完整的三角形与矩形关系。
    uv = first[5].copy()
    uv[...,1] = 1-uv[...,1]
    lo, hi = np.array([.75,.078]), np.array([.995,.10])
    inside = ((uv.min(axis=1)>=lo) & (uv.max(axis=1)<=hi)).all(axis=1)
    overlaps = ((uv.min(axis=1)<=hi) & (uv.max(axis=1)>=lo)).all(axis=1)
    if not np.array_equal(inside, overlaps) or uv_set(first[5][inside]) != uv_set(second[8]):
        raise ValueError("眉毛 UV 岛边界需调整")
    print(f"独立眉毛 UV 岛包含 {inside.sum()} 个眉三角，排除 {(~overlaps).sum()} 个睫毛三角")
    prefix = "T_npc_major_ardashir_"
    alpha = at_center(texture(prefix+"hair_01_D"), first[10])[:,3]
    sw = at_center(texture(prefix+"hair_01_sw_M"), first[10])[:,0]
    print(f"发片 D.a<223 共 {(alpha<223).sum()}，SW.r<128 共 {(sw<128).sum()}，交集 {((alpha<223)&(sw<128)).sum()}")
    for index, slots in [("01",[(2,"围巾"),(3,"衣"),(6,"金属饰"),(7,"水晶")]), ("02",[(4,"衣2")])]:
        # 相关系数针对整张图，包括空白区。取样百分比仅供识别材质分区，不能当作屏幕面积。
        m = texture(f"Kyouko_Cloth{index}_SpecMask")
        p = texture(prefix+f"cloth_{index}_P")
        corr = np.corrcoef(m[...,3].ravel(),p[...,0].ravel())[0,1]
        print(f"衣{index} 附加图 A 和 P.r 整图相关系数 {corr:.3f}")
        for slot, name in slots:
            ma = at_center(m, second[slot])[:,3]
            pr = at_center(p, second[slot])[:,0]
            print(f"  {name} 附加 A>50 占 {(ma>50).mean():.1%}，平均 A={ma.mean():.1f}，平均 P.r={pr.mean():.1f}")


if __name__ == "__main__":
    main()
